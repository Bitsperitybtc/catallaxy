"""Check the combat log, the mixed sound and three real camera runs."""
from pathlib import Path
import argparse
import csv
import re
import subprocess as sp
import takes
import numpy as np


def transfer(src,out,name):
    args=["ffmpeg","-v","error","-y","-i",str(src)]
    codec=["-c:v","libx264","-preset","fast","-crf","16","-pix_fmt","yuv420p","-threads","6",
           "-c:a","aac","-b:a","192k","-movflags","+faststart"]
    sp.run(args+codec+[str(out/f"{name}.mp4")],check=True)


def comparison(src,out,steps,box):
    size,x,y=box
    w,h=map(int,size.split("x"))
    args=["ffmpeg","-v","error","-y","-i",str(src/"Alt/test.avi"),"-i",str(src/"Spiel/test.avi")]
    crop=f"trim=end_frame={steps},crop={w}:{h}:{x}:{y}"
    title="drawtext=fontfile=/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf:fontsize=31"
    film=f"""
    [0:v]{crop}[old];[1:v]{crop}[new];
    [old]pad={w*2+48}:{h+112}:16:96:color=0x081b25[stage];
    [stage][new]overlay={w+32}:96:shortest=1,
    {title}:fontcolor=0xf5c985:text='Vorher':x=26:y=32,
    {title}:fontcolor=0x7af6cc:text='Jetzt':x={w+45}:y=32,
    drawtext=fontfile=/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf:fontsize=23:fontcolor=0xcad4d7:text='Gleiche Tasten    ·    Halbes Tempo':x=w-tw-26:y=37,
    setpts=2*PTS,fps=60[v];
    [1:a]atrim=end={steps/60},atempo=0.5[a]"""
    sp.run(args+["-filter_complex",film,"-map","[v]","-map","[a]","-c:v","libx264",
        "-preset","fast","-crf","16","-pix_fmt","yuv420p","-threads","6","-c:a","aac","-b:a","192k",
        "-movflags","+faststart",str(out/"Vergleich.mp4")],check=True)


def verify(src,out,prefix,encode,box):
    out.mkdir(parents=True,exist_ok=True)
    performance=src/"Spiel/test.avi"
    n=takes.probe(performance)
    log=performance.with_suffix(".log").read_text()
    assert prefix+"_END pass" in log and "ERROR:" not in log
    rows=[s for s in log.splitlines() if s.startswith(prefix)]
    audio=takes.load(performance)
    print("Frames",n,"peak",np.max(abs(audio)))
    for mode in ("Spiel","Nah","Weniger"):
        path=src/mode/"test.avi"
        data=path.with_suffix(".log").read_text()
        assert "ERROR:" not in data and takes.probe(path)==n,mode
        assert np.array_equal(audio,takes.load(path)),mode
        assert [s for s in data.splitlines() if s.startswith(prefix)]==rows
        (out/f"{mode}.log").write_text(data.split("-----")[0])
    calls=[(int(t),slot,event,cue) for t,slot,event,cue in re.findall(
        r"^CUE (\d+) event=\d+ \w+ (\w+) (\w+) (\w+) focus=",log,re.M)]
    scored=takes.measure(audio,calls,0,src/"waves")
    assert len(scored)>0
    with (out/"Klang.csv").open("w",newline="") as file:
        writer=csv.writer(file)
        writer.writerow(["Schritt","Ton","Abstand_in_Bildern","Korrelation","Pegel"])
        for (tick,cue),(pos,quality,gain) in sorted(scored.items()):
            row=[tick,cue,round(pos/400-tick+1,4),round(quality,4),round(gain,4)]
            if abs(row[2])>1 or quality<.26 or gain<.012:print("Check",*row)
            writer.writerow(row)
    assert all(abs(pos/400-tick+1)<=1 and quality>.26 and gain>.012
        for (tick,cue),(pos,quality,gain) in scored.items())
    print(prefix,"cues",len(scored),"max offset",max(abs(p/400-t+1) for (t,c),(p,q,g) in scored.items()))
    if (src/"Alt").exists():
        old=(src/"Alt/test.log").read_text()
        assert "ERROR:" not in old
        (out/"Vorher.log").write_text(old.split("-----")[0])
        def orders(data):return [s for s in data.splitlines() if s.startswith(prefix+"_KEY")]
        assert orders(old) and orders(old)==orders(log)
        if encode:comparison(src,out,min(n,takes.probe(src/"Alt/test.avi")),box)
    if encode:
        for mode in ("Spiel","Nah","Weniger"):
            transfer(src/mode/"test.avi",out,mode)
            assert takes.probe(out/f"{mode}.mp4")==n
    print("SEQUENCE_OK",prefix,len(rows),n,flush=True)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("src",type=Path)
    cli.add_argument("out",type=Path)
    cli.add_argument("prefix")
    cli.add_argument("--encode",action="store_true")
    cli.add_argument("--box",nargs=3,default=["980x790","596","112"])
    opt=cli.parse_args()
    verify(opt.src,opt.out,opt.prefix,opt.encode,opt.box)
