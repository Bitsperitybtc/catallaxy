"""Abwehr, erste und zweite Technik nebeneinander mit echten Godot-Ereignissen zeigen."""
import argparse
import array
import json
from pathlib import Path
import math
import re
import shutil
import subprocess as sp
import tempfile


ROOT=Path(__file__).resolve().parents[1]
GODOT=ROOT/".tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
TAKES={
    "Langsam":("Maus B mit Zeitlupe","--mouse --shift --tech-slow","W","Q","E"),
    "A":("Maus A","--mouse --direct","W","D","F"),
    "B":("Maus B","--mouse --shift","W","Q","E"),
    "Ziffern":("WASD A","--wasd --direct","F","Key1","Key2"),
    "Seite":("WASD A mit Maustasten","--wasd --direct --side-test","F","MouseXbutton1","MouseXbutton2"),
    "Wechsel":("WASD B mit Vorschau","--wasd --shift --tech-preview","F","Q","E")
}
FF=["ffmpeg","-v","error","-nostdin"]
ENC=["-c:v","libx264","-preset","faster","-threads","6","-crf","16","-pix_fmt","yuv420p",
     "-c:a","aac","-b:a","192k","-movflags","+faststart"]


def run(folder):
    if folder.exists() and any(folder.iterdir()):raise SystemExit("Neuen Ausgabeordner wählen")
    folder.mkdir(exist_ok=True,parents=True)
    sp.run([str(ROOT/"catallaxy"),"build"],cwd=ROOT,check=True)
    with tempfile.TemporaryDirectory(prefix="catallaxy-kombi-") as work:
        raw=Path(work)
        game=raw/"game"
        shutil.copytree(ROOT/"game",game)
        # Movie Maker uses the project override even with --resolution.
        cfg=game/"project.godot"
        cfg.write_text(cfg.read_text().replace("window_width_override=1280","window_width_override=1920")
                       .replace("window_height_override=720","window_height_override=1080"))
        for code,(label,flags,*_) in TAKES.items():
            dest=folder/code
            dest.mkdir()
            source=raw/(code+".avi")
            images=raw/code
            images.mkdir()
            with (dest/"ablauf.log").open("w") as log:
                sp.run([str(GODOT),"--path",str(game),"--rendering-method","forward_plus","--rendering-driver","vulkan",
                        "--fixed-fps","60","--disable-vsync","--write-movie",str(source),"--quit-after","1210",
                        "--","--train","--chain","--tech-check","--trace",str(images),"--quality","1",*flags.split()],
                       stdout=log,stderr=sp.STDOUT,check=True,timeout=390)
            for name in {"Seite":["Konflikt","Maustasten","Kombi-259"],"Wechsel":["Kombi-392"],"A":["Kombi-217"]}.get(code,[]):
                shutil.copyfile(images/f"Kael-{name}.png",dest/(name+".png"))
            sp.run([*FF,"-i",str(source),*ENC,str(dest/"Kael.mp4")],check=True)
            print("Fertig",label,flush=True)
            source.unlink()
def inspect(path,frames):
    data=json.loads(sp.check_output(["ffprobe","-v","error","-show_streams","-of","json",str(path)]))
    video,sound=data["streams"]
    assert video["width"]==1920 and video["height"]==1080 and video["r_frame_rate"]=="60/1",path
    assert int(video["nb_frames"])==frames and abs(float(sound["duration"])-frames/60)<.027,path
    pcm=array.array("h",sp.check_output([*FF,"-i",str(path),"-ac","1","-ar","16000","-f","s16le","-"]))
    rms=math.sqrt(sum(x*x for x in pcm)/len(pcm))/32768
    assert .001<rms<.36,(path,rms)
    return 20*math.log10(rms)


def compare(folder,path):
    filters=[]
    cmd=[*FF,"-filter_complex_threads","3"]
    for i,code in enumerate(("A","B","Ziffern","Seite")):
        cmd+=["-i",str(folder/code/"Kael.mp4")]
        filters.append(f"[{i}:v]trim=start_frame=54:end_frame=534,setpts=PTS-STARTPTS,"
                       f"crop=1032:1080:(iw-ow)/2:0,scale=960:1006:flags=lanczos,setsar=1[v{i}]")
    labels=[
        ("Maus   ·   A", "Parade  W      Schulter  D      Fang  F", "Maus   ·   B", "W      Umschalt + Q      Umschalt + E"),
        ("WASD   ·   1 / 2","Parade  F      Schulter  1      Fang  2","WASD   ·   M4 / M5", "F      Maustaste 4      Maustaste 5")]
    for pair,(a,b,c,d) in enumerate(labels):
        first=pair*2
        text=""
        for pos,s in enumerate((a,b,c,d)):
            x=480 if pos<2 else 1440
            name=pos%2==0
            font="DejaVuSerif-Bold.ttf" if name else "DejaVuSans-Bold.ttf"
            tint="f6d594" if name else "c3e6e5"
            text+=(f",drawtext=fontfile=/usr/share/fonts/truetype/dejavu/{font}:text='{s}':"
                   f"x={x}-(text_w/2):y={20 if name else 53}-(text_h/2):fontsize={25 if name else 20}:fontcolor=0x{tint}")
        filters.append(f"[v{first}][v{first+1}]hstack,pad=1920:1080:0:74:color=0x0d1d2b,"
                       f"drawbox=x=958:y=0:w=4:h=1080:color=0xc4a873:t=fill{text}[p{pair}]")
        filters.append(f"[{first}:a]atrim=start=0.9:duration=8,asetpts=PTS-STARTPTS,aresample=48000[a{pair}]")
    filters.append("[p0][a0][p1][a1]concat=n=2:v=1:a=1[bild][ton]")
    sp.run([*cmd,"-filter_complex",";".join(filters),"-map","[bild]","-map","[ton]",*ENC,str(path)],check=True)
    inspect(path,960)


def report(folder):
    lines=["# Konter und Stoß","",
           "Bei beiden Vergleichen sind dieselben sieben Kampfbefehle zu sehen.",
           "Der [Vergleich](Vergleich.mp4) zeigt zuerst A und B mit Mausbewegung. Ab Sekunde acht spielen die beiden WASD-Belegungen. "
           "Das Bild zeigt je einen mittigen Ausschnitt, der Ton kommt jeweils vom linken Lauf. Jeder Link in der Tabelle öffnet den ganzen Bildschirm inklusive Einlauf.",
           "","| Lauf | Parade | Schulterstoß | Klingenfang | Eingaben | Schaden | Empfang bis Start | Ton RMS |",
           "| --- | --- | --- | --- | ---: | ---: | ---: | ---: |"]
    for code,(label,flags,w,d,f) in TAKES.items():
        dest=folder/code
        log=(dest/"ablauf.log").read_text()
        assert "ERROR:" not in log and "TECH_OK" in log and "win=399 loss=0 damage=310" in log
        slow=code=="Langsam"
        assert ("TECH_CLOCK t=479 elapsed=958 rate=30" if slow else "TECH_CLOCK t=479 elapsed=479 rate=60") in log
        rms=inspect(dest/"Kael.mp4",1023 if slow else 544)
        keys=re.findall(r"^TECH_PRESS (\d+) code=(\w+) shift=(\w+) button=(\w+) focus=(\d+)",log,re.M)
        actions=re.findall(r"^TECH_CAST (\d+) slot=(\w+) allowed=(\d+) start=(\d+) target=(\d+) result=(\w+)",log,re.M)
        assert len(actions)==len(keys)==7
        labels=[]
        for i,(button,step,chord) in enumerate(zip("EEQWDQF",[56,119,172,215,252,290,384],["E","E","Q",w,d,"Q",f])):
            target="2" if button=="F" else "1"
            shift="--shift" in flags and button in "DF"
            assert keys[i]==(str(step),chord,str(shift),button,target)
            assert actions[i]==(str(step),button,str(step),str(step),target,"Started")
            labels.append(("Umschalt + " if shift else "")+{"Key1":"1","Key2":"2","MouseXbutton1":"M4","MouseXbutton2":"M5"}.get(chord,chord))
        lines.append(f"| [{label}]({code}/Kael.mp4) | {labels[3]} | {labels[4]} | {labels[6]} | 7 | 310 | 0 Schritte | {rms:.1f} dBFS |")
    inspect(folder/"Vergleich.mp4",960)
    lines+=["","Die Ereignisse stammen aus einem Skript am Godot-Fenster. Weder ein menschlicher Reaktionstest noch ein GPU-Benchmark. "
           "Nach der Wahl einer Belegung übt Kael an der normalen Spielfigur. Die Simulation läuft ohne vorbereitete Treffer. "
           "Schritte 56 und 119 verbinden und ziehen nach, 172 setzt den ersten Hieb. "
           "Die Abwehr beginnt in Schritt 215. Der Konter in Schritt 221 verlängert das Zeitfenster. "
           "In 252 beginnt der Stoß, in 290 der neu ausgerichtete zweite Hieb. Der Klingenfang aus Schritt 384 zerstört den Splitter in 399. "
           "Kael verliert keine Lebenspunkte.","",
           "Mit den Maustasten prüft der Lauf auch die [Warnung beim Konflikt](Seite/Konflikt.png) und [beide neuen Tasten](Seite/Maustasten.png). "
           "Im Vorschaulauf wird die Umschalttaste vor der gewählten Taste losgelassen. Frühe Zielwahl mit Rechtsklick und Esc abgebrochen, kein zusätzlicher Befehl. "
           "Halbes Tempo braucht für 479 Schritte 958 Takte. Alle Einzelaufnahmen mit festem Bildtakt und 1920 × 1080. "
           "Zum Nachspielen `./catallaxy kombi`, zum Wiederholen der Messung `python3 tests/technik.py NEUER_ORDNER` mit FFmpeg, DejaVu und lokalem Grafikdisplay.",""]
    (folder/"Bericht.md").write_text("\n".join(lines))
    print("TECH_PROOF_OK attempts=42 started=42 views=6 comparison=960 frames")


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("out",type=Path)
    cli.add_argument("--report",action="store_true")
    args=cli.parse_args()
    folder=args.out.resolve()
    if not args.report:run(folder)
    if not (folder/"Vergleich.mp4").exists():compare(folder,folder/"Vergleich.mp4")
    report(folder)
