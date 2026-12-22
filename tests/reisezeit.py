"""Time the continuous market, aqueduct, lake and mill route on a fresh world."""
from __future__ import annotations
import argparse
import csv
import os
import re
import select
import statistics
import subprocess as sp
import tempfile
from pathlib import Path
from frames import frame_stats

ROOT=Path(__file__).resolve().parents[1]
GODOT=ROOT/".tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
SERVER=ROOT/"server/bin/Release/net10.0/Server.dll"
DOTNET=ROOT/".tools/dotnet/dotnet"

def voyage(out,args):
    if out.exists() and any(out.iterdir()):raise SystemExit("Bitte ein leeres Ziel für die Messung wählen.")
    out.mkdir(exist_ok=True,parents=True)
    env=dict(os.environ,DOTNET_ROOT=str(DOTNET.parent),DOTNET_CLI_TELEMETRY_OPTOUT="1",DOTNET_NOLOGO="1")
    with tempfile.TemporaryDirectory(prefix="catallaxy-reise-") as work:
        env.update(XDG_DATA_HOME=work,XDG_CONFIG_HOME=work)
        flags=["--port","0","--save",f"{work}/reise.db","--meter-dir",str(out),"--watch-input"]
        if not args.alone:flags.append("--companion")
        with sp.Popen([str(DOTNET),str(SERVER),*flags],cwd=ROOT,env=env,stdin=sp.PIPE,stdout=sp.PIPE,
                      stderr=sp.STDOUT,text=True) as host:
            try:
                if not select.select([host.stdout],[],[],25)[0]:raise TimeoutError("Weltstart")
                hello=host.stdout.readline()
                assert hello.startswith("CATALLAXY_WORLD_READY "),hello
                port=hello.split()[1]
                cmd=[str(GODOT),"--path","game","--resolution","1920x1080","--position","0,0",
                     "--rendering-method","forward_plus","--rendering-driver","vulkan","--disable-vsync",
                     "--audio-driver","Dummy","--max-fps",str(args.fps)]
                if args.gpu is not None:cmd+=["--gpu-index",str(args.gpu)]
                if args.driver:cmd+=["--display-driver",args.driver]
                cmd+=["--","--join","--port",port,"--hero","Liora","--lake-trip","--quality","1",
                      "--door-log","--frame-log",str(out/"client.csv")]
                with (out/"client.log").open("w") as log:
                    sp.run(cmd,cwd=ROOT,env=env,stdout=log,stderr=sp.STDOUT,timeout=292,check=True)
            finally:
                host.stdin.close()
                try:host.wait(12)
                except sp.TimeoutExpired:
                    host.terminate()
                    host.wait(5)
                (out/"welt.log").write_text(locals().get("hello","")+host.stdout.read())
        assert host.returncode==0
        lines=(out/"client.log").read_text()
        assert "RESERVOIR_OK" in lines and "ERROR:" not in lines and "FRAME_RELEASED" in lines,lines[-1000:]
        assert ("with=none" in lines)==args.alone

def number(n):
    return f"{n:.2f}".replace(".",",")

def read(table):
    with table.open() as stream:return [{k:float(v) for k,v in row.items()} for row in csv.DictReader(stream)]

def result(out):
    log=(out/"client.log").read_text()
    assert "RESERVOIR_OK" in log and "ERROR:" not in log and "FRAME_RELEASED" in log
    adapter=re.search(r"^FRAME_START (.+) \(1920, 1080\) msaa=Msaa2X ticks=60 ",log,re.M)[1]
    helper=re.search(r"^ESCORT Liora with=(\w+)",log,re.M)[1]
    points={stage:int(t) for t,stage in re.findall(r"^RESERVOIR\s+(\d+) Liora\s+(\w+)",log,re.M)}
    frames=read(out/"client.csv")
    world=read(out/"server.csv")
    assert len(frames)==int(re.search(r"FRAME_END samples=(\d+)",log)[1])
    assert len(frames)>500 and abs(frames[-1]["tick"]-points["33"])<30
    cpu=[1000*f["total"]/f["hz"] for f in world if f["online"]>0]
    # A slow first picture may already contain the world's next second.
    # The client clock stays at the actual physics frame that produced it.
    arrival=next(x["tick"] for x in frames if x["clock"]>=120)
    descent=re.search(r"^RESERVOIR_SHIFT (\d+) \d+ down",log,re.M)
    travel=int(descent[1]) if descent else points["1"]-75
    lines=["# Bildzeiten auf dem Weg zum See","",
           f"{adapter} · 1920 × 1080 · 2× MSAA · 60 Weltschritte pro Sekunde.",
           f"Liora reist {'allein' if helper=='none' else 'mit '+helper}. Messung einer neuen lokalen Welt mit eigener Spieluhr.",
           "Der Bildschirm wird ohne Aufnahme und ohne erzwungenen Zeitschritt ausgegeben. Ein Bild ist ein tatsächlich gezeichneter Fensterinhalt.","",
           "| Abschnitt | Bilder | Bilder/s | p99 in ms | Größter Abstand in ms | Über 50 ms |",
           "| --- | ---: | ---: | ---: | ---: | ---: |"]
    for title,a,b in [("Gesamter Lauf",0,10**9),("Ankunft",0,arrival),("Markt und Berg",arrival,travel),
                      ("Abstieg",travel,points["2"]),("Garten und Kammern",points["2"],points["28"]),
                      ("Iria",points["28"],points["29"]),("Heimweg",points["29"],10**9)]:
        batch=[x for x in frames if a<=x["tick"]<b]
        if len(batch)<2:continue
        if len(batch)>=100:r=frame_stats(batch)
        else:
            ms=sorted(x["ms"] for x in batch)
            r=dict(fps=1000/statistics.mean(ms),p99=ms[-1],worst=ms[-1])
        lines.append(f"| {title} | {len(batch)} | {number(r['fps'])} | {number(r['p99'])} | {number(r['worst'])} | {sum(x['ms']>50 for x in batch)} |")
    ready=re.search(r"^FRAME_LOAD bereit .*total=([\d.]+)",log,re.M)
    if ready:lines+=["",f"Vor dem Spiel dauerte der Aufbau bis zur ersten Weltansicht {number(float(ready[1])/1000)} s. Die Bildtabelle beginnt nach der Anreisekarte."]
    late=sum(x>1000/60 for x in cpu)
    phrase="Ein Schritt dauerte" if late==1 else f"{late} Schritte dauerten"
    lines+=["","Der Abstieg umfasst den Wechsel der Umgebung bis zur ersten Plattform. Die Startphase reicht bis zum 120. lokalen Schritt. Sie enthält den Aufbau der Umgebung nach der Anmeldung. p99 ist die Zeit, die 99 Prozent der Abstände zwischen Bildern nicht überschreiten.","",
            f"Der Weltprozess hat {len(cpu)} Schritte mit verbundenem Gast verarbeitet. {phrase} länger als 16,67 ms. Der langsamste brauchte {number(max(cpu))} ms.","",
            "[Bilddaten](client.csv) · [Lauf](client.log) · [Weltdaten](server.csv) · [Ende](welt.log)",""]
    (out/"Bildzeiten.md").write_text("\n".join(lines))
    print("\n".join(lines))
    for f in sorted(frames,key=lambda x:-x["ms"])[:7]:
        print("Spitze",*(f"{key}={f[key]}" for key in ["clock","tick","ms","step","paint","render_cpu","render_gpu","draw_calls","triangles","gen2"]))

if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--gpu",type=int)
    cli.add_argument("--driver")
    cli.add_argument("--alone",action="store_true")
    cli.add_argument("--fps",type=int,default=120)
    cli.add_argument("--report",action="store_true")
    args=cli.parse_args()
    out=args.out.resolve()
    if not args.report:voyage(out,args)
    result(out)
