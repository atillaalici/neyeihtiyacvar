import io
from pathlib import Path
import tarfile
import tempfile
import unittest
from unittest.mock import patch, call
import zipfile
import release

SHA = "a" * 40
MIG = "20261215203318_AddMembershipOrderExpiryEmail"

class ReleaseTests(unittest.TestCase):
    def archive(self, stage, unsafe=None):
        name = f"neyeihtiyacvar-{SHA}.tar.gz"
        archive = stage / "source.tar.gz"
        with tarfile.open(archive, "w:gz") as tar:
            files = {"RELEASE": SHA, "backend/NeyeIhtiyacVar.Api.dll": "dll",
                     "frontend/server.js": "server", "frontend/.next/BUILD_ID": "build",
                     "migrations/schema.sql": "sql", "migrations/expected.txt": MIG+"\n"}
            if unsafe == "traversal":
                files["../escape"] = "bad"
            if unsafe == "secret":
                files["backend/.env"] = "bad"
            for path, body in files.items():
                data = body.encode()
                member = tarfile.TarInfo(path)
                member.size = len(data)
                tar.addfile(member, io.BytesIO(data))
            if unsafe == "link":
                member = tarfile.TarInfo("frontend/escape")
                member.type = tarfile.SYMTYPE
                member.linkname = "/etc/passwd"
                tar.addfile(member)
        zipped = stage / "artifact.zip"
        checksum = "0"*64 if unsafe == "checksum" else release.digest(archive)
        with zipfile.ZipFile(zipped, "w") as z:
            z.write(archive, name)
            z.writestr(name+".sha256", checksum+"  "+name+"\n")
        return zipped

    def test_valid(self):
        with tempfile.TemporaryDirectory() as tmp:
            stage = Path(tmp)
            root = release.unpack(self.archive(stage), SHA, stage)
            self.assertEqual(release.migration_list(root/"migrations/expected.txt"), [MIG])

    def test_bad_checksum(self):
        with tempfile.TemporaryDirectory() as tmp:
            stage = Path(tmp)
            with self.assertRaisesRegex(RuntimeError, "checksum"):
                release.unpack(self.archive(stage, "checksum"), SHA, stage)

    def test_traversal(self):
        with tempfile.TemporaryDirectory() as tmp:
            stage = Path(tmp)
            with self.assertRaisesRegex(RuntimeError, "Unsafe"):
                release.unpack(self.archive(stage, "traversal"), SHA, stage)

    def test_external_link(self):
        with tempfile.TemporaryDirectory() as tmp:
            stage = Path(tmp)
            with self.assertRaises(tarfile.FilterError):
                release.unpack(self.archive(stage, "link"), SHA, stage)

    def test_secret(self):
        with tempfile.TemporaryDirectory() as tmp:
            stage = Path(tmp)
            with self.assertRaisesRegex(RuntimeError, "Sensitive"):
                release.unpack(self.archive(stage, "secret"), SHA, stage)

    def test_migration_gate(self):
        release.migration_gate([MIG], [MIG])
        with self.assertRaisesRegex(RuntimeError, "Migration mismatch"):
            release.migration_gate([MIG], [])

    @patch.object(release, "run")
    @patch.object(release, "switch")
    @patch.object(release, "start")
    def test_rollback(self, start, switch, run):
        target, old = Path("/target"), Path("/old")
        start.side_effect = [RuntimeError("health"), None]
        with self.assertRaisesRegex(RuntimeError, "health"):
            release.activate(target, old)
        self.assertEqual(switch.call_args_list, [call(target), call(old)])
        self.assertEqual(start.call_args_list, [call(target), call(old)])
        self.assertEqual(run.call_count, 2)




class MigrationHistorySqlTests(unittest.TestCase):
    FIRST = "20261214194501_AddMembershipWorkLimit"
    SECOND = "20261215203318_AddMembershipOrderExpiryEmail"

    def test_single_migration(self):
        sql = release.migration_history_sql([self.FIRST])
        self.assertIn("'" + self.FIRST + "'", sql)

    def test_multiple_migrations(self):
        sql = release.migration_history_sql(
            [self.FIRST, self.SECOND]
        )
        self.assertLess(
            sql.index(self.FIRST),
            sql.index(self.SECOND)
        )

    def test_exact_history_comparison(self):
        sql = release.migration_history_sql([self.FIRST])
        self.assertIn("IS DISTINCT FROM ARRAY[", sql)
        self.assertIn('ORDER BY "MigrationId"', sql)
        self.assertIn("RAISE EXCEPTION", sql)
        self.assertIn("::text[]", sql)

    def test_empty_history(self):
        with self.assertRaises(RuntimeError):
            release.migration_history_sql([])

    def test_duplicate_migrations(self):
        with self.assertRaises(RuntimeError):
            release.migration_history_sql(
                [self.FIRST, self.FIRST]
            )

    def test_unsorted_history(self):
        with self.assertRaises(RuntimeError):
            release.migration_history_sql(
                [self.SECOND, self.FIRST]
            )

    def test_invalid_migration_id(self):
        with self.assertRaises(RuntimeError):
            release.migration_history_sql(["invalid"])

    def test_sql_injection_rejected(self):
        with self.assertRaises(RuntimeError):
            release.migration_history_sql(
                [self.FIRST + "'; COMMIT; --"]
            )


class MigrationSqlValidationTests(unittest.TestCase):
    HEADER = (
        'CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (\n'
        '    "MigrationId" character varying(150) NOT NULL,\n'
        '    "ProductVersion" character varying(32) NOT NULL,\n'
        '    CONSTRAINT "PK___EFMigrationsHistory" '
        'PRIMARY KEY ("MigrationId")\n'
        ');'
    )

    BLOCK = "DO $EF$\nBEGIN\n    NULL;\nEND $EF$;"

    def validate(self, sql):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "schema.sql"
            path.write_text(sql, encoding="utf-8")
            return release.validate_migration_sql(path)

    def valid_sql(self):
        return self.HEADER + "\n\n" + self.BLOCK

    def test_valid_sql(self):
        self.assertEqual(self.validate(self.valid_sql()), 1)

    def test_valid_multiple_blocks(self):
        self.assertEqual(
            self.validate(self.valid_sql() + "\n" + self.BLOCK), 2
        )

    def test_utf8_bom(self):
        self.assertEqual(
            self.validate("\ufeff" + self.valid_sql()), 1
        )

    def test_empty_sql(self):
        with self.assertRaises(RuntimeError):
            self.validate("")

    def test_invalid_header(self):
        with self.assertRaises(RuntimeError):
            self.validate(self.BLOCK)

    def test_missing_blocks(self):
        with self.assertRaises(RuntimeError):
            self.validate(self.HEADER)

    def test_external_commit(self):
        with self.assertRaises(RuntimeError):
            self.validate(self.valid_sql() + "\nCOMMIT;")

    def test_external_rollback(self):
        with self.assertRaises(RuntimeError):
            self.validate(self.valid_sql() + "\nROLLBACK;")

    def test_external_transaction(self):
        with self.assertRaises(RuntimeError):
            self.validate(
                self.HEADER + "\nSTART TRANSACTION;\n" + self.BLOCK
            )

    def test_psql_meta_commands(self):
        for command in (r"\! id", r"\i other.sql", r"\connect other"):
            with self.subTest(command=command):
                with self.assertRaises(RuntimeError):
                    self.validate(self.valid_sql() + "\n" + command)

    def test_null_character(self):
        with self.assertRaises(RuntimeError):
            self.validate(self.valid_sql() + "\x00")

    def test_invalid_block(self):
        with self.assertRaises(RuntimeError):
            self.validate(
                self.HEADER + "\nDO $EF$ INVALID $EF$;"
            )



class PrepareMigrationSqlTests(unittest.TestCase):
    FIRST = "20261214194501_AddMembershipWorkLimit"
    SECOND = "20261215203318_AddMembershipOrderExpiryEmail"

    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)

        self.path = Path(self.temp.name) / "schema.sql"
        self.sql = (
            MigrationSqlValidationTests.HEADER
            + "\n\n"
            + MigrationSqlValidationTests.BLOCK
        )

        self.path.write_text(self.sql, encoding="utf-8-sig")

        self.live = [self.FIRST]
        self.expected = [self.FIRST, self.SECOND]

    def test_correct_sql_order(self):
        result = release.prepare_migration_sql(
            self.path, self.expected, self.live, True
        )

        self.assertEqual(
            result,
            release.migration_transaction_sql()
            + "\n"
            + release.migration_history_sql(self.live)
            + "\n" + self.sql + "\n"
            + release.migration_history_sql(self.expected)
        )

    def test_bom_removed(self):
        result = release.prepare_migration_sql(
            self.path, self.expected, self.live, True
        )
        self.assertNotIn("\ufeff", result)

    def test_permission_required(self):
        with self.assertRaisesRegex(
            RuntimeError, "Migration approval required"
        ):
            release.prepare_migration_sql(
                self.path, self.expected, self.live
            )

    def test_no_pending_migrations(self):
        with self.assertRaisesRegex(
            RuntimeError, "No pending migrations"
        ):
            release.prepare_migration_sql(
                self.path, self.expected, self.expected, True
            )

    def test_incompatible_history(self):
        with self.assertRaisesRegex(
            RuntimeError, "Incompatible migration history"
        ):
            release.prepare_migration_sql(
                self.path, self.expected, [self.SECOND], True
            )

    def test_invalid_sql_rejected(self):
        self.path.write_text(
            self.sql + "\nCOMMIT;", encoding="utf-8"
        )

        with self.assertRaisesRegex(
            RuntimeError, "Unsupported SQL outside EF block"
        ):
            release.prepare_migration_sql(
                self.path, self.expected, self.live, True
            )

    def test_missing_sql_file(self):
        missing = Path(self.temp.name) / "missing.sql"

        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL file"
        ):
            release.prepare_migration_sql(
                missing, self.expected, self.live, True
            )

    def test_invalid_permission(self):
        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration permission"
        ):
            release.prepare_migration_sql(
                self.path, self.expected, self.live, "true"
            )



class SingleReadSqlTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)

        self.path = Path(self.temp.name) / "schema.sql"
        self.sql = (
            MigrationSqlValidationTests.HEADER
            + "\n\n"
            + MigrationSqlValidationTests.BLOCK
        )
        self.path.write_text(self.sql, encoding="utf-8-sig")

    def test_validated_content_returned(self):
        sql, count = release.read_validated_migration_sql(
            self.path
        )
        self.assertEqual(sql, self.sql)
        self.assertEqual(count, 1)

    def test_file_read_once(self):
        with patch.object(
            release.os, "open", wraps=release.os.open
        ) as opened:
            sql, count = release.read_validated_migration_sql(
                self.path
            )

        opened.assert_called_once()
        self.assertEqual(sql, self.sql)
        self.assertEqual(count, 1)

    def test_preparation_reads_once(self):
        live = ["20261214194501_AddMembershipWorkLimit"]
        expected = live + [
            "20261215203318_AddMembershipOrderExpiryEmail"
        ]

        with patch.object(
            release.os, "open", wraps=release.os.open
        ) as opened:
            result = release.prepare_migration_sql(
                self.path, expected, live, True
            )

        opened.assert_called_once()
        self.assertIn(self.sql, result)
        self.assertNotIn("COMMIT;", result)

    def test_symlink_rejected(self):
        link = self.path.parent / "linked.sql"
        link.symlink_to(self.path)

        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL file"
        ):
            release.read_validated_migration_sql(link)


    def test_missing_file_rejected(self):
        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL file"
        ):
            release.read_validated_migration_sql(
                self.path.parent / "missing.sql"
            )

    def test_directory_rejected(self):
        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL file"
        ):
            release.read_validated_migration_sql(
                self.path.parent
            )

    def test_fifo_rejected(self):
        fifo = self.path.parent / "pipe.sql"
        release.os.mkfifo(fifo)

        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL file"
        ):
            release.read_validated_migration_sql(fifo)

    def test_empty_file_rejected(self):
        self.path.write_bytes(b"")

        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL size"
        ):
            release.read_validated_migration_sql(self.path)

    def test_oversized_file_rejected(self):
        with self.path.open("wb") as stream:
            stream.truncate(32 * 1024 * 1024 + 1)

        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL size"
        ):
            release.read_validated_migration_sql(self.path)

    def test_invalid_encoding_rejected(self):
        self.path.write_bytes(bytes([255, 254, 255]))

        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration SQL encoding"
        ):
            release.read_validated_migration_sql(self.path)

    def test_crlf_normalized(self):
        self.path.write_bytes(
            self.sql.replace("\n", "\r\n").encode("utf-8-sig")
        )

        sql, count = release.read_validated_migration_sql(
            self.path
        )

        self.assertEqual(sql, self.sql)
        self.assertEqual(count, 1)

    def test_file_changed_during_read(self):
        from types import SimpleNamespace

        original = self.path.stat()

        changed = SimpleNamespace(
            st_size=original.st_size,
            st_mtime_ns=original.st_mtime_ns + 1,
            st_ctime_ns=original.st_ctime_ns
        )

        with patch.object(
            release.os, "fstat",
            side_effect=[original, changed]
        ):
            with self.assertRaisesRegex(
                RuntimeError, "Migration SQL file changed during read"
            ):
                release.read_validated_migration_sql(self.path)



class ReleaseSecurityTests(unittest.TestCase):

    def test_allowed_development_branches(self):
        for branch in (
            "development",
            "development/release-v2",
            "development/membership-work-limit",
            "development/features/payment",
        ):
            with self.subTest(branch=branch):
                self.assertTrue(release.allowed_ci_branch(branch))

    def test_rejected_branches(self):
        for branch in (
            "main", "master", "production",
            "feature/test", "development-other",
            "development/", "", None,
        ):
            with self.subTest(branch=branch):
                self.assertFalse(release.allowed_ci_branch(branch))

    @patch.object(release, "github")
    def test_valid_main_commit(self, github):
        github.return_value = {
            "ref": "refs/heads/main",
            "object": {"type": "commit", "sha": SHA},
        }
        release.verify_main_commit(SHA, SHA)
        github.assert_called_once_with("/git/ref/heads/main")

    @patch.object(release, "github")
    def test_invalid_sha(self, github):
        with self.assertRaisesRegex(RuntimeError, "Invalid commit SHA"):
            release.verify_main_commit("invalid", "invalid")
        github.assert_not_called()

    @patch.object(release, "github")
    def test_approval_commit_mismatch(self, github):
        with self.assertRaisesRegex(RuntimeError, "Approval commit mismatch"):
            release.verify_main_commit(SHA, "b" * 40)
        github.assert_not_called()

    @patch.object(release, "github")
    def test_main_commit_mismatch(self, github):
        github.return_value = {
            "ref": "refs/heads/main",
            "object": {"type": "commit", "sha": "b" * 40},
        }
        with self.assertRaisesRegex(RuntimeError, "current main HEAD"):
            release.verify_main_commit(SHA, SHA)

    @patch.object(release, "github")
    def test_invalid_main_reference(self, github):
        github.return_value = {
            "ref": "refs/heads/development",
            "object": {"type": "commit", "sha": SHA},
        }
        with self.assertRaisesRegex(RuntimeError, "current main HEAD"):
            release.verify_main_commit(SHA, SHA)

    @patch.object(release, "github")
    def test_invalid_main_object_type(self, github):
        github.return_value = {
            "ref": "refs/heads/main",
            "object": {"type": "tag", "sha": SHA},
        }
        with self.assertRaisesRegex(RuntimeError, "current main HEAD"):
            release.verify_main_commit(SHA, SHA)



class ReleaseIntegrationTests(unittest.TestCase):

    def ci_run(self, **overrides):
        item = {
            "id": 123,
            "repository": {"id": release.REPO_ID},
            "head_repository": {"id": release.REPO_ID},
            "head_sha": SHA,
            "head_branch": "development/release-v2",
            "event": "push",
            "status": "completed",
            "conclusion": "success",
        }
        item.update(overrides)
        return item

    def artifact(self, **overrides):
        item = {
            "id": 456,
            "name": "neyeihtiyacvar-" + SHA,
            "expired": False,
        }
        item.update(overrides)
        return item

    @patch.object(release, "pin_workflow")
    @patch.object(release, "github")
    def test_valid_ci_artifact(self, github, pin):
        artifact = self.artifact()
        github.side_effect = [
            {"workflow_runs": [self.ci_run()]},
            {"artifacts": [artifact]},
        ]
        self.assertEqual(release.get_artifact(SHA), artifact)
        pin.assert_called_once_with(release.CI, SHA)
        self.assertEqual(github.call_args_list, [
            call("/actions/workflows/ci.yml/runs", {
                "head_sha": SHA,
                "event": "push",
                "status": "success",
                "per_page": 30,
            }),
            call("/actions/runs/123/artifacts", {"per_page": 100}),
        ])

    @patch.object(release, "pin_workflow")
    @patch.object(release, "github")
    def test_invalid_ci_runs(self, github, pin):
        cases = [
            {"repository": {"id": 0}},
            {"head_repository": {"id": 0}},
            {"head_sha": "b" * 40},
            {"head_branch": "main"},
            {"head_branch": "feature/test"},
            {"event": "workflow_dispatch"},
            {"status": "in_progress"},
            {"conclusion": "failure"},
            {"conclusion": "cancelled"},
        ]
        for overrides in cases:
            with self.subTest(overrides=overrides):
                github.reset_mock()
                github.return_value = {
                    "workflow_runs": [self.ci_run(**overrides)]
                }
                with self.assertRaisesRegex(
                    RuntimeError, "No successful CI"
                ):
                    release.get_artifact(SHA)
                self.assertEqual(github.call_count, 1)

    @patch.object(release, "pin_workflow")
    @patch.object(release, "github")
    def test_missing_ci_run(self, github, pin):
        github.return_value = {"workflow_runs": []}
        with self.assertRaisesRegex(
            RuntimeError, "No successful CI"
        ):
            release.get_artifact(SHA)

    @patch.object(release, "pin_workflow")
    @patch.object(release, "github")
    def test_invalid_artifacts(self, github, pin):
        cases = [
            [],
            [self.artifact(expired=True)],
            [self.artifact(name="wrong-package")],
            [self.artifact(), self.artifact(id=789)],
        ]
        for artifacts in cases:
            with self.subTest(artifacts=artifacts):
                github.side_effect = [
                    {"workflow_runs": [self.ci_run()]},
                    {"artifacts": artifacts},
                ]
                with self.assertRaisesRegex(
                    RuntimeError, "missing or ambiguous"
                ):
                    release.get_artifact(SHA)

    @patch.object(release, "pin_workflow")
    @patch.object(release, "github")
    def test_untrusted_ci_workflow(self, github, pin):
        pin.side_effect = RuntimeError("Untrusted workflow")
        with self.assertRaisesRegex(
            RuntimeError, "Untrusted workflow"
        ):
            release.get_artifact(SHA)
        github.assert_not_called()



class ReleaseApprovalTests(unittest.TestCase):

    def approval(self, **overrides):
        item = {
            "run_number": 2,
            "repository": {"id": release.REPO_ID},
            "head_repository": {"id": release.REPO_ID},
            "head_branch": "main",
            "head_sha": SHA,
            "event": "workflow_dispatch",
            "status": "completed",
            "conclusion": "success",
            "run_attempt": 1,
            "actor": {"id": release.OWNER},
            "triggering_actor": {"id": release.OWNER},
            "display_title": "Production approval - " + SHA + " - migrations=false",
            "updated_at": release.dt.datetime.now(
                release.dt.timezone.utc
            ).isoformat(),
        }
        item.update(overrides)
        return item

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.state = Path(temp.name)
        self.last = self.state / "last-run"
        self.last.write_text("1")

        for name in (
            "github", "pin_workflow",
            "verify_main_commit", "deploy"
        ):
            patcher = patch.object(release, name)
            setattr(self, name, patcher.start())
            self.addCleanup(patcher.stop)

        patcher = patch.object(release, "STATE", self.state)
        patcher.start()
        self.addCleanup(patcher.stop)

    def test_valid_approval(self):
        self.github.return_value = {
            "workflow_runs": [self.approval()]
        }
        release.poll()
        self.pin_workflow.assert_called_once_with(
            release.APPROVAL, SHA
        )
        self.verify_main_commit.assert_called_once_with(SHA, SHA)
        self.deploy.assert_called_once_with(SHA, allow_migrations=False)
        self.assertEqual(self.last.read_text(), "2")

    def test_invalid_approvals(self):
        cases = [
            {"actor": {"id": 0}},
            {"triggering_actor": {"id": 0}},
            {"repository": {"id": 0}},
            {"head_repository": {"id": 0}},
            {"head_branch": "development"},
            {"event": "push"},
            {"conclusion": "failure"},
            {"run_attempt": 2},
        ]
        for overrides in cases:
            with self.subTest(overrides=overrides):
                self.last.write_text("1")
                self.github.return_value = {
                    "workflow_runs": [
                        self.approval(**overrides)
                    ]
                }
                with self.assertRaisesRegex(
                    RuntimeError, "Approval rejected"
                ):
                    release.poll()
                self.deploy.assert_not_called()
                self.pin_workflow.assert_not_called()

    def test_migration_approval_forwarded(self):
        self.github.return_value = {
            "workflow_runs": [
                self.approval(
                    display_title="Production approval - "
                    + SHA + " - migrations=true"
                )
            ]
        }
        release.poll()
        self.deploy.assert_called_once_with(
            SHA, allow_migrations=True
        )

    def test_invalid_approval_title_blocks_deployment(self):
        self.github.return_value = {
            "workflow_runs": [
                self.approval(display_title="Invalid approval")
            ]
        }
        with self.assertRaisesRegex(
            RuntimeError, "Invalid approval title"
        ):
            release.poll()
        self.deploy.assert_not_called()

    def test_expired_approval(self):
        expired = release.dt.datetime.now(
            release.dt.timezone.utc
        ) - release.dt.timedelta(minutes=11)

        self.github.return_value = {
            "workflow_runs": [
                self.approval(updated_at=expired.isoformat())
            ]
        }
        with self.assertRaisesRegex(
            RuntimeError, "Approval expired"
        ):
            release.poll()
        self.deploy.assert_not_called()

    def test_replayed_approval(self):
        self.last.write_text("2")
        self.github.return_value = {
            "workflow_runs": [self.approval()]
        }
        release.poll()
        self.deploy.assert_not_called()

    def test_incomplete_approval(self):
        self.github.return_value = {
            "workflow_runs": [
                self.approval(status="in_progress")
            ]
        }
        release.poll()
        self.deploy.assert_not_called()
        self.assertEqual(self.last.read_text(), "1")

    def test_main_mismatch_blocks_deployment(self):
        self.github.return_value = {
            "workflow_runs": [self.approval()]
        }
        self.verify_main_commit.side_effect = RuntimeError(
            "Main mismatch"
        )
        with self.assertRaisesRegex(
            RuntimeError, "Main mismatch"
        ):
            release.poll()
        self.deploy.assert_not_called()



class ReleaseActivationTests(unittest.TestCase):

    def test_main_changed_before_activation(self):
        with tempfile.TemporaryDirectory() as tmp:
            base = Path(tmp)
            releases = base / "releases"
            releases.mkdir()
            old = releases / "legacy-baseline"
            old.mkdir()
            candidate = base / "candidate"
            candidate.mkdir()
            target = releases / SHA

            with (
                patch.object(release, "BASE", base),
                patch.object(release, "active_release", return_value=old),
                patch.object(release, "get_artifact", return_value={
                    "id": 456, "digest": "sha256:" + "0" * 64
                }),
                patch.object(release, "github"),
                patch.object(release, "digest", return_value="0" * 64),
                patch.object(release, "unpack", return_value=candidate),
                patch.object(release, "database_migrations", return_value=[MIG]),
                patch.object(release, "migration_list", return_value=[MIG]),
                patch.object(release, "run") as run,
                patch.object(release, "open", create=True) as lock,
                patch.object(release.fcntl, "flock"),
                patch.object(release, "activate") as activate,
                patch.object(release, "verify_main_commit",
                             side_effect=RuntimeError("Main changed")) as verify
            ):
                with self.assertRaisesRegex(RuntimeError, "Main changed"):
                    release.deploy(SHA)

                verify.assert_called_once_with(SHA, SHA)
                run.assert_called_once_with(
                    "/usr/local/sbin/neyeihtiyacvar-backup"
                )
                activate.assert_not_called()
                self.assertFalse(target.exists())
                self.assertTrue(candidate.exists())
                self.assertTrue(old.exists())



class MigrationPlanTests(unittest.TestCase):

    M1 = "20261201090000_Initial"
    M2 = "20261214194501_AddMembershipWorkLimit"
    M3 = "20261215203318_AddMembershipOrderExpiryEmail"
    M4 = "20261217090000_Unexpected"

    def test_current_database(self):
        history = [self.M1, self.M2, self.M3]
        self.assertEqual(
            release.migration_plan(history, history), []
        )

    def test_pending_migrations(self):
        self.assertEqual(
            release.migration_plan(
                [self.M1, self.M2, self.M3],
                [self.M1]
            ),
            [self.M2, self.M3]
        )

    def test_missing_intermediate_migration(self):
        with self.assertRaisesRegex(
            RuntimeError, "Incompatible migration history"
        ):
            release.migration_plan(
                [self.M1, self.M2, self.M3],
                [self.M1, self.M3]
            )

    def test_database_ahead_of_release(self):
        with self.assertRaisesRegex(
            RuntimeError, "Incompatible migration history"
        ):
            release.migration_plan(
                [self.M1, self.M2],
                [self.M1, self.M2, self.M3]
            )

    def test_unknown_migration(self):
        with self.assertRaisesRegex(
            RuntimeError, "Incompatible migration history"
        ):
            release.migration_plan(
                [self.M1, self.M2, self.M3],
                [self.M1, self.M4]
            )

    def test_duplicate_migrations(self):
        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration history"
        ):
            release.migration_plan(
                [self.M1, self.M2, self.M2],
                [self.M1]
            )

    def test_unsorted_migrations(self):
        with self.assertRaisesRegex(
            RuntimeError, "Invalid migration history"
        ):
            release.migration_plan(
                [self.M1, self.M3, self.M2],
                [self.M1]
            )

    def test_invalid_migration_history(self):
        for invalid in ([], None, "invalid", ["invalid"], [123]):
            with self.subTest(invalid=invalid):
                with self.assertRaisesRegex(
                    RuntimeError, "Invalid migration history"
                ):
                    release.migration_plan(
                        [self.M1, self.M2], invalid
                    )
                with self.assertRaisesRegex(
                    RuntimeError, "Invalid migration history"
                ):
                    release.migration_plan(
                        invalid, [self.M1]
                    )



class ApprovalTitleTests(unittest.TestCase):

    def test_migrations_allowed(self):
        title = "Production approval - " + SHA + " - migrations=true"
        self.assertEqual(
            release.parse_approval_title(title),
            (SHA, True)
        )

    def test_migrations_denied(self):
        title = "Production approval - " + SHA + " - migrations=false"
        self.assertEqual(
            release.parse_approval_title(title),
            (SHA, False)
        )

    def test_legacy_title_rejected(self):
        with self.assertRaisesRegex(
            RuntimeError, "Invalid approval title"
        ):
            release.parse_approval_title(
                "Production approval - " + SHA
            )

    def test_invalid_migration_permission(self):
        for value in ("True", "False", "1", "0", "yes", ""):
            with self.subTest(value=value):
                with self.assertRaisesRegex(
                    RuntimeError, "Invalid approval title"
                ):
                    release.parse_approval_title(
                        "Production approval - " + SHA
                        + " - migrations=" + value
                    )

    def test_invalid_commit_sha(self):
        for value in ("a" * 39, "a" * 41, "g" * 40, "A" * 40):
            with self.subTest(value=value):
                with self.assertRaisesRegex(
                    RuntimeError, "Invalid approval title"
                ):
                    release.parse_approval_title(
                        "Production approval - " + value
                        + " - migrations=true"
                    )

    def test_malformed_title(self):
        for title in (
            None, 123, "",
            "Production approval - " + SHA + " - migrations=true ",
            "Production approval - " + SHA + " - migrations=true\n",
            "Production approval - " + SHA
            + " - migrations=false - migrations=true"
        ):
            with self.subTest(title=title):
                with self.assertRaisesRegex(
                    RuntimeError, "Invalid approval title"
                ):
                    release.parse_approval_title(title)



class MigrationAuthorizationTests(unittest.TestCase):

    M1 = "20261201090000_Initial"
    M2 = "20261214194501_AddMembershipWorkLimit"

    def test_no_pending_migrations(self):
        for permission in (True, False):
            with self.subTest(permission=permission):
                self.assertEqual(
                    release.authorize_migrations(
                        [self.M1], [self.M1], permission
                    ), []
                )

    def test_pending_migrations_without_approval(self):
        with self.assertRaisesRegex(
            RuntimeError, "Migration approval required"
        ):
            release.authorize_migrations(
                [self.M1, self.M2], [self.M1], False
            )

    def test_pending_migrations_with_approval(self):
        self.assertEqual(
            release.authorize_migrations(
                [self.M1, self.M2], [self.M1], True
            ), [self.M2]
        )

    def test_default_permission_denied(self):
        with self.assertRaisesRegex(
            RuntimeError, "Migration approval required"
        ):
            release.authorize_migrations(
                [self.M1, self.M2], [self.M1]
            )

    def test_invalid_permission_type(self):
        for value in (None, 0, 1, "true", "false", [], {}):
            with self.subTest(value=value):
                with self.assertRaisesRegex(
                    RuntimeError, "Invalid migration permission"
                ):
                    release.authorize_migrations(
                        [self.M1, self.M2], [self.M1], value
                    )

    def test_approval_cannot_bypass_history_validation(self):
        with self.assertRaisesRegex(
            RuntimeError, "Incompatible migration history"
        ):
            release.authorize_migrations(
                [self.M1], [self.M1, self.M2], True
            )


if __name__ == "__main__":
    unittest.main()
