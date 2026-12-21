"""Run a private world with 32 independent, impaired TCP clients on loopback."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess as sp
import sys
import tempfile

parser = argparse.ArgumentParser()
parser.add_argument("directory", type=Path)
parser.add_argument("seconds", type=int, nargs="?", default=1800)
parser.add_argument("--rejoin", action="store_true")
parser.add_argument("--finish", action="store_true")
parser.add_argument("--bridge", action="store_true")
parser.add_argument("--wheels", action="store_true")
parser.add_argument("--defend", action="store_true")
args = parser.parse_args()
out = args.directory.resolve()
out.mkdir(parents=True, exist_ok=True)
if any(out.iterdir()):
    sys.exit("Für den Lastlauf ein neues oder leeres Verzeichnis angeben.")
if not 1 <= args.seconds <= 10800:
    sys.exit("Dauer zwischen 1 und 10800 Sekunden angeben.")
if args.seconds >= 1800 and (args.rejoin or args.defend):
    sys.exit("Für den langen Messlauf alle Plätze ohne erzwungene Unterbrechung aktiv lassen.")
with tempfile.TemporaryDirectory(prefix="catallaxy-load-") as work:
    # Each process gets its own assembly directory for the whole run.
    for project in ("server", "tests"):
        shutil.copytree(Path(project) / "bin/Release/net10.0", Path(work) / project)
    with (out / "world.log").open("x") as worldlog, (out / "run.log").open("x") as log:
        proc = sp.Popen(["dotnet", str(Path(work) / "server/Server.dll"), "--save", str(Path(work) / "realm.db"),
                         "--port", "0", "--siege-lobby", "5", "--meter-dir", str(out), "--idle", "2",
                         "--startup-idle", "35", "--parent", str(os.getpid())], stdout=sp.PIPE, stderr=worldlog, text=True)
        try:
            line = proc.stdout.readline()
            print(line, end="", file=worldlog, flush=True)
            print(line, end="", flush=True)
            if not line.startswith("CATALLAXY_WORLD_READY "):
                sys.exit("Weltstart fehlgeschlagen.")
            port = line.split()[1]
            opts = ["--" + k for k in ("rejoin", "finish", "bridge", "wheels", "defend") if getattr(args, k)]
            command = ["dotnet", str(Path(work) / "tests/Tests.dll"), "--siege-load", port, str(out), str(args.seconds)] + opts
            with sp.Popen(command, stdout=sp.PIPE, stderr=sp.STDOUT, text=True) as peers:
                for line in peers.stdout:
                    print(line, end="", file=log, flush=True)
                    print(line, end="", flush=True)
                success = peers.wait()
            status = proc.wait(timeout=45)
            end = proc.stdout.read()
            print(end, end="", file=worldlog)
            print(end, end="", flush=True)
            if success != 0 or status != 0 or "CATALLAXY_WORLD_CLOSED" not in end:
                sys.exit("Lastlauf fehlgeschlagen.")
        finally:
            if proc.poll() is None:
                proc.terminate()
                proc.wait(timeout=15)

sp.run([sys.executable, "tests/load_report.py", str(out), str(args.seconds)], check=True)
