"""Offline-Abnahme der acht Signaturen. Benötigt NumPy, FFmpeg und die lokale Godot-Installation."""
import argparse
import csv
from pathlib import Path
import re
import shutil
import subprocess as sp
import tempfile

import takes


ROOT=Path(__file__).resolve().parents[1]
GODOT=ROOT/".tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
SPELLS={"Kael":"Eidbruch","Iven":"Musterbruch","Liora":"Himmelsfeder","Sera":"Glockenchor",
        "Orren":"Fünf Fahnen","Nyra":"Neumond","Fenna":"Zwillingsjagd","Tamo":"Überdruck"}


def report(folder,heroes):
    lines=["# Acht Begegnungen mit einem Nadelpfeil","",
           "Beim ersten Versuch trifft Lioras Pfeil vor dem Zauber. Beim zweiten unterbricht er den Zauber. "
           "Bei Sera beendet er die weiteren Schläge nach der ersten Heilung. Fenna hat einen dritten Versuch. "
           "Der Luchs fängt den Pfeil ab, wenn er auf der Schusslinie bleibt.","",
           "Jeweils zuerst die Spielkamera, in der Zeitlupe die Nähe mit ¼ Tempo und tieferem Ton. "
           "Es sind Schnitte aus denselben Versuchen mit festen Eingaben, offline in 1920 × 1080 bei 60 Bildern je Spielsekunde. "
           "Die Ereignislisten beider Kameras stimmen überein. Alle Zauber beginnen in Schritt 236.","",
           "| Klasse | Zauber | Auslösung | Unterbrechung | Töne | Größter Abstand in Bildern | Kleinste Korrelation | Vergleich |",
           "| --- | --- | ---: | ---: | ---: | ---: | ---: | --- |"]
    total=0
    for hero in heroes:
        root=folder/hero
        def value(take,key):
            result=(root/f"Feld-{take}.log").read_text()
            return int(re.search(r"TAKE_OK.*?"+key+r"=(\d+)",result)[1])
        with (root/"Kontakt.csv").open() as source:
            data=list(csv.DictReader(source))
        late=max(abs(float(d["Abstand_in_Frames"])) for d in data)
        q=min(float(d["Korrelation"]) for d in data)
        assert late<=1 and q>=.26 and min(float(d["Pegel"]) for d in data)>=.012
        total+=len(data)
        assert takes.probe(root/"Spiel.mp4")==450*(3 if hero=="Fenna" else 2)
        assert takes.probe(root/"Zeitlupe.mp4")>1200
        lines.append(f"| {hero} | {SPELLS[hero]} | {value('Eins','release')} | {value('Zwei','stop')} | "
                     f"[{len(data)}]({hero}/Kontakt.csv) | {late:.4f} | {q:.4f} | "
                     f"[Spieltempo]({hero}/Spiel.mp4) · [Zeitlupe]({hero}/Zeitlupe.mp4) |")
    lines+=["",f"{total} unterscheidbare Tonansätze in den ungeschnittenen Rohaufnahmen. Gleiche Klänge "
            "im selben Schritt zählen einmal. Die Zuordnung vergleicht Wellenformen des Spiels mit der "
            "gemischten Spur bei 24 kHz. Die Suche reicht vier Bilder vor und nach dem Ereignis. Nach drei "
            "Durchgängen mit Abzug überlagerter Klänge muss der Abstand innerhalb eines Bildes bleiben, "
            "die Korrelation mindestens 0,26 und der Faktor der Referenzwelle mindestens 0,012 betragen.",
            "","Die Protokolle enthalten Posen und Simulationsschritte bei Beginn, Abbruch, Schuss und Treffer. "
            "Die Messung betrifft die exportierte Spur vor dem MP4-Schnitt. Audiogeräte, Displaylatenz und die "
            "Frage, wie gut man die einzelnen Signale in einer Schlacht hört, brauchen eigene Prüfungen.",
            "","Zum Spielen `./catallaxy zauber Fenna`, zum Wiederholen der Messung "
            "`python3 tests/zauber.py NEUER_ORDNER`. Eine einzelne Klasse kann als weiteres Argument folgen. "
            "Der vollständige Lauf benötigt zeitweise rund 7 GB freien Platz und ein lokales Grafikdisplay.",""]
    (folder/"Bericht.md").write_text("\n".join(lines))
    print("ZAUBER_OK",len(heroes),total)


def render(out,heroes):
    if out.exists() and any(out.iterdir()):
        raise SystemExit("Neuen Ausgabeordner wählen")
    out.mkdir(parents=True,exist_ok=True)
    sp.run([str(ROOT/"catallaxy"),"build"],cwd=ROOT,check=True)
    with tempfile.TemporaryDirectory(prefix="catallaxy-zauber-") as work:
        raw=Path(work)
        waves=raw/"waves"
        game=raw/"game"
        shutil.copytree(ROOT/"game",game)
        # Movie Maker uses the project window size even with --resolution.
        cfg=game/"project.godot"
        cfg.write_text(cfg.read_text().replace("window_width_override=1280","window_width_override=1920")
                       .replace("window_height_override=720","window_height_override=1080"))
        base=[str(GODOT),"--path",str(game)]
        sp.run([*base,"--headless","--","--gallery","--wave-dir",str(waves)],timeout=30,check=True)
        for hero in heroes:
            directory=raw/hero
            directory.mkdir()
            for camera in ("Feld","Nah"):
                variants={"Eins":[],"Zwei":["--counter"]}
                if hero=="Fenna":
                    variants["Drei"]=["--counter","--screen"]
                for take,opts in variants.items():
                    name=directory/f"{camera}-{take}"
                    print(hero,name.name,flush=True)
                    cmd=[*base,"--rendering-method","forward_plus","--rendering-driver","vulkan",
                         "--fixed-fps","60","--disable-vsync","--write-movie",str(name.with_suffix(".avi")),
                         "--","--train","--signature","--hero",hero,"--once","--cues","--reel","--high",*opts]
                    if camera=="Nah":cmd.extend(["--zoom","11"])
                    with name.with_suffix(".log").open("w") as log:
                        run=sp.run(cmd,stdout=log,stderr=sp.STDOUT,timeout=360)
                    content=name.with_suffix(".log").read_text()
                    if run.returncode or "ERROR:" in content or "TAKE_OK" not in content:
                        raise RuntimeError(content[-2200:])
            takes.process(argparse.Namespace(raw=raw,waves=waves,output=out,check=False),hero)
        report(out,heroes)


if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("folder",type=Path)
    cli.add_argument("heroes",nargs="*")
    cli.add_argument("--report",action="store_true")
    args=cli.parse_args()
    if any(h not in SPELLS for h in args.heroes) or len(args.heroes)!=len(set(args.heroes)):
        cli.error("Jeweils einmal wählbar · "+", ".join(SPELLS))
    (report if args.report else render)(args.folder.resolve(),args.heroes or list(SPELLS))
