"""A fresh two-player hunt through the title screen, including a world restart."""
import argparse
import tempfile
from pathlib import Path
from fenster import Window,ephemeral,read_world


def examine(root,out):
    port=ephemeral()
    with Window(root,out,"Liora",port,"--hero","Liora","--key-check","--alone","--trace-orders") as a:
        a.key("Return")
        a.wait("CLIENT_READY Liora",timeout=75)
        with Window(root,out,"Sera",port,"--hero","Sera","--key-check","--trace-orders") as b:
            b.key("Tab")
            b.key("Down")
            b.key("Return")
            b.wait("CLIENT_READY Sera",timeout=75)
            a.key("h")
            a.wait("KEY_LAYER Social")
            a.click(921,232)
            a.wait("KEY_LAYER Game")
            b.key("v")
            b.wait("KEY_LAYER Dialog")
            b.shot("Einladung")
            b.click(691,256)
            b.wait("KEY_LAYER Game")
            # Liora leaves town. Sera stops inside the gate and never attacks.
            a.click(204,397,3)
            b.click(207,396,3)
            for win in (a,b):win.wait("MOUSE_ARRIVAL",timeout=20)
            b.click(425,415,3)
            a.click(169,430,3)
            for win in (a,b):win.wait("MOUSE_ARRIVAL",2,timeout=20)
            a.shot("Apfeltor")
            a.move(370,346)
            a.key("a")
            a.wait("FIND_CAUGHT Wax n=1",timeout=24)
            a.shot("Fang")
            b.wait("FIND_CAUGHT Wax n=1",timeout=10)
            b.shot("Geteilt")
            a.key("i")
            b.click(381,57)
            for win in (a,b):win.wait("KEY_LAYER Guide")
            a.shot("LiorasFund")
            b.shot("SerasFund")
            b.click(1008,446)
            b.wait("FIND_WEAR Wax spirit=False value=0")
            b.key("i")
            a.click(995,447)
            a.wait("FIND_WEAR Wax spirit=False value=0")
            a.click(996,447)
            a.wait("FIND_WEAR Wax spirit=False value=1")
            a.click(914,644)
            a.wait("KEY_LAYER Map")
            a.shot("Revier")
            a.key("m")
            a.shot("GoldeneSpur")
            b.back(2)
            a.back(2)
            before=read_world(root)["Heroes"]
            people={p["Name"]:p for p in before.values()}
            assert set(people)=={"Liora","Sera"}
            for p in people.values():
                item,=p["Bag"]["Items"].values()
                assert item["Count"]==1 and p["Experience"]==15
                print("FIND",p["Name"],p["Position"],p["Bag"],flush=True)
            assert people["Sera"]["Bag"]["Worn"]==0 and people["Liora"]["Bag"]["Worn"]==1
            a.key("Return")
            a.wait("CLIENT_READY Liora",2,timeout=60)
            b.key("Return")
            b.wait("CLIENT_READY Sera",2,timeout=60)
            for win in (a,b):
                win.key("i")
                win.wait("KEY_LAYER Guide",2)
                win.shot(win.label+"NachNeustart")
                win.key("i")
            b.back(3)
            b.done()
        a.back(3)
        after=read_world(root)["Heroes"]
        for key,p in before.items():
            assert p["Bag"]==after[key]["Bag"]
        a.done()
    print("FINDS_WINDOWS_OK profiles=2 hostRestart=1 independent=2",flush=True)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-funde-") as work:
        examine(Path(work),folder)
