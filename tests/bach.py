"""Fresh world, locked technique then a moving cast, bridge and deliberate stop."""
import argparse
from pathlib import Path
import tempfile
import re
import time
from fenster import Window,ephemeral,read_world


def examine(root,out):
    with Window(root,out,"Ufer",ephemeral(),"--hero","Iven","--alone","--key-check","--trace-orders") as win:
        win.key("Return")
        win.wait("CLIENT_READY Iven")
        win.shot("Wegstein")
        # From -3,1.3 to the other bank. Do not fast travel or touch the save.
        win.click(368,544,3)
        win.key("d")
        win.wait("KEY_REPLY Iven D Unlearned",timeout=6)
        win.shot("Weg")
        win.wait("MOUSE_ARRIVAL",timeout=10)
        win.shot("AmBach")
        win.click(1072,324,3)
        win.key("r")
        win.wait("KEY_REPLY Iven R Started",timeout=6)
        win.shot("Runen")
        win.wait("MOUSE_ARRIVAL",2,timeout=10)
        win.shot("Zurueck")
        log=win.log.read_text()
        assert len(re.findall(r"^MOUSE_WALK follow=False .*? corners=[2-9] short=False",log,re.M))==2,log
        gaps=[float(i) for i in re.findall(r"^MOUSE_ARRIVAL gap=([0-9.]+)",log,re.M)]
        assert len(gaps)==2 and max(gaps)<.14,gaps
        win.click(1228,554,3)
        time.sleep(.34)
        win.key("s")
        time.sleep(1.11)
        win.back(2)
        position=next(iter(read_world(root)["Heroes"].values()))["Position"]
        assert -2.25<position["X"]<3.6 and 1<position["Y"]<4,position
        assert "LOCAL_WORLD_DONE exit=0" in win.log.read_text()
        win.done()
    print("MOUSE_WINDOW_OK corners=both orders=D,R stop=True",gaps,position)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-brook-") as work:
        examine(Path(work),folder)
