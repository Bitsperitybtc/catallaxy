"""Check the real cursor, including its hotspot, on our disposable X11 display."""
import argparse
import ctypes as c
from pathlib import Path
import subprocess as sp
import tempfile
import time
from fenster import X11,Window,ephemeral
from tasten import training,hold


class Mouse(c.Structure):
    _fields_=[("x",c.c_short),("y",c.c_short),("width",c.c_ushort),("height",c.c_ushort),
              ("dx",c.c_ushort),("dy",c.c_ushort),("serial",c.c_ulong),("pixels",c.POINTER(c.c_ulong))]


def snap(win,name,x,y,width=44,aim=False):
    win.move(x,y)
    time.sleep(.28)
    win.focused()
    assert win.screen.poll() is None
    ext=c.CDLL("libXfixes.so.3")
    ext.XFixesGetCursorImage.restype=c.POINTER(Mouse)
    raw=ext.XFixesGetCursorImage(win.display)
    try:
        info=raw.contents
        hit=round(width/2) if aim else round(width/16)
        # Compare actual XFixes pixels, not in-game flags or the SVG buffer.
        pattern=tuple(p&0xffffffff for p in info.pixels[:info.width*info.height])
        print(name,info.x,info.y,"size",info.width,info.height,"tip",info.dx,info.dy,
              "opaque",sum(p>>24==255 for p in pattern))
        sp.run(["ffmpeg","-v","error","-nostdin","-f","x11grab","-framerate","30","-draw_mouse","1",
                "-video_size",f"{win.width}x{win.height}","-i",win.env["DISPLAY"],
                "-frames:v","1","-threads","1",str(win.out/(name+".png"))],env=win.env,check=True,timeout=8)
        assert info.x==x and info.y==y
        assert info.width==info.height==width
        assert info.dx==info.dy==hit
        assert sum(p>>24==255 for p in pattern)>width*width*.16
        return pattern
    finally:
        X11.XFree(raw)


def examine(root,out):
    with Window(root,out,"Stift",ephemeral(),"--hero","Kael","--key-check") as win:
        training(win)
        walk=snap(win,"Gehen",826,508)
        attack=snap(win,"Gegner",881,406)
        assist=snap(win,"Freund",595,495)
        menu=snap(win,"Leiste",1019,761)
        win.settings()
        win.click(420,342)
        win.key("Escape")
        hold(win,"e",True)
        aim=snap(win,"Ziel",888,415,aim=True)
        win.key("Escape")
        hold(win,"e",False)
        assert "KEY_CAST" not in win.log.read_text()
        assert len({walk,attack,assist,menu,aim})==5
        win.settings()
        for width in (38,48,60,74,44):
            win.click(423,674)
            snap(win,"Stufe"+str(width),450,674,width)
        win.click(830,632)
        win.wait("CATALLAXY_MENU_READY",2)
        assert snap(win,"Auswahl",855,478)==walk
        win.done()
    print("CURSOR_OK states=5 sizes=5 hotspot arrows crosshair escape reload")


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    folder=cli.parse_args().out.resolve()
    folder.mkdir(exist_ok=True,parents=True)
    if any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    with tempfile.TemporaryDirectory(prefix="catallaxy-cursor-") as work:
        examine(Path(work),folder)
