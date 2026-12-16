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

if __name__ == "__main__":
    unittest.main()
