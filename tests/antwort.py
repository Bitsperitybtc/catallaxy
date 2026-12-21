"""Messung des lokalen Hinwegs samt Rückmeldung und erstem gezeichneten Bild."""
import argparse
import csv
from pathlib import Path
import math
import re
import statistics

OBS=re.compile(r"^REACTION (\d+) (\w+) ackMs=(\S+) frameMs=(\S+) tick=(\d+) id=(\d+)",re.M)


def dist(values):
    xs=sorted(values)
    return [min(xs),statistics.median(xs),xs[math.ceil(.95*len(xs))-1],max(xs)]


def read(folder):
    log=(folder/"test.log").read_text()
    assert "REACTION_END pass" in log and "ERROR:" not in log and "REACTION_LATE" not in log
    m=re.search(r"REACTION_END pass sent=(\d+) frames=(\d+) packets=(\d+) bytes=(\d+)",log)
    assert m and m[1]==m[2]
    machine=re.search(r"REACTION_GPU (.*)",log)[1]
    obs=OBS.findall(log)
    assert len(obs)==int(m[1])
    with (folder/"frames.csv").open() as f:
        frames=list(csv.DictReader(f))
    active=[r for r in frames if int(obs[0][-2])<=int(r["clock"])<=int(obs[-1][-2])]
    t=sum(float(row["ms"]) for row in frames)/1000
    return machine,obs,int(m[3]),int(m[4]),t,active


def run(out,sets):
    out.mkdir(exist_ok=True,parents=True)
    lines=[];machine=None
    with (out/"Antwort.csv").open("w") as data,(out/"Aufwand.csv").open("w") as work:
        writer=csv.writer(data);workload=csv.writer(work)
        writer.writerow(["Lauf","Nr","Art","Antwort_ms","Bild_ms","Schritt","Befehl"])
        workload.writerow(["Lauf","Pakete","Bytes","Dauer_s","ms_p95","Zeichnen_ms_p95","Bytes_je_Bild"])
        for title,folders in sets:
            observations=[];times=[];speed=[]
            for n,folder in enumerate(folders,1):
                gpu,obs,packets,total,elapsed,active=read(Path(folder))
                if not machine:machine=gpu
                assert machine==gpu
                name=f"{title}-{n}"
                for row in obs:writer.writerow([name]+list(row))
                observations.extend(obs)
                ms=[float(row["ms"]) for row in active]
                times.extend(ms)
                speed.append(total/elapsed/1024)
                workload.writerow([name,packets,total,round(elapsed,3),dist(ms)[2],
                    dist([float(row["paint"]) for row in active])[2],round(statistics.mean(int(row["bytes"]) for row in active))])
            for key,action in (("Attack","Angriff"),("Move","Laufen"),("Stop","Stopp bestätigt")):
                values=[row for row in observations if row[1]==key]
                frames=dist([float(row[3]) for row in values])
                ack=dist([float(row[2]) for row in values])
                lines.append(f"| {title} | {action} | {len(values)} | {ack[1]:.1f} | {frames[1]:.1f} | {frames[2]:.1f} | {frames[3]:.1f} |")
            print(title,"p95 in ms",dist(times),"KiB/s",round(statistics.mean(speed),1))
    print(machine)
    print("\n".join(lines))


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--vorher",required=True,nargs="+")
    cli.add_argument("--jetzt",required=True,nargs="+")
    args=cli.parse_args()
    run(args.out,[("Vorher",args.vorher),("Jetzt",args.jetzt)])
