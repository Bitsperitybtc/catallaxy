"""Exercise remapping, focus changes and training on a private X display."""
import argparse
import ctypes as c
import json
from pathlib import Path
import tempfile
import time
from fenster import X11,EVENT,Window,ephemeral


def hold(win,key,down):
    code=X11.XKeysymToKeycode(win.display,c.c_ulong(X11.XStringToKeysym(key.encode())))
    assert code and win.screen.poll() is None
    assert EVENT.XTestFakeKeyEvent(win.display,code,int(down),0)
    win.flush(.15)


def unfocus(win):
    assert win.screen.poll() is None
    X11.XSetInputFocus(win.display,c.c_ulong(0),0,0)
    win.flush(.31)
    X11.XSetInputFocus(win.display,win.window,2,0)
    win.flush(.32)
    win.focused()


def training(win):
    win.key("Down")
    win.key("Down")
    win.key("Return")
    win.wait("CATALLAXY_PRACTICE_READY")


def action(win,x,y):
    win.click(x,y)
    win.move(630,555)
    time.sleep(.14)


def window_test(out,root):
    settings=root/"data/godot/app_userdata/Catallaxy/input.json"
    with Window(root,out,"Belegung",ephemeral(),"--hero","Kael","--key-check") as win:
        training(win)
        win.settings()
        action(win,934,115)
        action(win,432,265)
        win.key("q")
        win.shot("SchonBelegt")
        win.key("KP_Enter")
        win.shot("Eingabe")
        win.key("Escape")
        win.shot("Abbruch")
        action(win,432,265)
        win.key("F2")
        win.wait("KEY_STORE Mouse Direct W F2")
        data=json.loads(settings.read_text())
        assert data["Mappings"]["Mouse-Direct"]["W"]["Code"]=="F2",data
        win.shot("F2")
        win.key("Escape")
        win.key("F2")
        win.wait("KEY_CAST Free W Started")
        assert "KEY_TRAIN Kael Hunt" not in win.log.read_text()
        hold(win,"Control_L",True)
        win.key("F2")
        hold(win,"Control_L",False)
        win.wait("KEY_TRAIN Kael Hunt")
        win.shot("Jagd")
        win.key("F5")
        win.wait("KEY_TRAIN Kael Free Mouse Direct F2")
        win.settings()
        action(win,934,115)
        action(win,432,224)
        unfocus(win)
        win.wait("KEY_FOCUS_LOST Q Menu")
        win.key("q")
        win.wait("KEY_CAST Free Q Started")
        assert "KEY_STORE Mouse Direct Q" not in win.log.read_text()
        win.key("Tab")
        win.shot("WASD")
        win.key("Tab")
        win.shot("Zurueck")
        win.settings()
        action(win,777,117)
        win.click(830,632)
        win.wait("CATALLAXY_MENU_READY",2)
        win.done()
    with Window(root,out,"Erhalten",ephemeral(),"--hero","Kael","--key-check") as win:
        training(win)
        assert "KEY_TRAIN Kael Free Mouse Direct F2" in win.log.read_text()
        win.shot("Neu")
        win.settings()
        action(win,935,116)
        action(win,405,686)
        time.sleep(.3)
        data=json.loads(settings.read_text())
        assert data["Mappings"]["Mouse-Direct"]["W"]["Code"]=="W",data
        action(win,779,116)
        win.click(830,632)
        win.wait("CATALLAXY_MENU_READY",2)
        win.done()
    assert not (settings.parent/"realm.db").exists()
    print("BINDING_WINDOW_OK conflict reserved cancel F2 control+F2 focus restart reset")


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-keys-") as work:
        window_test(folder,Path(work))
