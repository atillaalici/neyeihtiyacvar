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
BRANCH = "development/membership-work-limit"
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

def get_artifact(sha):
    pin_workflow(CI, sha)
    runs = github("/actions/workflows/" + CI + "/runs", {
        "head_sha": sha, "branch": BRANCH, "event": "push",
        "status": "success", "per_page": 30,
    })["workflow_runs"]
    valid = [r for r in runs if same_repo(r) and r["head_sha"] == sha
             and r["head_branch"] == BRANCH and r["event"] == "push"
             and r["status"] == "completed" and r["conclusion"] == "success"]
    require(valid, "No successful CI for requested commit")
    artifacts = github(f"/actions/runs/{valid[0]['id']}/artifacts", {"per_page": 100})["artifacts"]
    found = [a for a in artifacts if a["name"] == "neyeihtiyacvar-" + sha and not a["expired"]]
    require(len(found) == 1, "Release artifact missing or ambiguous")
    return found[0]

def migration_list(path):
    rows = path.read_text().splitlines()
    require(bool(rows) and all(re.fullmatch(r"[0-9]{14}_[A-Za-z0-9_]+", x) for x in rows)
            and rows == sorted(set(rows)), "Invalid migration list")
    return rows

def database_migrations():
    return output("runuser", "-u", "postgres", "--", "psql", "-X", "-At",
                  "-v", "ON_ERROR_STOP=1", "-d", "neyeihtiyacvar",
                  "-c", 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId"').splitlines()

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

def deploy(sha, check_only=False):
    require(re.fullmatch(SHA, sha), "Invalid commit SHA")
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
        migration_gate(migration_list(candidate / "migrations/expected.txt"), history)
        migration_gate(migration_list(old / "migrations/expected.txt"), history)
        if check_only or old.name == sha:
            print("Preflight OK; live files unchanged", flush=True)
            return
        target = BASE / "releases" / sha
        require(not target.exists() and not target.is_symlink(), "Release directory already exists")
        run("/usr/local/sbin/neyeihtiyacvar-backup")
        with open("/var/backups/neyeihtiyacvar-managed/.backup.lock", "a") as backup_lock:
            fcntl.flock(backup_lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
            migration_gate(migration_list(candidate / "migrations/expected.txt"), database_migrations())
            candidate.rename(target)
            activate(target, old)
        print("Release deployed:", sha, flush=True)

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
    title = re.fullmatch(r"Production approval - (" + SHA + ")", item["display_title"])
    require(same_repo(item) and item["head_branch"] == "main" and item["event"] == "workflow_dispatch"
            and item["conclusion"] == "success" and item["run_attempt"] == 1
            and item["actor"]["id"] == OWNER and item["triggering_actor"]["id"] == OWNER
            and title, "Approval rejected")
    now = dt.datetime.now(dt.timezone.utc)
    age = (now - dt.datetime.fromisoformat(item["updated_at"].replace("Z", "+00:00"))).total_seconds()
    require(0 <= age <= 600, "Approval expired")
    pin_workflow(APPROVAL, item["head_sha"])
    deploy(title.group(1))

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
