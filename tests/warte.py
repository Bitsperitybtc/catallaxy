"""Render the bell tower, title and window icon to an empty local folder."""
import argparse
import os
from pathlib import Path
import struct
import subprocess as sp
from tempfile import TemporaryDirectory

ROOT=Path(__file__).resolve().parents[1]
GODOT=ROOT/".tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
PEOPLE="Kael Iven Liora Sera Orren Nyra Fenna Tamo".split()


def inspect(folder,small):
    for filename,expected in [("Splash",(800,344)),("Icon",(256,256))]+[
        (f"{person}-{pose}",(960,540) if small else (1920,1080)) for person in PEOPLE for pose in ("Gruss","Warte")]:
        with (folder/(filename+".png")).open("rb") as stream:
            assert struct.unpack_from(">II",stream.read(24),16)==expected,filename
    assert (folder/"Runde.log").read_text().count("BELL_GALLERY_OK")==1
    print("BELL_REVIEW_OK 2 marks 8 heroes 16 portraits",folder)


def record(out,small,movie):
    out.mkdir(parents=True,exist_ok=True)
    if any(out.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    sp.run([str(ROOT/"catallaxy"),"build"],cwd=ROOT,check=True)
    with TemporaryDirectory(prefix="catallaxy-auswahl-") as work:
        env=dict(os.environ,DOTNET_ROOT=str(ROOT/".tools/dotnet"),XDG_DATA_HOME=work)
        def run(name,options,arguments):
            path=out/(name+".log")
            with path.open("wb") as fd:
                sp.run([str(GODOT),"--path",str(ROOT/"game"),"--fixed-fps","60","--disable-vsync",
                        *options,"--","--menu",*arguments],cwd=ROOT,env=env,stdout=fd,stderr=sp.STDOUT,
                       timeout=720,check=True)
            data=path.read_text()
            assert "ERROR:" not in data and "WARNING:" not in data,path
        hd=["--audio-driver","Dummy","--resolution","1920x1080"]
        for title in ("Icon","Splash"):
            args=["--imprint",str(out/f"{title}.png")]
            run(title,hd,args+["--mark"] if title=="Icon" else args)
        run("Runde",hd[:-1]+["960x540" if small else hd[-1]],
            ["--menu-gallery","--trace",str(out),"--low" if small else "--high"])
        inspect(out,small)
        if movie:
            temp=Path(work)/"aufnahme.avi"
            run("Glockenwarte",["--write-movie",str(temp)],["--menu-gallery","--period","222","--high"])
            sp.run(["ffmpeg","-v","error","-nostdin","-i",str(temp),"-threads","6","-c:v","libx264",
                    "-pix_fmt","yuv420p","-preset","veryfast","-crf","16","-c:a","aac","-movflags","+faststart",
                    str(out/"Glockenwarte.mp4")],check=True)
        assert not list(Path(work).rglob("*.db")),"Die Auswahl hat eine Welt angelegt"


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--small",action="store_true",help="960 × 540 mit reduzierten Bewegungen")
    cli.add_argument("--movie",action="store_true",help="Zusätzlich den vertonten Rundgang aufnehmen")
    a=cli.parse_args()
    record(a.out.resolve(),a.small,a.movie)
