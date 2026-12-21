"""Fresh solo window. Verify two map scales, exact doorstep and saved pin removal."""
import argparse
from pathlib import Path
import tempfile
import math
from fenster import Window,ephemeral,read_world

def examine(root,out):
    with Window(root,out,"Auen",ephemeral(),"--hero","Sera","--alone","--key-check") as win:
        win.key("Return")
        win.wait("CLIENT_READY Sera",timeout=60)
        win.key("m")
        win.shot("Tore")
        win.click(1115,165)
        win.click(1140,397)
        win.click(1110,649)
        win.shot("Pegel")
        win.click(1240,168)
        win.click(1130,252)
        win.shot("Zulauf")
        win.click(700,107)
        win.shot("Fernwege")
        win.click(479,172)
        win.key("m")
        win.back(2)
        data=next(iter(read_world(root)["Heroes"].values()))
        pos,=data["Pins"]
        assert math.dist((pos["X"],pos["Y"]),(-15.224,-17.465))<.03,pos
        win.key("Return")
        win.wait("CLIENT_READY Sera",2,timeout=60)
        win.key("m")
        win.click(1115,165)
        win.click(1140,397)
        win.shot("Weiter")
        win.click(1110,649)
        win.shot("Loesen")
        win.click(1210,111)
        win.back(3)
        assert not next(iter(read_world(root)["Heroes"].values()))["Pins"]
        win.done()
        print("ATLAS_WINDOWS_OK saved and cleared",pos,flush=True)

if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-auen-") as work:
        examine(Path(work),folder)
