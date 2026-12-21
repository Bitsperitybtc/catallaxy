"""Check position drift independently of the exact comparisons in load_report."""
from pathlib import Path
import gzip
import math
import re
import struct
import sys


def positions(row):
    def metres(s):
        return struct.unpack("<f",struct.pack("<i",int(s)))[0]
    points={}
    for entry in row.split(b"|")[2:]:
        if entry:
            actor,side,x,y,health,target,action=entry.split(b",")
            points[int(actor)]=(metres(x),metres(y))
    return points


def compare(path):
    report=(path/"Bericht.md").read_text()
    arrivals={int(tick):int(game) for game,tick in re.findall(r"\| (\d+) \| Heimkehr \| (\d+) \|",report)}
    data={t:[] for t in arrivals}
    with gzip.open(path/"world.gz","rb") as f:
        for record in f:
            stamp,tick,sample=record.strip().split(b" ",2)
            for start in arrivals:
                if start<=int(tick)<=start+60:
                    data[start].append((int(tick),positions(sample)))
    for start,frames in data.items():
        assert frames and frames[0][0]==start
        zero=frames[0][1]
        drift={u:0 for u in zero}
        for tick,coords in frames:
            if coords.keys()!=zero.keys():
                raise SystemExit("Besetzung gewechselt.")
            for u,xy in coords.items():
                drift[u]=max(drift[u],math.dist(xy,zero[u]))
        moved=sum(dist>0 for dist in drift.values())
        print(f"{path.name}  Runde {arrivals[start]}  Tick {start}  {len(frames)} Stände bis {frames[-1][0]}  "
              f"Positionsänderung bei {moved}/{len(zero)}  Maximum {max(drift.values()):.6f} m")
        if "--still" in sys.argv and (moved or len(frames)!=21):
            raise SystemExit("Bewegung nach dem Kartenwechsel")


if __name__=="__main__":
    for dirname in sys.argv[1:]:
        if dirname!="--still":
            compare(Path(dirname))
