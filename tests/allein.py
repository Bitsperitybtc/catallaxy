"""Check solo admission, guide choice, guest independence and a second process."""
from pathlib import Path
import argparse
import json
import tempfile
import time
from fenster import Window,ephemeral,read_world


def run(root,folder):
    port=ephemeral()
    home=root/"data/godot/app_userdata/Catallaxy"
    with Window(root,folder,"Ohne",port,"--door-log") as win:
        win.click(247,258)
        win.wait("DOOR_PICK Iven")
        win.shot("Wahl")
        win.click(469,408)
        win.wait("DOOR_ALONE True Profil")
        win.shot("Allein")
        win.key("Return")
        win.wait("ESCORT Iven with=none slot=Profil")
        win.click(961,461,3)
        time.sleep(2.4)
        win.shot("Pfad")
        win.back(2)
        assert json.loads((home/"input.json").read_text())["TravelAlone"] is True
        first=read_world(root)
        assert len(first["Heroes"])==1
        actor=next(iter(first["Heroes"].values()))
        assert actor["Position"]["X"]>1 and actor["Kind"]==1
        win.key("Tab")
        win.shot("Gast")
        win.key("Return")
        win.wait("ESCORT Iven with=Kael slot=Gast1")
        win.back(3)
        win.key("Tab")
        win.key("Tab")
        win.key("Tab")
        win.key("Return")
        win.wait("ESCORT Iven with=none slot=Profil",2)
        win.back(4)
        win.done()
    with Window(root,folder,"Mit",port,"--door-log") as win:
        win.key("Return")
        win.wait("ESCORT Iven with=none slot=Profil")
        win.back(2)
        win.key("b")
        win.wait("DOOR_ALONE False Profil")
        win.key("Return")
        win.wait("ESCORT Iven with=Kael slot=Profil")
        win.shot("Gemeinsam")
        win.back(3)
        win.done()
    after=read_world(root)
    assert len(after["Heroes"])==2 and first["Tick"]<after["Tick"]
    then=after["Heroes"][next(iter(first["Heroes"]))]
    assert actor["Id"]==then["Id"] and actor["Position"]==then["Position"]
    assert json.loads((home/"input.json").read_text())["TravelAlone"] is False
    print("ESCORT_OK 5 admissions, 2 profiles, reboot, same position",then["Position"])


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-escort-") as work:
        run(Path(work),folder)
