"""Walk into the mill with two windows, reconnect inside and go back out."""
import argparse
from pathlib import Path
import math
import re
import tempfile
from fenster import Window,ephemeral,read_world

def enter(win):
    pos=re.findall(r"^DOOR_AT Mill (\d+) (\d+)$",win.log.read_text(),re.M)[-1]
    win.click(*map(int,pos),3)
    win.wait("MOUSE_DOOR Mill exit=False")
    win.wait("ROOM_ENTER Mill")
    win.wait("MOUSE_ARRIVAL")
    win.move(318,277)

def meet(win,mouse=False,count=1):
    if mouse:win.click(575,310)
    else:win.key("v")
    win.wait("VISIT_HOST Mill",count,timeout=8)

def examine(root,out):
    port=ephemeral()
    with Window(root,out,"Liora",port,"--hero","Liora","--key-check","--alone") as a:
        a.key("Return")
        a.wait("CLIENT_READY Liora",timeout=60)
        a.shot("AmMarkt")
        enter(a)
        a.shot("Ankunft")
        meet(a)
        a.shot("Gespräch")
        a.click(1067,537)
        a.wait("KEY_LAYER Map")
        a.click(1110,649)
        a.shot("Pegel")
        a.key("m")
        with Window(root,out,"Iven",port,"--hero","Iven","--key-check") as b:
            b.key("Tab")
            b.key("Down")
            b.key("Return")
            b.wait("CLIENT_READY Iven",timeout=60)
            enter(b)
            def position(player):
                text=player.log.read_text()
                return tuple(map(float,re.search(r"MOUSE_ARRIVAL [^\\n]*?at=<([-0-9.]+), ([-0-9.]+)>",text).groups()))
            assert math.dist(position(a),position(b))>1.25
            b.shot("Besuch")
            a.shot("ZuZweit")
            meet(b,True)
            b.shot("MitMaus")
            b.key("Escape")
            b.back(2)
            b.key("Return")
            b.wait("CLIENT_READY Iven",2,timeout=60)
            b.wait("ROOM_ENTER Mill",2)
            b.shot("WiederDa")
            meet(b,count=2)
            b.click(1274,536)
            b.wait("ROOM_LEAVE")
            b.wait("MOUSE_ARRIVAL",2)
            b.shot("Draußen")
            b.back(3)
            b.done()
        a.back(2)
        people=list(read_world(root)["Heroes"].values())
        assert len(people)==2,people
        for d in people:
            assert "brueckenhain/Mill" in d["Memories"],d["Name"]
            if d["Name"]=="Liora":
                q,=d["Pins"]
                assert math.dist((q["X"],q["Y"]),(-15.224,-17.465))<.03,q
                assert d["Position"]["Y"]<-6,d["Position"]
            else:assert not d["Pins"] and d["Position"]["Y"]>-5,d
        a.key("Return")
        a.wait("CLIENT_READY Liora",2,timeout=60)
        a.wait("ROOM_ENTER Mill",2)
        a.shot("Neustart")
        meet(a,count=2)
        a.click(1278,535)
        a.wait("ROOM_LEAVE")
        a.wait("MOUSE_ARRIVAL",2)
        a.shot("Heimweg")
        a.back(3)
        a.done()
    print("ROOM_WINDOWS_OK 2 players 2 doors 2 reentries 1 private pin")

if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-haus-") as work:
        examine(Path(work),folder)
