"""Check the real Godot recording, then cut normal and quarter-speed comparisons."""
from pathlib import Path
import argparse
import csv
import json
import os
import re
import shutil
import subprocess as sp

os.environ["OPENBLAS_NUM_THREADS"]="1"
import numpy as np


def probe(path):
    tracks = json.loads(sp.check_output(["ffprobe","-v","error","-show_streams","-of","json",str(path)]))["streams"]
    video, audio = tracks
    assert video["width"]==1920 and video["height"]==1080 and video["r_frame_rate"]=="60/1",path
    assert audio["codec_type"]=="audio" and audio["sample_rate"]=="48000"
    return int(video["nb_frames"])


def load(path):
    data = sp.check_output(["ffmpeg","-v","error","-i",str(path),"-map","0:a","-ac","1",
                            "-ar","24000","-f","s16le","-"])
    return np.frombuffer(data,dtype="<i2").astype(float)


def match(audio,ref,expect):
    # Search both sides of the expected onset, including out-of-spec delays.
    start=max(0,expect-1600)
    data=audio[start:expect+1600+len(ref)]
    corr=np.correlate(data,ref,"valid")
    i=corr.argmax()
    signal=data[i:i+len(ref)]
    return start+i,corr[i]/max(1,np.linalg.norm(ref)*np.linalg.norm(signal))


def measure(audio,calls,stop,waves):
    # The same sound may be played for multiple hits in the same step.
    # Such a mixture only supports one distinct time measurement.
    stems={}
    for tick,slot,event,cue in calls:
        ref=np.fromfile(waves/f"{cue}.24000.s16le",dtype="<i2").astype(float)
        if stop>tick and slot=="R" and event=="Windup":
            ref=ref[:(stop-tick)*400]
        stems[tick,cue]=ref[:min(9600,len(audio)-(tick+3)*400)]
    # For dense bursts, subtract the other fitted cues and estimate again.
    # Timing comes from the audio, not from quantizing to the nearest tick.
    residual=audio.copy()
    hits={}
    for _ in range(3):
        for key in sorted(stems,key=lambda k:hits.get(k,(0,0))[1],reverse=True):
            ref=stems[key]
            if key in hits:
                pos,_,gain=hits[key]
                residual[pos:pos+len(ref)]+=gain*ref
            at,quality=match(residual,ref[:2400],(key[0]-1)*400)
            gain=max(0,np.dot(residual[at:at+len(ref)],ref)/np.dot(ref,ref))
            hits[key]=(at,quality,gain)
            residual[at:at+len(ref)]-=gain*ref
    return hits


def take(path,waves):
    log=path.with_suffix(".log").read_text()
    assert "ERROR:" not in log and "459 frames" in log and probe(path)==459,path
    actor=path.parent.name
    result=re.search(r"TAKE_OK (\w+) counter=(\w+) screen=(\w+) shots=(\d+) release=(\d+) stop=(\d+) block=(\d+) goal=(\d+)",log)
    assert result and result[1]==actor,path
    release,stop,block,goal=map(int,result.groups()[4:])
    two=path.stem.endswith("Zwei")
    three=path.stem.endswith("Drei")
    assert result[2]==str(two or three) and result[3]==str(three)
    assert (stop>0)==two and (block>0)==three
    assert release==(0 if two and actor!="Sera" else goal)
    frames=[]; cues=[]; script=[]
    for line in log.splitlines():
        p=line.split()
        if not p or p[0] not in ("MOMENT","CUE"):continue
        script.append(line)
        if p[0]=="MOMENT":
            assert p[1]==p[2],line
            frames.append((int(p[1]),int(p[3]),int(p[4]),p[5],p[6],p[7],p[8]))
        else:
            assert p[2]=="event="+p[1],line
            cues.append((int(p[1]),p[4],p[5],p[6]))
    hits=[(t,clip) for t,who,_,slot,action,clip,_ in frames
          if who==0 and slot=="Basic" and action in ("Cast","Cut")]
    assert len(hits)==2 and hits[0][0]==58 and hits[1][0]==100 and hits[1][1]=="Reverse/9.00",hits
    assert hits[0][1] == ("Cut/10.00" if actor=="Kael" else "Basic/9.00")
    assert any(t==236 and who==0 and slot=="R" and action=="Windup"
               for t,who,_,slot,action,_,_ in frames)
    if two:
        assert any(t==stop and action=="Break" and target==0 and pose=="Break/0.00"
                   for t,_,target,slot,action,_,pose in frames)
    # Check every normal attack, projectile launch and contact, including
    # damage delivered after its owner has already moved on to the next act.
    for t,who,target,slot,action,clip,pose in frames:
        if action in ("Cast","Cut","Contact") or slot=="R" and action=="Burst" or action=="Break" and t in (stop,block):
            assert any(q[:3]==(t,slot,action) for q in cues),(path,t,slot,action)
    samples=load(path)
    assert len(samples)==459*400 and np.max(np.abs(samples))<32767
    measurements=measure(samples,cues,stop,waves)
    rows=[]
    for (t,name),(sample,quality,gain) in sorted(measurements.items()):
        offset=(sample-(t-1)*400)/400
        events=" + ".join(sorted(set(x[2] for x in cues if x[0]==t and x[3]==name)))
        rows.append((path.stem,t,name,events,sample,round(offset,4),round(quality,4),round(gain,4)))
    return script,rows


def assemble(root,dest,names,slow):
    sources=[]
    cuts=[]
    for i,name in enumerate(names):
        sources.extend(["-threads","3","-i",str(root/name)])
        if slow:
            if i==0:cuts.append((i,37,122))
            end=(390 if i==0 else 346) if root.name=="Sera" else 341 if root.name=="Kael" and i==0 else 323
            cuts.append((i,213,end))
        else:
            cuts.append((i,0,450))
    pace=4 if slow else 1
    graph=[]; concat=[]
    total=0
    for j,(i,start,end) in enumerate(cuts):
        length=pace*(end-start)
        total+=length
        graph.append(f"[{i}:v]trim=start_frame={start}:end_frame={end},tpad=stop_mode=clone:stop=1,"
                     f"setpts={pace}*(PTS-STARTPTS),fps=60,trim=end_frame={length},format=yuv420p[v{j}]")
        graph.append(f"[{i}:a]atrim=start_sample={start*800}:end_sample={end*800},asetpts=PTS-STARTPTS,"
                     f"asetrate={48000//pace},aresample=48000[a{j}]")
        concat.append(f"[v{j}][a{j}]")
    graph.append("".join(concat)+f"concat=n={len(cuts)}:v=1:a=1[v][a]")
    file=dest/("Zeitlupe.mp4" if slow else "Spiel.mp4")
    sp.run(["ffmpeg","-nostdin","-v","error","-y",*sources,"-filter_complex_threads","3",
            "-filter_complex",";".join(graph),"-map","[v]","-map","[a]","-c:v","libx264",
            "-preset","veryfast","-crf","17","-threads","6","-c:a","aac","-b:a","192k",
            "-movflags","+faststart",str(file)],check=True)
    count=probe(file)
    assert count==total,(file,count,total)
    print(f"{file} · {count} Bilder",flush=True)


def process(args,hero):
    root=args.raw/hero
    dest=args.output/hero
    dest.mkdir(parents=True,exist_ok=True)
    variants=["Eins","Zwei"]+(["Drei"] if hero=="Fenna" else [])
    takes=[f"Feld-{x}.avi" for x in variants]
    close=[f"Nah-{x}.avi" for x in variants]
    rows=[]
    for game,detail in zip(takes,close):
        first,values=take(root/game,args.waves)
        second,other=take(root/detail,args.waves)
        assert first==second,hero+" · Abweichung im Nahbild"
        rows+=values+other
        for shot in (game,detail):
            log=(root/shot).with_suffix(".log")
            shutil.copyfile(log,dest/log.name)
    with (dest/"Kontakt.csv").open("w") as out:
        writer=csv.writer(out)
        writer.writerow("Szene Tick Klang Wirkung Sample Abstand_in_Frames Korrelation Pegel".split())
        writer.writerows(rows)
    misses=[r for r in rows if abs(r[5])>1 or r[6]<.26 or r[7]<.012]
    print(f"{hero} · {len(rows)} Tonansätze, {len(misses)} offen",flush=True)
    if misses:
        for r in misses:print("  ",r)
        raise ValueError(f"{hero} · Ton prüfen")
    if not args.check:
        assemble(root,dest,takes,False)
        assemble(root,dest,close,True)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("raw",type=Path)
    cli.add_argument("waves",type=Path)
    cli.add_argument("output",type=Path)
    cli.add_argument("heroes",nargs="+")
    cli.add_argument("--check",action="store_true")
    args=cli.parse_args()
    for hero in args.heroes:process(args,hero)
