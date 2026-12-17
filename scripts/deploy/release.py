#!/usr/bin/env python3
import base64
import datetime as dt
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess as sp
import sys
import tarfile
import tempfile
import time
import urllib.parse
import urllib.request
import zipfile

BASE = Path("/opt/neyeihtiyacvar")
LIB = Path("/usr/local/lib/neyeihtiyacvar-deploy")
STATE = BASE / "deploy-state"
REPO = "https://api.github.com/repos/atillaalici/neyeihtiyacvar"
DEVELOPMENT_BRANCH = "development"
OWNER, REPO_ID = 321899873, 1357543370
CI, APPROVAL = "ci.yml", "approve-release.yml"
SHA = r"[0-9a-f]{40}"
BACKEND, FRONTEND = "neyeihtiyacvar-backend.service", "neyeihtiyacvar-frontend.service"
LIMIT = 2 * 1024**3

def require(ok, message):
    if not ok:
        raise RuntimeError(message)

def run(*args):
    sp.run(args, check=True)

def output(*args):
    return sp.check_output(args, text=True).strip()

def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

class Redirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        require(urllib.parse.urlsplit(newurl).scheme == "https", "Unsafe redirect")
        new = super().redirect_request(req, fp, code, msg, headers, newurl)
        if new is not None and urllib.parse.urlsplit(newurl).netloc != urllib.parse.urlsplit(req.full_url).netloc:
            new.remove_header("Authorization")
        return new

def github(path, params=None, dest=None):
    credentials = Path("/etc/neyeihtiyacvar/github.token")
    require(credentials.is_file() and not credentials.is_symlink(), "GitHub token missing")
    info = credentials.stat()
    require(info.st_uid == 0 and info.st_mode & 0o077 == 0, "Unsafe token permissions")
    token = credentials.read_text().strip()
    require(bool(token), "GitHub token missing")
    url = REPO + path
    if params:
        url += "?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={
        "Authorization": "Bearer " + token,
        "Accept": "application/vnd.github+json",
        "User-Agent": "neye-release",
        "X-GitHub-Api-Version": "2022-11-28",
    })
    with urllib.request.build_opener(Redirect()).open(req, timeout=60) as response:
        if dest is None:
            return json.load(response)
        with dest.open("xb") as f:
            total = 0
            while block := response.read(1024 * 1024):
                total += len(block)
                require(total <= LIMIT, "Artifact too large")
                f.write(block)

def pin_workflow(name, sha):
    info = github("/contents/.github/workflows/" + name, {"ref": sha})
    require(info["encoding"] == "base64", "Invalid workflow encoding")
    require(hashlib.sha256(base64.b64decode(info["content"])).hexdigest()
            == digest(LIB / name), "Untrusted workflow: " + name)

def same_repo(r):
    return r["repository"]["id"] == REPO_ID and r["head_repository"]["id"] == REPO_ID

def allowed_ci_branch(branch):
    return isinstance(branch, str) and (
        branch == DEVELOPMENT_BRANCH
        or branch.startswith(DEVELOPMENT_BRANCH + "/")
        and len(branch) > len(DEVELOPMENT_BRANCH) + 1
    )

def verify_main_commit(sha, approval_sha):
    require(re.fullmatch(SHA, sha), "Invalid commit SHA")
    require(approval_sha == sha, "Approval commit mismatch")
    main = github("/git/ref/heads/main")
    require(main["ref"] == "refs/heads/main"
            and main["object"]["type"] == "commit"
            and main["object"]["sha"] == sha,
            "Requested commit is not current main HEAD")

def get_artifact(sha):
    pin_workflow(CI, sha)
    runs = github("/actions/workflows/" + CI + "/runs", {
        "head_sha": sha, "event": "push",
        "status": "success", "per_page": 30,
    })["workflow_runs"]
    valid = [r for r in runs if same_repo(r) and r["head_sha"] == sha
             and allowed_ci_branch(r["head_branch"]) and r["event"] == "push"
             and r["status"] == "completed" and r["conclusion"] == "success"]
    require(valid, "No successful CI for requested commit")
    artifacts = github(f"/actions/runs/{valid[0]['id']}/artifacts", {"per_page": 100})["artifacts"]
    found = [a for a in artifacts if a["name"] == "neyeihtiyacvar-" + sha and not a["expired"]]
    require(len(found) == 1, "Release artifact missing or ambiguous")
    return found[0]


def validate_migration_sql(path):
    _, count = read_validated_migration_sql(path)
    return count


def read_validated_migration_sql(path):
    limit = 32 * 1024 * 1024

    try:
        fd = os.open(
            path,
            os.O_RDONLY | os.O_NOFOLLOW
            | os.O_CLOEXEC | os.O_NONBLOCK
        )
    except OSError:
        raise RuntimeError("Invalid migration SQL file") from None

    try:
        before = os.fstat(fd)

        require(stat.S_ISREG(before.st_mode),
                "Invalid migration SQL file")

        require(0 < before.st_size <= limit,
                "Invalid migration SQL size")

        with os.fdopen(fd, "rb", closefd=False) as stream:
            raw = stream.read(limit + 1)

        after = os.fstat(fd)

        require(0 < len(raw) <= limit,
                "Invalid migration SQL size")

        require(
            len(raw) == before.st_size == after.st_size
            and before.st_mtime_ns == after.st_mtime_ns
            and before.st_ctime_ns == after.st_ctime_ns,
            "Migration SQL file changed during read"
        )

    finally:
        os.close(fd)

    try:
        sql = raw.decode("utf-8-sig")
    except UnicodeDecodeError:
        raise RuntimeError("Invalid migration SQL encoding") from None

    sql = sql.replace("\r\n", "\n").replace("\r", "\n")

    return sql, validate_migration_sql_content(sql)


def validate_migration_sql_content(sql):
    require("\x00" not in sql and "\\" not in sql,
            "Unsupported SQL control character")

    header = (
        'CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" ('
        '\n    "MigrationId" character varying(150) NOT NULL,'
        '\n    "ProductVersion" character varying(32) NOT NULL,'
        '\n    CONSTRAINT "PK___EFMigrationsHistory" '
        'PRIMARY KEY ("MigrationId")'
        '\n);'
    )

    sql = sql.strip()

    require(sql.startswith(header),
            "Unexpected migration SQL header")

    remaining = sql[len(header):].strip()

    pattern = re.compile(
        r"DO\s+\$EF\$(.*?)\$EF\$\s*;",
        re.S
    )

    count = 0

    while remaining:
        match = pattern.match(remaining)

        require(match is not None,
                "Unsupported SQL outside EF block")

        body = match.group(1).strip()

        require(body.startswith("BEGIN")
                and body.endswith("END"),
                "Invalid EF block structure")

        count += 1
        remaining = remaining[match.end():].strip()

    require(count > 0, "No EF migration blocks found")

    return count


def migration_list(path):
    rows = path.read_text().splitlines()
    require(bool(rows) and all(re.fullmatch(r"[0-9]{14}_[A-Za-z0-9_]+", x) for x in rows)
            and rows == sorted(set(rows)), "Invalid migration list")
    return rows

def database_migrations():
    return output("runuser", "-u", "postgres", "--", "psql", "-X", "-At",
                  "-v", "ON_ERROR_STOP=1", "-d", "neyeihtiyacvar",
                  "-c", 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId"').splitlines()

def migration_plan(expected, live):
    for rows in (expected, live):
        require(
            isinstance(rows, list)
            and bool(rows)
            and all(
                isinstance(x, str)
                and re.fullmatch(r"[0-9]{14}_[A-Za-z0-9_]+", x)
                for x in rows
            )
            and rows == sorted(set(rows)),
            "Invalid migration history"
        )

    require(
        len(live) <= len(expected)
        and expected[:len(live)] == live,
        "Incompatible migration history; no SQL executed"
    )

    return expected[len(live):]


def authorize_migrations(expected, live, allow_migrations=False):
    require(
        type(allow_migrations) is bool,
        "Invalid migration permission"
    )

    pending = migration_plan(expected, live)

    require(
        not pending or allow_migrations,
        "Migration approval required; no SQL executed"
    )

    return pending



def migration_history_sql(expected):
    migration_plan(expected, expected)

    values = ",\n        ".join(
        "'" + migration + "'" for migration in expected
    )

    return (
        "DO $VERIFY$\n"
        "BEGIN\n"
        "    IF ARRAY(\n"
        '        SELECT "MigrationId"::text\n'
        '        FROM "__EFMigrationsHistory"\n'
        '        ORDER BY "MigrationId"\n'
        "    ) IS DISTINCT FROM ARRAY[\n"
        "        " + values + "\n"
        "    ]::text[] THEN\n"
        "        RAISE EXCEPTION 'Migration history verification failed';\n"
        "    END IF;\n"
        "END $VERIFY$;\n"
    )




def migration_transaction_sql():
    return (
        "SET LOCAL lock_timeout = '10s';\n"
        "SET LOCAL statement_timeout = '5min';\n"
        "SELECT pg_advisory_xact_lock(20261217, 1);\n"
        'LOCK TABLE "__EFMigrationsHistory" '
        "IN ACCESS EXCLUSIVE MODE;\n"
    )


def prepare_migration_sql(path, expected, live,
                          allow_migrations=False):
    pending = authorize_migrations(
        expected, live, allow_migrations
    )

    require(bool(pending), "No pending migrations")

    sql, _ = read_validated_migration_sql(path)

    return (
        migration_transaction_sql()
        + "\n"
        + migration_history_sql(live)
        + "\n"
        + sql
        + "\n"
        + migration_history_sql(expected)
    )


def migration_gate(expected, live):
    if expected != live:
        print("Missing in database:", sorted(set(expected) - set(live)), flush=True)
        print("Unexpected in database:", sorted(set(live) - set(expected)), flush=True)
        raise RuntimeError("Migration mismatch; no SQL executed")

def unpack(zip_path, sha, stage):
    name = "neyeihtiyacvar-" + sha + ".tar.gz"
    archive = stage / name
    with zipfile.ZipFile(zip_path) as z:
        entries = z.infolist()
        require(len(entries) == 2 and {x.filename for x in entries} == {name, name + ".sha256"},
                "Unexpected ZIP contents")
        require(z.getinfo(name).file_size <= LIMIT and z.getinfo(name + ".sha256").file_size < 512,
                "Unexpected ZIP size")
        checksum = z.read(name + ".sha256").decode().strip()
        with z.open(name) as src, archive.open("xb") as dst:
            shutil.copyfileobj(src, dst)
        require(checksum == digest(archive) + "  " + name, "Package checksum mismatch")
    root = stage / "release"
    root.mkdir(mode=0o700)
    with tarfile.open(archive, "r:gz") as tar:
        members = tar.getmembers()
        require(len(members) <= 100000 and sum(m.size for m in members) <= LIMIT,
                "Package too large")
        for member in members:
            p = Path(member.name)
            require(not p.is_absolute() and ".." not in p.parts, "Unsafe tar path")
            require(not p.parts or p.parts[0] in {"backend", "frontend", "migrations", "RELEASE"},
                    "Unexpected package path")
            require(member.isfile() or member.isdir() or member.issym() or member.islnk(),
                    "Unexpected tar member type")
        tar.extractall(root, members=members, filter="data")
    for p in root.rglob("*"):
        if p.is_symlink():
            require(p.resolve(strict=True).is_relative_to(root), "External symlink")
        n = p.name.lower()
        example = n.endswith((".example", ".example.json"))
        require(example or not (n == "app_data" or n == ".env" or n.startswith(".env.")
                  or n.startswith("appsettings") and n.endswith(".json")
                  or n in {"secrets.json", "credentials.json"}
                  or n.endswith((".pem", ".key", ".pfx", ".p12", ".dump", ".bak"))),
                "Sensitive package path")
    for p in ["RELEASE", "backend/NeyeIhtiyacVar.Api.dll", "frontend/server.js",
              "frontend/.next/BUILD_ID", "migrations/schema.sql", "migrations/expected.txt"]:
        f = root / p
        require(f.is_file() and not f.is_symlink() and f.stat().st_size > 0, "Missing " + p)
    require((root / "RELEASE").read_text().strip() == sha, "Release SHA mismatch")
    return root

def active_release():
    current = BASE / "current"
    require(current.is_symlink(), "Baseline not installed")
    active = current.resolve(strict=True)
    require(active.parent == BASE / "releases" and active.is_dir(), "Invalid active release")
    require(active.name == "legacy-baseline" or re.fullmatch(SHA, active.name), "Invalid active version")
    return active

def switch(target):
    link = BASE / (".current-" + str(os.getpid()))
    link.symlink_to(target)
    os.replace(link, BASE / "current")

def wait_http(url):
    for _ in range(40):
        if sp.run(["curl", "-fsS", "--max-time", "3", "-o", "/dev/null", url]).returncode == 0:
            return
        time.sleep(2)
    raise RuntimeError("Health check failed: " + url)

def verify(target):
    wait_http("http://127.0.0.1:5155/api/health")
    wait_http("http://127.0.0.1:3000/")
    for service, directory in [(BACKEND, "backend"), (FRONTEND, "frontend")]:
        run("systemctl", "is-active", "--quiet", service)
        pid = int(output("systemctl", "show", service, "-p", "MainPID", "--value"))
        require(pid > 0 and Path(f"/proc/{pid}/cwd").resolve() == (target / directory).resolve(),
                "Wrong process directory: " + service)
    run("bash", str(LIB / "smoke-test.sh"), "https://neyeihtiyacvar.com")

def start(target):
    run("systemctl", "start", BACKEND)
    wait_http("http://127.0.0.1:5155/api/health")
    run("systemctl", "start", FRONTEND)
    verify(target)

def activate(target, old):
    try:
        run("systemctl", "stop", FRONTEND, BACKEND)
        switch(target)
        start(target)
    except BaseException:
        print("Deployment failed; restoring previous release", flush=True)
        run("systemctl", "stop", FRONTEND, BACKEND)
        switch(old)
        start(old)
        raise

def migration_recovery_marker():
    return STATE / "migration-recovery.json"


def require_no_migration_recovery():
    require(not migration_recovery_marker().exists(),
            "Migration recovery required; automatic deployment blocked")


def sync_state_directory():
    fd = os.open(STATE, os.O_RDONLY | os.O_DIRECTORY)
    try:
        os.fsync(fd)
    finally:
        os.close(fd)


def record_migration_recovery(old, target, previous, expected):
    marker = migration_recovery_marker()
    with marker.open("x") as stream:
        json.dump({
            "old": str(old),
            "target": str(target),
            "previous": previous,
            "expected": expected,
        }, stream)
        stream.flush()
        os.fsync(stream.fileno())
    sync_state_directory()


def clear_migration_recovery():
    migration_recovery_marker().unlink()
    sync_state_directory()


MIGRATION_INPUT_DIR = Path("/run")


def execute_migration(sql, expected_file):
    runner = Path("/usr/local/lib/neyeihtiyacvar-migration/MigrationRunner.dll")
    require(runner.is_file() and not runner.is_symlink(),
            "Trusted MigrationRunner missing")

    result = sp.run(
        ["/usr/bin/systemd-run",
         "--quiet", "--wait", "--pipe", "--collect",
         "--property=DynamicUser=yes",
         "--property=NoNewPrivileges=yes",
         "--property=ProtectSystem=strict",
         "--property=ProtectHome=yes",
         "--property=PrivateTmp=yes",
         "--property=RuntimeMaxSec=900",
         "--property=EnvironmentFile=/etc/neyeihtiyacvar/migration.env",
         "/usr/bin/dotnet", str(runner),
         "--commit", "--approved", str(expected_file)],
        input=sql, text=True, timeout=960
    )
    return result.returncode


def activate_with_migrations(target, old, previous, expected, sql):
    record_migration_recovery(old, target, previous, expected)

    try:
        run("systemctl", "stop", FRONTEND, BACKEND)
        run("/usr/local/sbin/neyeihtiyacvar-backup")

        with open("/var/backups/neyeihtiyacvar-managed/.backup.lock", "a") as lock:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)

            migration_gate(previous, database_migrations())
            verify_main_commit(target.name, target.name)

            with tempfile.TemporaryDirectory(
                prefix="migration-input-", dir=MIGRATION_INPUT_DIR
            ) as directory:
                directory = Path(directory)
                directory.chmod(0o755)

                expected_file = directory / "expected.txt"
                expected_file.write_text(
                    "\n".join(expected) + "\n"
                )
                expected_file.chmod(0o644)

                result = execute_migration(sql, expected_file)

            if result in (10, 11):
                migration_gate(previous, database_migrations())
                clear_migration_recovery()
                try:
                    start(old)
                except BaseException:
                    record_migration_recovery(old, target, previous, expected)
                    run("systemctl", "stop", FRONTEND, BACKEND)
                    raise
                raise RuntimeError("Migration rejected or rolled back")

            require(result == 0,
                    "Migration outcome uncertain; recovery required")

            migration_gate(expected, database_migrations())
            switch(target)
            clear_migration_recovery()
            try:
                start(target)
            except BaseException:
                record_migration_recovery(old, target, previous, expected)
                run("systemctl", "stop", FRONTEND, BACKEND)
                raise

    except BaseException:
        if migration_recovery_marker().exists():
            print("Automatic recovery blocked; operator required",
                  flush=True)
        raise


def deploy(sha, check_only=False, allow_migrations=False):
    require(re.fullmatch(SHA, sha), "Invalid commit SHA")
    require_no_migration_recovery()
    old = active_release()
    artifact = get_artifact(sha)
    with tempfile.TemporaryDirectory(prefix=".candidate-", dir=BASE / "releases") as temp:
        stage = Path(temp)
        zipped = stage / "artifact.zip"
        require(re.fullmatch(r"sha256:[0-9a-f]{64}", artifact.get("digest", "")), "Artifact digest missing")
        github(f"/actions/artifacts/{artifact['id']}/zip", dest=zipped)
        require("sha256:" + digest(zipped) == artifact["digest"], "Artifact digest mismatch")
        candidate = unpack(zipped, sha, stage)
        history = database_migrations()
        expected = migration_list(candidate / "migrations/expected.txt")
        previous = migration_list(old / "migrations/expected.txt")

        migration_gate(previous, history)

        pending = authorize_migrations(
            expected, history, allow_migrations
        )

        sql = None

        if pending:
            print("Pending migrations:", pending, flush=True)
            sql = prepare_migration_sql(
                candidate / "migrations/schema.sql",
                expected, history, allow_migrations
            )
        else:
            migration_gate(expected, history)

        if check_only or old.name == sha:
            print("Preflight OK; live files unchanged", flush=True)
            return

        target = BASE / "releases" / sha
        require(not target.exists() and not target.is_symlink(), "Release directory already exists")
        if pending:
            verify_main_commit(sha, sha)
            candidate.rename(target)
            activate_with_migrations(
                target, old, previous, expected, sql
            )
            print("Release deployed:", sha, flush=True)
            return

        run("/usr/local/sbin/neyeihtiyacvar-backup")
        with open("/var/backups/neyeihtiyacvar-managed/.backup.lock", "a") as backup_lock:
            fcntl.flock(backup_lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
            migration_gate(migration_list(candidate / "migrations/expected.txt"), database_migrations())
            verify_main_commit(sha, sha)
            candidate.rename(target)
            activate(target, old)
        print("Release deployed:", sha, flush=True)

def parse_approval_title(title):
    require(isinstance(title, str), "Invalid approval title")

    match = re.fullmatch(
        r"Production approval - (" + SHA
        + r") - migrations=(true|false)",
        title
    )

    require(match is not None, "Invalid approval title")

    return match.group(1), match.group(2) == "true"


def poll():
    runs = github("/actions/workflows/" + APPROVAL + "/runs", {
        "branch": "main", "event": "workflow_dispatch", "per_page": 30
    })["workflow_runs"]
    state = STATE / "last-run"
    if not state.exists():
        state.write_text(str(max((r["run_number"] for r in runs), default=0)))
        print("Approval watcher initialized; previous approvals ignored", flush=True)
        return
    last = int(state.read_text())
    if not runs:
        return
    item = max(runs, key=lambda r: r["run_number"])
    if item["run_number"] <= last or item["status"] != "completed":
        return
    tmp = state.with_suffix(".new")
    tmp.write_text(str(item["run_number"]))
    os.replace(tmp, state)
    sha, allow_migrations = parse_approval_title(item["display_title"])
    require(same_repo(item) and item["head_branch"] == "main" and item["event"] == "workflow_dispatch"
            and item["conclusion"] == "success" and item["run_attempt"] == 1
            and item["actor"]["id"] == OWNER and item["triggering_actor"]["id"] == OWNER,
            "Approval rejected")
    now = dt.datetime.now(dt.timezone.utc)
    age = (now - dt.datetime.fromisoformat(item["updated_at"].replace("Z", "+00:00"))).total_seconds()
    require(0 <= age <= 600, "Approval expired")
    pin_workflow(APPROVAL, item["head_sha"])
    verify_main_commit(sha, item["head_sha"])
    deploy(sha, allow_migrations=allow_migrations)

def main():
    require(os.geteuid() == 0, "Root required")
    os.umask(0o077)
    STATE.mkdir(mode=0o700, exist_ok=True)
    with (STATE / "lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        if sys.argv[1:] == ["poll"]:
            poll()
        elif len(sys.argv) == 3 and sys.argv[1] == "check":
            deploy(sys.argv[2], check_only=True)
        elif sys.argv[1:] == ["verify"]:
            verify(active_release())
        else:
            raise RuntimeError("Usage: release.py poll | check SHA | verify")

if __name__ == "__main__":
    main()
