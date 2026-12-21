"""Pick the raised crystal and repeat the order with Ctrl on private X11."""
import argparse
import ctypes as c
from pathlib import Path
import tempfile
import re
import time
from fenster import Window,ephemeral,read_world,X11,EVENT


def check(root,out):
    with Window(root,out,"Hain",ephemeral(),"--hero","Iven","--alone","--key-check") as win:
        win.key("Return")
        win.wait("CLIENT_READY Iven")
        win.move(826,312)
        win.shot("Wegstein")
        # A long press at the crystal stays attached as the camera scrolls.
        assert EVENT.XTestFakeButtonEvent(win.display,3,1,0)
        try:
            win.flush(.372)
            win.wait("MOUSE_STONE Town",timeout=8)
            win.wait("MOUSE_ARRIVAL",timeout=8)
            win.flush(.2)
        finally:
            assert EVENT.XTestFakeButtonEvent(win.display,3,0,0)
            win.flush(.26)
        win.shot("Heimweg")
        # Now through the same crystal from the new vantage point.
        ctrl=X11.XKeysymToKeycode(win.display,c.c_ulong(X11.XStringToKeysym(b"Control_L")))
        assert ctrl
        assert EVENT.XTestFakeKeyEvent(win.display,ctrl,1,0)
        try:
            win.flush(.175)
            win.click(676,362,3)
            win.wait("MOUSE_WALK",2,timeout=8)
        finally:
            assert EVENT.XTestFakeKeyEvent(win.display,ctrl,0,0)
            win.flush(.175)
        win.wait("MOUSE_ARRIVAL",2,timeout=8)
        win.shot("Grund")
        win.back(2)
        text=win.log.read_text()
        assert text.count("MOUSE_STONE")==1
        goals=re.findall(r"^MOUSE_WALK follow=False goal=<([-\d.]+), ([-\d.]+)>",text,re.M)
        assert len(goals)==2,goals
        first,second=[(float(x),float(z)) for x,z in goals]
        assert abs(first[0]-1.306)<.002 and abs(first[1]+.814)<.002,first
        assert abs(second[0])<.31 and second[1]<-3.57,second
        final=next(iter(read_world(root)["Heroes"].values()))["Position"]
        assert abs(final["X"]-second[0])<.16 and abs(final["Y"]-second[1])<.16,final
        win.done()
        print("STONE_WINDOW_OK",first,second,final)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-dial-") as work:
        check(Path(work),folder)
