"""Fresh solo character walks through the west gate, hunts, sets a mark and returns."""
import argparse
import math
import tempfile
import time
from pathlib import Path
from fenster import Window,ephemeral,read_world


def player(root):
    return next(iter(read_world(root)["Heroes"].values()))


def examine(root,out):
    with Window(root,out,"Jagd",ephemeral(),"--hero","Liora","--alone","--key-check","--trace-orders") as win:
        win.key("Return")
        win.wait("CLIENT_READY Liora",timeout=64)
        win.click(204,397,3)
        win.wait("MOUSE_ARRIVAL",timeout=15)
        win.click(169,430,3)
        win.wait("MOUSE_ARRIVAL",2,timeout=15)
        win.shot("Apfeltor")
        win.move(370,346)
        win.key("a")
        win.wait("free=False",timeout=14)
        win.shot("Jagd")
        # A held attack order repeats without new key replies.
        time.sleep(3.64)
        win.shot("Wiese")
        win.key("n")
        win.wait("KEY_LAYER Guide")
        win.shot("Eintrag")
        win.click(1149,376)
        win.wait("KEY_LAYER Map")
        win.shot("Ziel")
        win.click(1092,647)
        win.key("m")
        win.back(2)
        data=player(root)
        print("FIELD",data["Position"],data["Experience"],data["Bestiary"],data["Pins"],flush=True)
        assert data["Experience"]>=15 and sum(v["Kills"] for v in data["Bestiary"].values())==1
        pin,=data["Pins"]
        assert math.dist((pin["X"],pin["Y"]),(-52,7))<.035
        assert data["Position"]["X"]<-32.4
        win.key("Return")
        win.wait("CLIENT_READY Liora",2,timeout=60)
        win.key("n")
        win.wait("KEY_LAYER Guide",2)
        win.shot("Wiedersehen")
        win.key("n")
        win.back(3)
        saved=player(root)
        assert saved["Experience"]==data["Experience"] and saved["Pins"]==data["Pins"]
        assert saved["Bestiary"]==data["Bestiary"]
        win.done()
        print("HUNT_WINDOW_OK",data["Experience"],flush=True)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-jagd-") as work:
        examine(Path(work),folder)
