"""Measure real Godot viewport updates, without recording or a synthetic clock."""
from pathlib import Path
import argparse
import csv
import math
import os
import platform
import re
import statistics
import subprocess
import tempfile

BATTLE = ["--siege-show", "--seed", "157", "--flip", "--assault", "1", "--seat", "6"]
SCENES = {
    "Ufer": ["--length", "1470"],
    "Tor": BATTLE + ["--skip", "1880", "--length", "1500"],
    "Hof": BATTLE + ["--skip", "3650", "--length", "1500"],
    "Gasse": ["--breach"],
    "Reduziert": ["--breach", "--low"],
    "Stumm": ["--breach", "--quiet"],
}


def run(args, target):
    if target.exists() and any(target.iterdir()):
        raise SystemExit("Für jeden Durchlauf ein neues Verzeichnis angeben.")
    target.mkdir(parents=True, exist_ok=True)
    godot = os.environ["CATALLAXY_GODOT"]
    cmd = [godot, "--path", "game", "--resolution", "1920x1080", "--position", "0,0",
           "--rendering-method", "forward_plus", "--rendering-driver", "vulkan",
           "--audio-driver", "Dummy"]
    if not args.sync:
        cmd += ["--disable-vsync"]
    if args.fps > 0:
        cmd += ["--max-fps", str(args.fps)]
    if args.gpu is not None:
        cmd += ["--gpu-index", str(args.gpu)]
    if args.driver:
        cmd += ["--display-driver", args.driver]
    cpu = Path("/proc/cpuinfo").read_text().split("model name", 1)[-1].splitlines()[0].split(":")[-1].strip()
    (target/"system.txt").write_text(f"{platform.system()} {platform.release()} {platform.machine()} · {cpu}\n"
        "Godot " + " ".join(cmd[1:]) + " -- --country --quality 1\n")
    with tempfile.TemporaryDirectory() as user:
        env = dict(os.environ, XDG_DATA_HOME=user, XDG_CONFIG_HOME=user)
        for i in range(args.count):
            order = list(SCENES)
            order = order[i % len(order):] + order[:i % len(order)]
            for name in order:
                path = target/f"{i+1:02d}-{name}"
                print(path.name, flush=True)
                with path.with_suffix(".log").open("w") as stream:
                    subprocess.run(cmd + ["--", "--country", "--quality", "1"] + SCENES[name] +
                                   ["--frame-log", str(path.with_suffix(".csv"))],
                                   env=env, stdout=stream, stderr=subprocess.STDOUT,
                                   timeout=190, check=True)


def frame_stats(samples):
    times = sorted(x["ms"] for x in samples)
    n = len(times)
    if n < 100 or times[0] <= 0 or not math.isfinite(times[-1]):
        raise ValueError("Keine verwertbare Bildfolge")
    duration = math.fsum(times) / 1000
    return dict(count=n, fps=n/duration, low=1000/statistics.mean(times[-math.ceil(n/100):]),
                states=len({x["clock"] for x in samples})/duration,
                p99=times[math.ceil(.99*n)-1], worst=times[-1],
                buffers=sum(x["bytes"] for x in samples)/1e6,
                bad=sum(x>1000/45 for x in times), duration=duration,
                actors=max(x["heroes"] for x in samples))


def check(file):
    name = file.stem.split("-")[-1]
    if name not in SCENES:
        raise ValueError(file)
    log = file.with_suffix(".log").read_text()
    start = re.search(r"^FRAME_START (.+) \(1920, 1080\) msaa=Msaa2X ticks=60 ", log, re.M)
    end = re.search(r"^FRAME_END samples=(\d+) ticks=(\d+) reduced=(\w+)", log, re.M)
    if not start or not end or "FRAME_RELEASED" not in log or "ERROR:" in log:
        raise ValueError(f"{file} · Fenster oder Szene unvollständig")
    with file.open() as stream:
        samples = [{key: float(v) for key,v in row.items()} for row in csv.DictReader(stream)]
    expected = 1470 if name=="Ufer" else 1500 if name in ("Tor","Hof") else 480
    if len(samples)!=int(end[1]) or int(end[2])!=expected or end[3]!=str(name=="Reduziert"):
        raise ValueError(f"{file} · Länge oder Effekte weichen ab")
    if min(x["clock"] for x in samples)>100 or samples[-1]["clock"]<expected-8 or any(
            x["clock"]>y["clock"] for x,y in zip(samples,samples[1:])):
        raise ValueError(f"{file} · abweichende Uhr")
    if name in ("Gasse","Reduziert","Stumm") and (
            "GASSE_CASTING visible=8" not in log or f"muted={name=='Stumm'}" not in log):
        raise ValueError(f"{file} · Gasse nicht vergleichbar")
    steady = frame_stats([x for x in samples if x["clock"]>120])
    all_frames = frame_stats(samples)
    return name, start[1], steady, all_frames


def fmt(n):
    return f"{n:.2f}".replace(".",",")


def report(target):
    files = sorted(f for f in target.glob("*.csv") if f.name!="card.csv")
    if not files:
        raise ValueError("Fehlende CSV-Dateien")
    shots = [(file.stem,*check(file)) for file in files]
    devices = {d for _,_,d,_,_ in shots}
    if len(devices)!=1:
        raise ValueError("Unterschiedliche Grafikgeräte")
    adapter = devices.pop()
    system = target/"system.txt"
    failed = []
    lines = ["# Catallaxy · Bildzeiten", "", f"{adapter}, 1920 × 1080, 2× MSAA, 60 Simulationsschritte/s.", ""]
    if system.exists():
        lines.extend([system.read_text().strip(), ""])
    lines.extend(["Die monotone Uhr erfasst die Abstände zwischen den FramePostDraw-Ereignissen im Spielfenster. "
                  "Ein gerenderter Frame kann denselben Zustand erneut zeigen. Die Spalte Stände/s zählt unterschiedliche "
                  "Simulationszeitpunkte. Präsentation am Monitor, Eingabegeräte und Tonausgabe bleiben ungemessen. "
                  "Kein Filmexport oder erzwungener Zeitschritt.", "",
                  "Die Hauptwerte beginnen bei Schritt 121. Der 1%-Low ist 1000 geteilt durch den Mittelwert "
                  "der langsamsten aufgerundeten 1 % aller Intervalle in ms. p99 ist das 99. Perzentil der Intervalle. "
                  "Die Messung beginnt mit dem zweiten Draw-Ereignis. Einmaliges Laden bis zum ersten Bild ist ausgeklammert.",
                  "", "| Lauf | Bilder | s | FPS | 1%-Low | p99 ms | längstes ms | >22,22 ms | Stände/s | Figuren max. |",
                  "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |"])
    for run_name,name,_,s,_raw in shots:
        meets_target = s["fps"]>=60 if name=="Ufer" else s["low"]>=45
        if not meets_target:
            failed.append(run_name)
        lines.append(f"| {run_name} | {s['count']} | {fmt(s['duration'])} | {fmt(s['fps'])} | {fmt(s['low'])} | "
                     f"{fmt(s['p99'])} | {fmt(s['worst'])} | {s['bad']} | {fmt(s['states'])} | {int(s['actors'])} |")
    lines.extend(["","## Einschließlich der ersten zwei Sekunden", "",
        "| Lauf | Bilder | FPS | 1%-Low | Maximum in ms | verwaltete Zuweisungen in MB |",
        "| --- | ---: | ---: | ---: | ---: | ---: |"])
    for name,_,_,_,s in shots:
        lines.append(f"| {name} | {s['count']} | {fmt(s['fps'])} | {fmt(s['low'])} | {fmt(s['worst'])} | {fmt(s['buffers'])} |")
    complete = {n for _,n,_,_,_ in shots} == set(SCENES)
    real = "vulkan forward_plus" in adapter and not any(k in adapter.lower() for k in ("llvmpipe","lavapipe","swiftshader"))
    if not complete or not real:
        verdict="Teilprüfung. Vollständige Reihe oder Hardwarebeschleunigung fehlt."
    elif failed:
        verdict="Unter Ziel in " + ", ".join(failed) + "."
    else:
        verdict="Alle Läufe erreichen am Ufer 60 FPS im Mittel und im Belagerungsstress 45 FPS im 1%-Low."
    lines.extend(["","## Einordnung","",verdict,"",
        "Ufer führt vom Mühlrad zu den ersten Kämpfen. Tor und Hof folgen derselben 16v16-Partie mit Startwert 157 "
        "ab Schritt 1880 und 3650. Gasse, Reduziert und Stumm verwenden den 32er-Test mit acht gleichzeitigen Signaturen. "
        "Alle Szenen rechnen die Welt im lokalen Prozess. Die Geräuscherzeugung bleibt mit einem Dummy-Ausgabegerät aktiv, "
        "außer bei Stumm. Die Netzmessung läuft gesondert.", ""])
    (target/"Bericht.md").write_text("\n".join(lines))
    print(verdict)
    return complete and real and not failed


if __name__=="__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dir", type=Path)
    parser.add_argument("--count", type=int, choices=range(1,11), default=3)
    parser.add_argument("--gpu", type=int)
    parser.add_argument("--driver", choices=["x11","wayland"])
    parser.add_argument("--fps", type=int, default=0)
    parser.add_argument("--sync", action="store_true")
    parser.add_argument("--report", action="store_true")
    args = parser.parse_args()
    target = args.dir.resolve()
    if not args.report:
        run(args, target)
    if not report(target):
        raise SystemExit(1)
