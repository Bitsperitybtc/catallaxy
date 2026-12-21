"""Lokale Dreierreihen aus dem Übungshof prüfen. Es werden nur die Nummern der Sitze ausgegeben."""
from __future__ import annotations

import argparse
import collections
import json
import math
import os
from pathlib import Path
import statistics

VARIANTS=("Reference","Direct","Shift")
TITLES={"Reference":"Ref","Direct":"A","Shift":"B"}


def default_dir():
    data=Path(os.environ.get("XDG_DATA_HOME",Path.home()/".local/share"))
    return data/"godot"/"app_userdata"/"Catallaxy"/"practice"


def check(run,automatic):
    if run.get("Format")!=2 or run.get("Source")!=("automatic" if automatic else "interactive"):
        return "andere Quelle"
    if (run.get("Hertz"),run.get("Seed"),run.get("Kind"),run.get("Mode"))!=(60,83,0,1):
        return "anderer Aufbau"
    seat=run.get("Series")
    if type(seat)!=int or not 1<=seat<=8:return "keine Reihe"
    if not isinstance(run.get("Group"),str) or len(run["Group"])!=32:return "Kennung fehlt"
    if not run.get("Complete") or (not automatic and not run.get("Qualified")):return "unvollständig"
    if run.get("Changed") or run.get("FocusLost"):return "unterbrochen"
    order=VARIANTS if seat%2 else ("Reference","Shift","Direct")
    n=run.get("SeriesPosition")
    if type(n)!=int or n not in (0,1,2) or run.get("VariantName")!=order[n]:return "Reihenfolge"
    if run.get("ProfileName")!=("Mouse" if (seat-1)%4<2 else "Wasd"):return "Profil"
    if type(run.get("FrameRate")) not in (int,float) or not 0<run["FrameRate"]<100000:return "Bildrate fehlt"
    if run["Build"]!={"A":4,"B":2,"C":1,"First":0,"Second":1,"Points":7}:return "andere Talente"
    if not isinstance(run["Bindings"],dict) or not run["Bindings"]["W"] or not run["Bindings"]["Travel"]:return "Belegung fehlt"
    if not all(type(run[k])==bool for k in ("Preview","Reduced","NoShake","Quiet")) or run["Quality"] not in (0,1,2):
        return "Anzeige fehlt"
    if not isinstance(run["Drawn"],dict):return "Signal fehlt"
    strokes=run.get("Timing",[])
    if len(strokes)!=10 or len(run["Drawn"])!=10:return "zu wenige Signale"
    if sum(s["Success"] for s in strokes)!=run["Successes"]:return "Anzahl abweichend"
    if len(run["SelectionTicks"])!=4:return "andere Zahl an Ablenkungen"
    for i,stroke in enumerate(strokes,1):
        if stroke["Index"]!=i or not stroke["Signal"]<=stroke["Earliest"]<=stroke["Impact"]:return "unplausibles Fenster"
        for key in ("Signal","Earliest","Impact","Drawn"):
            if type(stroke[key])!=int:return "ungültige Messung"
        for key in ("KeyFrame","Arrived","Allowed","Started"):
            if stroke[key] is not None and type(stroke[key])!=int:return "fehlende Messung"
        if stroke["Arrived"] is not None and stroke["KeyFrame"] is None:return "fehlender Tastenbezug"
        if stroke["Selection"]!=(i in (2,4,7,9)):return "Feldschliff außerhalb des Versuchs"
        if not stroke["Signal"]<=stroke["Drawn"]<stroke["Impact"]:return "Signal fehlt"
        if run["Drawn"][str(stroke["Signal"])]["Frame"]!=stroke["Drawn"]:return "Signal abweichend"
        if type(stroke["Success"])!=bool:return "ungültiges Urteil"
        if stroke["Success"]:
            if stroke["Started"] is None or stroke["KeyFrame"] is None:return "kein Beginn"
            ms=stroke["RenderToKeyMs"]
            if not stroke["Earliest"]<=stroke["Started"]<=stroke["Impact"]:return "außerhalb des Fensters"
            if type(ms) not in (float,int) or not math.isfinite(ms) or ms<0:return "kein messbarer Druck"
    return None


def same_test(first,second):
    keys=("ProfileName","Preview","Quality","Reduced","NoShake","Quiet","Build")
    if any(first[k]!=second[k] for k in keys):return False
    if any(first["Bindings"][k]!=second["Bindings"][k] for k in ("W","Travel")):return False
    return all((a["Signal"],a["Impact"],a["Earliest"])==(b["Signal"],b["Impact"],b["Earliest"])
               for a,b in zip(first["Timing"],second["Timing"]))


def median(run):
    times=[s["RenderToKeyMs"] for s in run["Timing"] if s["Success"]]
    return statistics.median(times) if times else None


def identify(folder,automatic):
    groups=collections.defaultdict(dict)
    rejected=collections.Counter()
    if not folder.is_dir():return [],rejected
    if folder==Path("/") or folder==Path.home():raise ValueError("Bitte den Ordner der Übung angeben")
    files=folder.rglob("*-guard-*.json") if automatic else folder.glob("*-guard-*.json")
    for path in sorted(files):
        if not path.is_file() or path.is_symlink():continue
        try:
            if path.stat().st_size>8*1024*1024:raise ValueError()
            d=json.loads(path.read_text(encoding="utf-8"))
            if not isinstance(d,dict):raise ValueError()
            why=check(d,automatic)
            if why:
                rejected[why]+=1
                continue
            group=groups[(d["Series"],d["Group"])]
            # Keep the first completed trial. F6 and repeats may create a
            # second copy, but are never a second participant or a best-of.
            if d["VariantName"] in group:rejected["Wiederholung"]+=1
            else:group[d["VariantName"]]=d
        except (OSError,ValueError,TypeError,KeyError,AttributeError,OverflowError,RecursionError):
            rejected["unlesbar"]+=1
    selected=[]
    for (seat,_),runs in sorted(groups.items(),key=lambda item:item[0][0]):
        if len(runs)!=3:
            rejected["Reihe abgebrochen"]+=1
        elif not all(same_test(runs["Reference"],v) for v in runs.values()):
            rejected["unterschiedliche Bedingungen"]+=1
        elif any(a==seat for a,b in selected):
            rejected["Sitz bereits gezählt"]+=1
        else:selected.append((seat,runs))
    return selected,rejected


def reading(folder,automatic):
    if not folder.is_dir():return []
    if folder==Path("/") or folder==Path.home():raise ValueError("Bitte den Ordner der Übung angeben")
    files=folder.rglob("*-passage-*.json") if automatic else folder.glob("*-passage-*.json")
    answers={}
    missed=0
    playback=None
    for path in sorted(files):
        if not path.is_file() or path.is_symlink():continue
        try:
            if path.stat().st_size>131072:raise ValueError()
            d=json.loads(path.read_text(encoding="utf-8"))
            if d.get("Source")!=("automatic" if automatic else "interactive"):continue
            seat=d["Seat"]
            choices=d["Choices"]
            expected={(False,False),(True,False),(False,True)}
            if (not d.get("Comparable") or d["Format"]!=1 or type(seat)!=int or not 1<=seat<=8 or
                len(choices)!=6 or seat in answers or not isinstance(d["Playback"],str) or len(d["Playback"])!=64 or
                any(q not in "0123456789ABCDEF" for q in d["Playback"]) or
                playback is not None and playback!=d["Playback"] or
                expected!={(q["Reduced"],q["Muted"]) for q in choices}):raise ValueError()
            for i,c in enumerate(choices):
                if (c["Round"]!=1+i//2 or c["Task"]!=("Einschlag" if i%2==0 else "Durchgang") or
                    type(c["Ms"])!=int or c["Ms"]<0 or type(c["Correct"])!=bool or
                    not math.isfinite(c["Clearance"]) or
                    c["Correct"]!=(c["OnBridge"] and ((c["Clearance"]<=0)==(i%2==0)))):raise ValueError()
                if i%2 and (c["Reduced"],c["Muted"])!=(choices[i-1]["Reduced"],choices[i-1]["Muted"]):raise ValueError()
            answers[seat]=choices
            playback=d["Playback"]
        except (OSError,ValueError,TypeError,KeyError,AttributeError,OverflowError,RecursionError):missed+=1
    out=["","## Zwischen den Runen","",f"Vergleichbare Lesetests liegen für {len(answers)} von 8 Sitzen vor."]
    if missed:out.append(f"{missed} unvollständige oder wiederholte Einträge ausgelassen.")
    if answers:
        out+=["","Der Abstand misst die kürzeste Strecke zur nächsten Wirkungsgrenze. Negative Werte liegen im Zauber. Als sicher zählt nur eine Wahl zwischen den beiden Runenlinien auf der Brücke.","",
              "| Sitz | Runde | Darstellung | Einschlag | Zeit | Weg | Zeit | Abstand |",
              "| --- | --- | --- | --- | --- | --- | --- | --- |"]
        def mark(x):return "außerhalb" if not x["OnBridge"] else "richtig" if x["Correct"] else "falsch"
        for seat,choices in sorted(answers.items()):
            for p,q in zip(choices[::2],choices[1::2]):
                mode="stumm" if p["Muted"] else "reduziert" if p["Reduced"] else "voll"
                out.append(f"| {seat} | {p['Round']} | {mode} | {mark(p)} | {p['Ms']} ms | {mark(q)} | {q['Ms']} ms | {q['Clearance']:+.2f} m |")
    return out


def render(folder,automatic):
    selected,rejected=identify(folder,automatic)
    output=[]
    add=output.append
    add("# Geskriptete Eingabeversuche" if automatic else "# Freiwilliger Bedienversuch")
    add("")
    if automatic:add("Godot hat die Ereignisse aus einem festen Skript erhalten. Die Zeiten belegen die Messung. Sie sagen nichts über menschliche Reaktionsgeschwindigkeit oder Präferenzen aus.")
    else:add("Die Sitzzuordnung kommt aus dem Testplan. Vorerfahrung, Einverständnis, Selbstständigkeit und Bedienkomfort im Beobachtungsbogen prüfen.")
    add("")
    count=len(selected)
    add(f"Vollständige Reihen mit gleicher Belegung der Abwehr und gleicher Folge aller zehn Warnungen liegen für {count} von 8 Sitzen vor.")
    if not selected:add("Die Bedienakzeptanz ist offen.")
    if rejected:add("Ausgelassen wurden "+", ".join(f"{n} × {reason}" for reason,n in sorted(rejected.items()))+".")
    if selected:
        add("")
        add("Reaktion ab dem ersten gezeichneten Signal bis zur Eingabe, Median der erfolgreichen Versuche. Die zwei rechten Spalten messen Schritte bei 60 Hz. Die erste Zahl ist der größte Abstand vom Tastendruck bis zum lokalen Eingang. Die zweite zählt den größten zusätzlichen Abstand vom erlaubten Beginn zum tatsächlichen Start.")
        add("")
        add("| Sitz | Profil | Folge | Variante | Pariert | Median | Δ Ref | FPS | Eingang | Zusatz |")
        add("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |")
        totals=collections.Counter()
        for seat,runs in selected:
            base=median(runs["Reference"])
            for index in sorted(runs,key=lambda v:runs[v]["SeriesPosition"]):
                trial=runs[index]
                ms=median(trial)
                delta=ms-base if ms is not None and base is not None else None
                hits=trial["Successes"]
                good=delta is not None and delta<=50 and hits>=runs["Reference"]["Successes"]-1
                if good:totals[index]+=1
                strokes=trial["Timing"]
                stamps=[s["Arrived"]-s["KeyFrame"] for s in strokes if s["Arrived"] is not None]
                delays=[s["Started"]-s["Allowed"] for s in strokes if s["Started"] is not None and s["Allowed"] is not None]
                elapsed="–" if ms is None else f"{ms:.1f} ms"
                difference="–" if delta is None or index=="Reference" else f"{delta:+.1f} ms"
                profile="Maus" if trial["ProfileName"]=="Mouse" else "WASD"
                order="AB" if seat%2 else "BA"
                add(f"| {seat} | {profile} | {order} | {TITLES[index]} | {hits}/10 | {elapsed} | {difference} | {trial['FrameRate']:.1f} | {max(stamps,default='–')} | {max(delays,default='–')} |")
        if not automatic:
            add("")
            add(f"Die beiden Ziele zur Parade erreichten bei A {totals['Direct']} von {count}, bei B {totals['Shift']} von {count} Personen. Ein Lauf ohne messbare Referenz liefert keinen Vergleich. Der Grenzwert liegt bei 50 ms und höchstens einem zusätzlichen Fehlschlag.")
            add("")
            add("Buildwahl, Portalreise, unbeabsichtigte Aktionen, Handkomfort und Folgetag sind getrennt zu beurteilen. Daraus ergibt sich hier keine automatische Freigabe.")
    output.extend(reading(folder,automatic))
    return "\n".join(output)+"\n"


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("folder",nargs="?",type=Path,default=default_dir())
    cli.add_argument("--automatic",action="store_true",help="Geskriptete Proben separat prüfen")
    args=cli.parse_args()
    print(render(args.folder,args.automatic),end="")
