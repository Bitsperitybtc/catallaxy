"""Local title-screen test. Input is sent exclusively to displays started here."""
from __future__ import annotations

import argparse
import contextlib
import ctypes as c
import json
import os
from pathlib import Path
import re
import shutil
import socket
import sqlite3
import subprocess as sp
import tempfile
import time

ROOT=Path(__file__).resolve().parents[1]
GODOT=ROOT/".tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
X11=c.CDLL("libX11.so.6")
EVENT=c.CDLL("libXtst.so.6")
X11.XOpenDisplay.restype=c.c_void_p
X11.XStringToKeysym.restype=c.c_ulong
X11.XKeysymToKeycode.restype=c.c_ubyte


def stop(child):
    if child.poll() is not None:return
    child.terminate()
    try:child.wait(timeout=6)
    except sp.TimeoutExpired:
        child.kill()
        child.wait(timeout=5)


def ephemeral():
    with socket.socket() as sock:
        sock.bind(("127.0.0.1",0))
        return sock.getsockname()[1]


class Window:
    width=1440
    height=810

    def __init__(self,root,folder,label,port,*flags):
        self.root=root
        self.out=folder
        self.label=label
        self.port=port
        self.flags=list(flags)
        self.log=folder/(label+".log")
        self.clean=contextlib.ExitStack()

    def __enter__(self):
        try:return self.launch()
        except BaseException:
            self.clean.close()
            raise

    def command(self):
        return [str(GODOT),"--path",str(ROOT/"game"),"--display-driver","x11","--rendering-driver","vulkan",
                "--rendering-method","forward_plus","--resolution",f"{self.width}x{self.height}","--position","0,0",
                "--disable-vsync","--max-fps","60","--audio-driver","Dummy","--","--menu","--port",str(self.port),*self.flags]

    def launch(self):
        xvfb=os.environ.get("CATA_XVFB",shutil.which("Xvfb"))
        if not xvfb:raise SystemExit("Xvfb für die private Grafikprobe fehlt")
        folder=self.root/self.label
        folder.mkdir()
        (folder/"auth").touch(mode=0o600)
        # Each client has a separate display and shader cache. Only local
        # application data is shared, just as on one Linux desktop.
        self.env=dict(os.environ,XAUTHORITY=str(folder/"auth"),XDG_DATA_HOME=str(self.root/"data"),
            XDG_CACHE_HOME=str(folder/"cache"),XDG_CONFIG_HOME=str(folder/"config"),
            DOTNET_ROOT=str(ROOT/".tools/dotnet"),DOTNET_NOLOGO="1",DOTNET_CLI_TELEMETRY_OPTOUT="1")
        self.env.pop("WAYLAND_DISPLAY",None)
        for key in ("XDG_DATA_HOME","XDG_CACHE_HOME","XDG_CONFIG_HOME"):
            Path(self.env[key]).mkdir(exist_ok=True)
        index=next(i for i in range(310,890) if not Path(f"/tmp/.X{i}-lock").exists()
                   and not Path(f"/tmp/.X11-unix/X{i}").exists())
        self.env["DISPLAY"]=f":{index}"
        cookie=sp.check_output(["mcookie"],text=True).strip()
        sp.run(["xauth","add",self.env["DISPLAY"],".",cookie],env=self.env,check=True)
        read,write=os.pipe()
        with os.fdopen(read,"rb") as ready:
            try:
                self.screen=sp.Popen([xvfb,self.env["DISPLAY"],"-displayfd",str(write),"-auth",self.env["XAUTHORITY"],
                    "-screen","0",f"{self.width}x{self.height}x24","-nolisten","tcp","-noreset"],
                    env=self.env,pass_fds=(write,))
                self.clean.callback(stop,self.screen)
            finally:os.close(write)
            import select
            assert select.select([ready],[],[],8)[0] and ready.readline().strip()==str(index).encode(),"Displaystart"
        assert self.screen.poll() is None
        # Xlib resolves the cookie from the current environment at connect.
        previous=os.environ.get("XAUTHORITY")
        try:
            os.environ["XAUTHORITY"]=self.env["XAUTHORITY"]
            self.display=c.c_void_p(X11.XOpenDisplay(self.env["DISPLAY"].encode()))
            assert self.display,"XOpenDisplay"
            self.clean.callback(X11.XCloseDisplay,self.display)
        finally:
            if previous is not None:os.environ["XAUTHORITY"]=previous
            else:os.environ.pop("XAUTHORITY",None)
        log=self.clean.enter_context(self.log.open("wb"))
        self.app=sp.Popen(self.command(),env=self.env,stdout=log,stderr=sp.STDOUT)
        self.clean.callback(stop,self.app)
        self.wait("CATALLAXY_MENU_READY")
        # A bare X server has no window manager. With PointerRoot focus a
        # mouse grab can emit FocusOut at release and cancel a movement.
        windows=sp.check_output(["xwininfo","-root","-tree"],env=self.env,text=True)
        target=re.search(r'^\s*(0x[\da-fA-F]+)\s+"[^"]*Catallaxy[^"]*"',windows,re.M)
        assert target,windows
        self.window=c.c_ulong(int(target[1],16))
        X11.XSetInputFocus(self.display,self.window,2,0)
        self.flush(.15)
        self.focused()
        self.move(630,555)
        return self

    def __exit__(self,typ,value,trace):
        if typ is not None:print(self.log.read_text()[-1400:] if self.log.exists() else self.label)
        self.clean.close()

    def wait(self,word,count=1,timeout=27):
        deadline=time.monotonic()+timeout
        while time.monotonic()<deadline:
            text=self.log.read_text(errors="replace")
            if "ERROR:" in text or self.app.poll() is not None:break
            if text.count(word)>=count:
                time.sleep(1.7 if word=="CATALLAXY_MENU_READY" else .62)
                print(self.label,word,count,flush=True)
                return
            time.sleep(.09)
        raise AssertionError(f"{self.label} {word} {count}")

    def flush(self,seconds):
        X11.XSync(self.display,0)
        time.sleep(seconds)

    def focused(self):
        value,revert=c.c_ulong(),c.c_int()
        X11.XGetInputFocus(self.display,c.byref(value),c.byref(revert))
        assert value.value==self.window.value,"Fenster hat Fokus verloren"

    def key(self,name,hold=.065):
        code=X11.XKeysymToKeycode(self.display,c.c_ulong(X11.XStringToKeysym(name.encode())))
        assert code and self.screen.poll() is None
        for down in (1,0):
            assert EVENT.XTestFakeKeyEvent(self.display,code,down,0)
            self.flush(hold if down else .13)

    def move(self,x,y):
        assert self.screen.poll() is None
        assert EVENT.XTestFakeMotionEvent(self.display,0,int(x*self.width/1440),int(y*self.height/810),0)
        self.flush(.095)

    def click(self,x,y,button=1):
        self.focused()
        self.move(x,y)
        for down in (1,0):
            assert EVENT.XTestFakeButtonEvent(self.display,button,down,0)
            self.flush(.095)

    def shot(self,name):
        time.sleep(.27)
        sp.run(["import","-window","root",str(self.out/f"{name}.png")],env=self.env,check=True,timeout=8)

    def settings(self):
        self.key("Escape")
        time.sleep(.34)

    def back(self,count):
        self.settings()
        self.click(830,632)
        self.wait("CATALLAXY_MENU_READY",count)

    def done(self):
        self.key("Escape")
        assert self.app.wait(timeout=16)==0
        assert "ERROR:" not in self.log.read_text()


def gallery(root,out):
    people="Kael Iven Liora Sera Orren Nyra Fenna Tamo".split()
    with Window(root,out,"Glocke",ephemeral(),"--door-log") as win:
        win.shot("Warte")
        win.key("g")
        win.move(987,366)
        assert EVENT.XTestFakeButtonEvent(win.display,1,1,0)
        win.flush(.15)
        for i in range(5):win.move(1007+42*i,361)
        assert EVENT.XTestFakeButtonEvent(win.display,1,0,0)
        win.flush(.18)
        win.shot("Gedreht")
        for i,hero in enumerate(people):
            if i:
                if i%2:win.key("Right")
                else:win.click(122+(i%4)*122,259+(i//4)*48)
            win.move(704,505)
            for j in range(3):
                if (i+j)%2:win.key(str(j+1))
                else:win.click(803+206*j,727)
                win.shot(f"{hero}-{j+1}")
            win.key("space")
        win.click(1260,149)
        win.shot("Ruf")
        win.done()
        log=win.log.read_text()
    assert "ERROR:" not in log and "WARNING:" not in log
    assert "DOOR_PICK Fenna Lynx" in log and "DOOR_PICK Tamo Turret" in log
    assert re.findall("DOOR_PICK (\\w+)",log)==people,log
    assert re.findall("DOOR_SALUTE (\\w+) Wave",log)==people,log
    assert re.findall("DOOR_BELL (\\w+)",log)==[people[0],people[-1]],log
    assert float(re.search("DOOR_TURN Kael (-?[0-9.]+)",log)[1])>1
    chosen=re.findall("DOOR_SERVICE (\\w+) (\\d) (.+)",log)
    assert [(h,j) for h,j,_ in chosen]==[(h,str(j)) for h in people for j in (1,2,3)],log
    assert all(label.strip() for h,j,label in chosen)
    home=root/"data/godot/app_userdata/Catallaxy"
    assert not (home/"realm.db").exists() and not list(home.rglob("*.txt"))
    print("GALLERY_OK",len(people),"classes",len(chosen),"services 2 bells 8 greetings 1 turn")


def read_world(root):
    path=root/"data/godot/app_userdata/Catallaxy/realm.db"
    with contextlib.closing(sqlite3.connect(path.as_uri()+"?mode=ro",uri=True)) as db:
        assert db.execute("pragma integrity_check").fetchone()==("ok",)
        return json.loads(db.execute("select body from world where slot=1").fetchone()[0])


def probe(root,out):
    port=ephemeral()
    with Window(root,out,"Hof",port,"--hero","Kael") as owner:
        owner.shot("Aufbruch")
        owner.key("Return")
        owner.wait("CLIENT_READY Kael")
        owner.shot("Dorf")
        with Window(root,out,"Gast",port,"--hero","Iven") as partner:
            partner.key("Tab")
            partner.key("Down")
            partner.shot("Beitreten")
            partner.key("Return")
            partner.wait("CLIENT_READY Iven")
            partner.shot("Besuch")
            owner.shot("Begegnung")
            partner.back(2)
            partner.shot("Gastplatz")
            assert "LOCAL_WORLD_DONE" not in partner.log.read_text()
            partner.key("Return")
            partner.wait("CLIENT_READY Iven",2)
            partner.back(3)
            partner.done()
        owner.click(1027,493,3)
        time.sleep(2.35)
        owner.shot("AmWeg")
        owner.settings()
        owner.shot("Optionen")
        owner.click(830,632)
        owner.wait("CATALLAXY_MENU_READY",2)
        owner.shot("Fortsetzen")
        first=read_world(root)
        assert len(first["Heroes"])==2 and first["Tick"]>1
        assert "LOCAL_WORLD_DONE exit=0" in owner.log.read_text()
        owner.key("Return")
        owner.wait("CLIENT_READY Kael",2)
        owner.shot("Rueckkehr")
        owner.back(3)
        saved=read_world(root)
        assert first["Heroes"].keys()==saved["Heroes"].keys() and saved["Tick"]>first["Tick"]
        kael=lambda a:next(c for c in a["Heroes"].values() if c["Kind"]==0)
        before,after=kael(first),kael(saved)
        print("CONTINUE",before["Position"],after["Position"],flush=True)
        assert (before["Position"]["X"]-5.717)**2+(before["Position"]["Y"]-3.834)**2<.55**2,"did not approach the selected point"
        assert before["Position"]==after["Position"],"moved on startup"
        assert owner.log.read_text().count("LOCAL_WORLD_DONE exit=0")==2
        owner.key("Down")
        owner.key("Down")
        owner.key("Return")
        owner.wait("CATALLAXY_PRACTICE_READY")
        owner.key("F7")
        owner.shot("Uebung")
        owner.back(4)
        owner.key("Down")
        owner.key("Return")
        owner.wait("CLIENT_READY Kael",3)
        owner.shot("Grauwacht")
        owner.key("Escape")
        owner.back(5)
        owner.done()
        final=read_world(root)
        assert saved["Heroes"].keys()==final["Heroes"].keys() and final["Tick"]>saved["Tick"]
        assert owner.log.read_text().count("LOCAL_WORLD_DONE exit=0")==3
        print("MENU_OK clients=2 heroes=2 modes=4 owned=3 saved=",before["Position"],"ticks",
              first["Tick"],saved["Tick"],final["Tick"])


def failures(root,out):
    port=ephemeral()
    db=root/"data/godot/app_userdata/Catallaxy/realm.db"

    @contextlib.contextmanager
    def host():
        with (out/"Welt.log").open("a") as log:
            child=sp.Popen([str(ROOT/".tools/dotnet/dotnet"),str(ROOT/"server/bin/Release/net10.0/Server.dll"),
                "--port",str(port),"--save",str(db),"--watch-input"],
                stdin=sp.PIPE,stdout=sp.PIPE,stderr=log,text=True)
            try:
                line=child.stdout.readline()
                log.write(line)
                assert line.startswith("CATALLAXY_WORLD_READY"),line
                yield child
            finally:
                child.stdin.close()
                if child.poll() is None:child.wait(timeout=9)
                log.write(child.stdout.read())
                child.stdout.close()

    with Window(root,out,"Gast",port,"--hero","Kael") as player:
        player.key("Down")
        player.key("Return")
        player.wait("LOCAL_UNAVAILABLE")
        player.shot("Warten")
        with host() as first:
            player.key("Return")
            player.wait("CLIENT_READY Kael")
            with Window(root,out,"Zweiter",port,"--hero","Kael") as double:
                double.key("Down")
                double.key("Return")
                double.wait("LOCAL_UNAVAILABLE")
                double.shot("Doppelt")
                double.key("Escape")
                double.wait("CATALLAXY_MENU_READY",2)
                double.key("Up")
                double.key("Return")
                double.wait("LOCAL_UNAVAILABLE",2)
                double.shot("Belegt")
                double.key("Escape")
                double.wait("CATALLAXY_MENU_READY",3)
                double.done()
            assert first.poll() is None and len(read_world(root)["Heroes"])==1
            first.kill()
            first.wait(timeout=4)
            player.wait("LOCAL_UNAVAILABLE",2)
            player.shot("Abgebrochen")
        before=read_world(root)
        with host() as second:
            player.click(543,448)
            player.wait("CLIENT_READY Kael",2)
            player.shot("WiederDa")
            player.back(2)
            assert second.poll() is None,"joined window stopped someone else's host"
        assert second.returncode==0
        player.done()
        after=read_world(root)
        assert before["Heroes"].keys()==after["Heroes"].keys() and after["Tick"]>before["Tick"]
    # Unreadable test world and profile must never be replaced by an empty one.
    invalid=root/"bad.db"
    invalid.write_bytes(b"unlesbarer Spielstand")
    with Window(root,out,"Beschaedigt",port,"--hero","Tamo","--save",str(invalid)) as test:
        test.shot("Hinweis")
        test.key("Return")
        test.wait("LOCAL_UNAVAILABLE")
        assert "Spielstand nicht lesbar" in test.log.read_text()
        test.shot("Defekt")
        test.key("Escape")
        test.wait("CATALLAXY_MENU_READY",2)
        test.done()
    assert invalid.read_bytes()==b"unlesbarer Spielstand"
    ticket=db.parent/"profiles/Profil-Fenna.txt"
    ticket.write_text("fehlerhaft")
    with Window(root,out,"Profil",port,"--hero","Fenna") as test:
        test.key("Return")
        test.wait("LOCAL_UNAVAILABLE")
        assert "Profil nicht lesbar" in test.log.read_text()
        test.shot("KeinProfil")
        test.key("Escape")
        test.wait("CATALLAXY_MENU_READY",2)
        test.done()
    assert ticket.read_text()=="fehlerhaft"
    print("RECOVERY_OK absent duplicate occupied crash retry=2 corrupt=2 heroes=1")


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--errors",action="store_true",help="Erneuter Beitritt und beschädigte Testdateien")
    cli.add_argument("--gallery",action="store_true",help="Auswahl aller Figuren und Weltfähigkeiten")
    args=cli.parse_args()
    folder=args.out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-start-") as work:
        (failures if args.errors else gallery if args.gallery else probe)(Path(work),folder)
