"""Compare the two audible field runs. Requires the Godot --wave-dir stems."""
from pathlib import Path
import argparse
import re
from takes import load,match,np


def visit(path,foot,reference):
    text=path.with_suffix(".log").read_text()
    assert "ERROR" not in text and "STEG_OK " in text
    assert re.search(r"STEG_OK Liora mode=\w+ travel="+str(87 if foot else 174)+r" geleit=98 route=3",text)
    requests=re.findall(r"^ANFRAGE t=(\d+) (\w+) (\d+)",text,re.M)
    assert [v for _,v,_ in requests]==["Inspect","Accept","Inspect","Decline" if foot else "Accept","Inspect","Accept"]
    assert requests[2][2]==requests[4][2]==requests[5][2]
    frames={int(t):s for t,s in re.findall(r"^STEG (\d+) (.*)",text,re.M)}
    assert "next=<810, 36.77" in frames[426] and "Dialog" in frames[426]
    assert "next=<798, 32.81" in frames[813] and "Dialog" in frames[813]
    assert ("pos=<798." if foot else "pos=<805.") in frames[506]
    assert ("pos=<800." if foot else "pos=<810,") in frames[547]
    assert "pos=<798, 32.81" in frames[963]
    audio=load(path)
    hit,score=match(audio,reference,357*400)
    # Detect accidental matches an equal distance either side of the actual latch.
    nearby=max(match(audio,reference,f*400)[1] for f in (193,221,277,309,447,492,521,707))
    assert abs(hit-357*400)<800 and score>.15 and score>nearby*2
    print(f"{path.stem}. Kontrollpunkt 506 bei {frames[506][4:].split(' Game')[0]}. "
          f"Kette rastet in Bild {hit/400:.2f} ein, Soll 357. "
          f"Korrelation {score:.3f}, höchste Gegenprobe {nearby:.3f}.")
    return [s for t,s in sorted(frames.items()) if t<450]


def main():
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("folder",type=Path)
    cli.add_argument("waves",type=Path)
    args=cli.parse_args()
    ref=np.fromfile(args.waves/"Cables.24000.s16le",dtype="<i2").astype(float)
    one=visit(args.folder/"Schieferbruch.mp4",False,ref)
    two=visit(args.folder/"ZuFuss.mp4",True,ref)
    assert one==two and len(one)>=10
    print(f"{len(one)} identische Stände vor der Abzweigung. Zwei korrekte Zielwechsel und zwei Rückfahrten.")


if __name__=="__main__":
    main()
