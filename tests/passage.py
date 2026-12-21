"""Check the combat replay, render logs and the audio streams side by side."""
import array
import json
import math
import re
import subprocess
import sys
from pathlib import Path

root = Path(sys.argv[1])
clock = re.search(r"BREACH_OK .*ticks=480 overlap=8 state=(\w+)", (root / "probe.log").read_text())
if not clock:
    raise SystemExit("Simulation fehlt oder verlief anders.")
fingerprint = clock[1]
summary = [
    "# Zwischen den Runen",
    "",
    "Drei Offline-Aufnahmen desselben Acht-Sekunden-Kampfes in der normalen Kamera. "
    "Ausgangslage am verschlossenen Westtor mit 32 Figuren, Teilverletzung und Momentum vorgegeben. "
    "Die Eingaben ab dem ersten Schritt kommen aus der Übung in `sim/Play/Breach.cs`. "
    "Zwei Runenweber wirken gleichzeitig, neun große Zauber aus acht verschiedenen Klassen.",
    "",
    f"Die Simulationsprobe und alle drei Aufnahmen bilden über die 480 öffentlichen Zustände einschließlich der Ereignisse dieselbe SHA-256-Prüfsumme `{fingerprint}`.",
    "",
    "Die acht Figuren sind in allen drei Durchgängen während der acht Schritte 224 bis 231 gleichzeitig in der Ausholphase, aus Sicht der Schützin in der Kamera und sichtbar geschaltet. Die Gefahrenlinie bleibt von Schritt 204 bis unmittelbar vor Schritt 252 bestehen. Ob Menschen die Symbole rechtzeitig lesen, bleibt separat zu prüfen.",
    "",
    "| Film | Bildgröße | Bilder | CPU Rendering | GPU Rendering | Ton RMS | Spitze |",
    "| --- | --- | ---: | ---: | ---: | ---: | ---: |",
]
timings = {}
for name, reduced, muted in (("Voll", False, False), ("Klein", True, False), ("Stumm", False, True)):
    data = (root / name / "test.log").read_text()
    if "ERROR:" in data or "GASSE_CASTING visible=8" not in data or (
        f"BREACH_OK ticks=480 overlap=8 reduced={reduced} muted={muted} state={fingerprint}" not in data
    ):
        raise SystemExit(f"Zustandsabweichung bei {name}")
    events = re.findall(r"^CUE (\d+) event=(\d+) (\w+) (\w+) (\w+) (\w+) focus=", data, re.M)
    if muted:
        if events:
            raise SystemExit("Ton trotz Stummschaltung")
    else:
        if any(a != b for a,b,*_ in events):
            raise SystemExit("Aufruf in anderem Simulationsschritt")
        cues = {(hero, sound) for a,b,hero,slot,event,sound in events if slot=="R" and event=="Windup"}
        if len(cues)!=8 or len({c[1] for c in cues})!=8:
            raise SystemExit("Acht verschiedene Ansagen erwartet")
        if timings and timings!=events:
            raise SystemExit("Ereignisabfolge der beiden Tonfassungen weicht ab")
        timings=events
    movie = str(root / (name+".mp4"))
    info = json.loads(subprocess.check_output(["ffprobe", "-v", "error", "-select_streams", "v",
        "-show_entries", "stream=width,height,nb_frames,r_frame_rate", "-of", "json", movie]))["streams"][0]
    if int(info["nb_frames"])<480 or info["r_frame_rate"]!="60/1":
        raise SystemExit("Bildrate oder Bildzahl")
    pcm = array.array("h")
    pcm.frombytes(subprocess.check_output(["ffmpeg","-v","error","-i",movie,"-map","0:a:0","-f","s16le","-"]))
    peak = max(map(abs, pcm))
    rms = math.sqrt(sum(x*x for x in pcm)/len(pcm))
    if (muted and peak) or (not muted and rms<65):
        raise SystemExit(f"Tonpegel bei {name} kontrollieren")
    def db(value):
        return f"{20*math.log10(value/32768):.1f} dBFS" if value else "stumm"
    def render(device):
        return re.search(device + r" render time: .*?average: ([\d.]+) ms/frame", data)[1]
    summary.append(f"| [{name}]({name}.mp4) | {info['width']} × {info['height']} | {info['nb_frames']} | "
        f"{render('CPU')} ms | {render('GPU')} ms | {db(rms)} | {db(peak)} |")
summary += [
    "",
    "Die Renderwerte sind Mittelwerte aus Godots Filmaufnahme auf der RTX 4070 Laptop. "
    "Die Aufnahme läuft offline mit festem Zeitschritt, einschließlich zehn Schlussbildern. "
    "Die Messung der tatsächlichen Bildfrequenz erfolgt gesondert.",
    "",
    "## Klang und Wirkung",
    "",
    "Der Tonaufruf fällt in den Simulationsschritt des Ereignisses. Die Tabelle verwendet die Zeit relativ zum Beginn der Übung. Die reale Verzögerung von Treiber und Lautsprecher ist darin nicht enthalten.",
    "",
    "| Schritt | Figur | Ereignis | Klang |",
    "| ---: | --- | --- | --- |",
]
for tick,_,hero,slot,event,voice in timings:
    if slot!="R" or event not in {"Windup","Burst","Guard","Contact"}:
        continue
    summary.append(f"| {int(tick)-5} | {hero} | {event} | {voice} |")
summary += [
    "",
    "## Gegenprobe am Bildschirm",
    "",
    "Im Projektordner `./catallaxy gasse`, `./catallaxy gasse --low` oder `./catallaxy gasse --quiet` starten. "
    "Bei angehaltenem Bild einen Platz zwischen den Runenpaaren auswählen, der vor dem Musterbruch schützt. "
    "Die Auswahl wird über die Rückprojektion des Bodens und beide tatsächlichen Trefferlinien bewertet. "
    "Der Ort kann weiterhin durch andere Fähigkeiten bedroht sein. "
    "Die ersten Eindrücke für jede Person getrennt erfassen, die Reihenfolge der Varianten wechseln. "
    "Wiederholungen sind Lernversuche. Die beiden automatischen Klicks in `maus` dienen nur der Funktionsprüfung."
]
(root/"Bericht.md").write_text("\n".join(summary)+"\n")
print("\n".join(summary[8:13]))
