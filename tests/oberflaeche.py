"""Check scaled game controls with actual X11 input on isolated displays."""
import argparse
import json
from pathlib import Path
import tempfile
import time
from fenster import Window,ephemeral
from tasten import training


def menu(scale,x,y):
    return round(720+scale*(x-720)),round(405+scale*(y-405))


def back(win,scale):
    win.settings()
    win.click(*menu(scale,830,632))
    win.wait("CATALLAXY_MENU_READY",2)
    win.done()


def toolbar(win,scale,x,y):
    # The toolbar grows down and left from the edge of the viewport.
    win.click(round(1411+(x-1411)*scale),round(22+(y-22)*scale))


def party(root,out):
    port=ephemeral()
    with Window(root,out,"Helferin",port,"--hero","Sera","--alone","--ui-scale","115",
                "--bar-scale","130","--key-check") as owner:
        owner.key("Return")
        owner.wait("CLIENT_READY Sera")
        with Window(root,out,"Reisender",port,"--hero","Kael","--profile","Gast1",
                    "--ui-scale","85","--bar-scale","80","--key-check") as guest:
            guest.key("Down")
            guest.key("Return")
            guest.wait("CLIENT_READY Kael")
            toolbar(owner,1.15,1218,40)
            owner.wait("KEY_LAYER Social")
            owner.shot("Einladung")
            owner.click(*menu(1.15,913,231))
            time.sleep(.48)
            toolbar(guest,.85,1352,40)
            guest.wait("KEY_LAYER Dialog")
            guest.shot("Annehmen")
            guest.click(*menu(.85,720,257))
            time.sleep(.59)
            # Sending the invitation already closed the host's dialog.
            owner.click(280,201,3)
            owner.click(280,201)
            owner.move(280,201)
            owner.shot("Ziel")
            owner.key("w")
            owner.wait("KEY_WORLD Sera W target=Kael",timeout=6)
            owner.wait("KEY_REPLY Sera W Started target=Kael gap=0.00",timeout=6)
            guest.shot("Empfang")
            assert "KEY_WORLD Kael" not in guest.log.read_text()
            for index,(name,x,y) in enumerate([("Map",1082,40),("Guide",1218,83),
                                                ("War",1082,83),("Menu",1352,83)]):
                player,scale=(guest,.85) if index%2==0 else (owner,1.15)
                toolbar(player,scale,x,y)
                player.wait("KEY_LAYER "+name)
                player.shot(name)
                player.key("Escape")
                time.sleep(.31)
            back(guest,.85)
        back(owner,1.15)
    print("SCALE_PARTY_OK menu=115/85 bar=130/80 invite join assist=W edge=280,201")


def options(root,out):
    inputs=root/"data/godot/app_userdata/Catallaxy/input.json"
    inputs.parent.mkdir(parents=True,exist_ok=True)
    raw=b'{"SettingsVersion":1,"Scale":'
    inputs.write_bytes(raw)
    with Window(root,out,"Optionen",ephemeral(),"--hero","Kael","--key-check") as win:
        training(win)
        win.settings()
        win.shot("Wiederherstellung")
        assert inputs.read_bytes()==raw
        # The menu itself moves while changing its scale.
        for scale in [1,1.05,1.10]:
            win.click(*menu(scale,1082,528))
        def click(x,y):win.click(*menu(1.15,x,y))
        for _ in range(3):click(1082,575)
        for x,y in [(917,228),(1081,288),(917,348),(906,415),(800,471),(1032,471),
                    (404,457),(384,510),(365,566),(441,621),(419,342),(541,231),(443,284)]:
            click(x,y)
        win.move(713,678)
        win.shot("Angepasst")
        win.key("Escape")
        win.shot("Sicht")
        data=json.loads(inputs.read_text())
        backup=list(inputs.parent.glob("input.json.*.defekt"))
        assert len(backup)==1 and backup[0].read_bytes()==raw
        for key,value in dict(Interface=1.15,Scale=1.3,Profile=1,Variant=1,Preview=True,
                              Reduced=True,NoShake=True,Symbols=False,Quiet=True,SilentChoir=True,
                              NoChat=True,Sound=.6,Ambience=.75,Music=.32,Quality=2).items():
            assert abs(data[key]-value)<.0001,(key,value,data)
        back(win,1.15)
    with Window(root,out,"Neustart",ephemeral(),"--hero","Kael","--key-check") as win:
        training(win)
        win.wait("KEY_TRAIN Kael Free Wasd Shift")
        win.settings()
        win.shot("Gespeichert")
        for scale in [1.15,1.1,1.05,1,.95,.9,.85]:
            win.click(*menu(scale,917,528))
        for _ in range(6):win.click(*menu(.85,917,575))
        win.shot("Klein")
        win.key("Escape")
        win.shot("KleinSicht")
        back(win,.85)
        data=json.loads(inputs.read_text())
        assert data["Interface"]==.85 and data["Scale"]==.8,data
    print("SCALE_OPTIONS_OK corrupt saved settings=15 restart slider=85..115/80..130")


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--options",action="store_true")
    args=cli.parse_args()
    folder=args.out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-scale-") as work:
        (options if args.options else party)(Path(work),folder)
