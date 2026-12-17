
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from contextlib import ExitStack

import release


class MigrationActivationTests(unittest.TestCase):

    def setUp(self):
        self.stack = ExitStack()
        self.addCleanup(self.stack.close)

        self.temp = Path(self.stack.enter_context(
            tempfile.TemporaryDirectory()
        ))

        self.old = self.temp / "old"
        self.target = self.temp / ("a" * 40)
        self.previous = ["20261214194501_AddMembershipWorkLimit"]
        self.expected = self.previous + [
            "20261215203318_AddMembershipOrderExpiryEmail"
        ]

        self.stack.enter_context(
            patch.object(release, "STATE", self.temp)
        )
        self.stack.enter_context(
            patch.object(release, "LIB", self.temp)
        )

        self.stack.enter_context(
            patch.object(release, "MIGRATION_INPUT_DIR", self.temp)
        )

        for name in (
            "run", "switch", "start",
            "database_migrations",
            "verify_main_commit", "execute_migration"
        ):
            setattr(self, name, self.stack.enter_context(
                patch.object(release, name)
            ))

        self.stack.enter_context(
            patch.object(release, "open", create=True,
                         side_effect=self.local_open)
        )

    def local_open(self, path, *args, **kwargs):
        if str(path).endswith("/.backup.lock"):
            path = self.temp / "backup.lock"
        return open(path, *args, **kwargs)

    def activate(self):
        release.activate_with_migrations(
            self.target, self.old,
            self.previous, self.expected, "TEST SQL"
        )

    def test_success(self):
        self.database_migrations.side_effect = [
            self.previous, self.expected
        ]
        self.execute_migration.return_value = 0
        self.activate()
        self.switch.assert_called_once_with(self.target)
        self.start.assert_called_once_with(self.target)
        self.assertFalse(release.migration_recovery_marker().exists())

    def test_confirmed_rollback(self):
        for code in (10, 11):
            with self.subTest(code=code):
                self.database_migrations.side_effect = [
                    self.previous, self.previous
                ]
                self.execute_migration.return_value = code
                self.start.reset_mock()

                with self.assertRaisesRegex(
                    RuntimeError, "rolled back"
                ):
                    self.activate()

                self.start.assert_called_once_with(self.old)
                self.switch.assert_not_called()
                self.assertFalse(
                    release.migration_recovery_marker().exists()
                )

    def test_uncertain_commit(self):
        for code in (12, 20, 21, 255):
            with self.subTest(code=code):
                self.database_migrations.return_value = self.previous
                self.execute_migration.return_value = code

                with self.assertRaises(RuntimeError):
                    self.activate()

                self.switch.assert_not_called()
                self.start.assert_not_called()

                with self.assertRaisesRegex(
                    RuntimeError, "recovery required"
                ):
                    release.require_no_migration_recovery()

                release.clear_migration_recovery()

    def test_runner_connection_failure(self):
        self.database_migrations.return_value = self.previous
        self.execute_migration.side_effect = TimeoutError()

        with self.assertRaises(TimeoutError):
            self.activate()

        self.start.assert_not_called()
        self.switch.assert_not_called()
        self.assertTrue(release.migration_recovery_marker().exists())

    def test_new_release_start_failure(self):
        self.database_migrations.side_effect = [
            self.previous, self.expected
        ]
        self.execute_migration.return_value = 0
        self.start.side_effect = RuntimeError("health failed")

        with self.assertRaisesRegex(RuntimeError, "health failed"):
            self.activate()

        self.switch.assert_called_once_with(self.target)
        self.start.assert_called_once_with(self.target)
        self.assertTrue(release.migration_recovery_marker().exists())

    def test_post_commit_history_mismatch(self):
        self.database_migrations.side_effect = [
            self.previous, self.previous
        ]
        self.execute_migration.return_value = 0

        with self.assertRaisesRegex(RuntimeError, "Migration mismatch"):
            self.activate()

        self.start.assert_not_called()
        self.switch.assert_not_called()
        self.assertTrue(release.migration_recovery_marker().exists())


if __name__ == "__main__":
    unittest.main()
