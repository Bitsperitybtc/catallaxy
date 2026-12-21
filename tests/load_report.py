"""Check World.Step separately from network and the two independent observers."""
import csv
import gzip
import math
import re
import sys
from pathlib import Path
from statistics import mean

root = Path(sys.argv[1])
seconds = int(sys.argv[2])
output, failures = [], []


def emit(line=""):
    output.append(line)


def require(ok, what):
    if not ok:
        failures.append(what)


def number(n, places=2):
    return f"{n:.{places}f}".replace(".", ",")


def p(values, fraction=.95):
    return sorted(values)[math.ceil(len(values) * fraction)-1]


def rows(name):
    with (root / f"{name}.csv").open() as f:
        return [{k: int(v) for k, v in r.items()} for r in csv.DictReader(f)]


def samples(name):
    with gzip.open(root / f"{name}.gz", "rb") as f:
        for line in f:
            stamp, tick, frame = line.rstrip().split(b" ", 2)
            yield int(stamp), int(tick), frame


def stat(name, values, units="ms"):
    emit(f"| {name} | {number(p(values,.5),3)} | {number(p(values),3)} | {number(p(values,.99),3)} | {number(max(values),3)} | {units} |")


server, clients = rows("server"), rows("clients")
summary = (root / "run.log").read_text()
assert "SIEGE_LOAD_OK" in summary and "CATALLAXY_WORLD_CLOSED" in (root / "world.log").read_text()
active = [s for s in server if s["id"] and s["age"] >= 0]
assert active
hz = server[0]["hz"]
assert hz > 0 and clients[0]["hz"] == hz
deadline = 1000 / 60
primary = seconds >= 1800
actors = {r["id"] for r in active}
full = [r for r in active if r["online"] == 32]
pure = [s["world"] * 1000 / hz for s in active]
whole = [s["total"] * 1000 / hz for s in active]
elapsed = (active[-1]["stamp"]-active[0]["stamp"]) / hz
fps = (active[-1]["tick"]-active[0]["tick"]) / elapsed
ratio = 100 * (clients[-1]["lost"] + clients[-1]["retries"]) / clients[-1]["sent"]
rate = (active[-1]["frames"]-active[0]["frames"])/elapsed
emit("# Grauwacht · " + ("Belagerungslast" if primary else "Kurze Netzprobe"))
emit()
emit("Ein eigener Weltprozess mit SQLite und 32 unabhängigen TCP-Verbindungen auf 127.0.0.1. "
     "Alle Plätze senden nummerierte Eingaben mit Bewegung, Techniken und Zielaktionen. "
     "Ein weiterer Prozess bedient diese Clients mit jeweils eigenem Verbindungszustand und eigener Vorhersage. "
     "Die Messung verwendet die gemeinsame monotone Uhr dieses Rechners. Keine Bildraten oder menschlichen Eingaben.")
emit()
emit(f"{len(active)} aktive Weltschritte, davon {len(full)} mit allen Verbindungen. "
     f"Das sind {number(len(full)/3600)} Minuten mit 32 Clients in laufenden Runden. "
     f"Zwischen erstem und letztem Kampfschritt einschließlich der Pause zum Umgruppieren vergingen {number(elapsed)} s. "
     f"Welt {number(fps)} Hz, Versand {number(rate)} Hz. Zahl der Runden {len(actors)}.")
emit()
emit("Bedingungen pro Richtung 50 ± 10 ms auf Anwendungsebene. "
     "Ein Prozent simulierte Ausfälle auf flüchtigen Nachrichten. Aktionen werden bei einem Ausfall um eine Umlaufzeit verzögert. "
     f"Beobachtet {clients[-1]['lost']} verworfene, {clients[-1]['retries']} verspätet gesendete von "
     f"{clients[-1]['sent']} Nachrichten ({number(ratio)} %). "
     "Das bildet keinen Paketverlust unterhalb der TCP-Schicht nach.")
emit()
emit("| Messung | Median | p95 | p99 | Maximum | Einheit |")
emit("| --- | ---: | ---: | ---: | ---: | --- |")
stat("Welt einschließlich Speichern", pure)
stat("Host einschließlich Protokoll und Welt", whole)
stat("Eingang am stärksten belegten Anschluss", [s["input"] for s in active], "Aufträge")
stat("Ausgang am stärksten belegten Anschluss", [s["output"] for s in active], "Pakete")
stat("Summe am Server", [s["depth"] for s in active], "Nachrichten")
stat("Summe der 32 Clients einschließlich Verzögerung", [s["depth"] for s in clients], "Nachrichten")
stat("Größter Abstand zur bestätigten Eingabe", [s["lag"] for s in clients], "Schritte")
require(p(pure) < deadline, "Weltschritt über 16,67 ms")
require(all(r["seats"] == 32 and r["bots"] == 0 for r in active), "Freier Platz oder Ersatzspieler")
require(server[-1]["rejected"] == 0, "Verworfene Verbindung")
require(len(full) >= seconds * 60 - 3, "Zu wenig aktive Zeit")
if primary:
    require(len(actors) >= 2 and len(full) == len(active), "Folgetermin oder Verbindungsdauer")
    require("RESULT n=2" in summary, "Keine zweite abgeschlossene Runde")
    require(.94 < ratio < 1.06, "Abweichende Ausfallrate")

# Match each received state to the exact authority tick. This is measured
# before predicted movement and interpolation modify the presentation.
truth = {tick: (t, line) for t, tick, line in samples("world")}
counts = []
for name in "ab":
    lag, bad, last = [], 0, -1
    for stamp, tick, data in samples(name):
        t, state = truth[tick]
        if state != data or last >= tick:
            bad += 1
        lag.append((stamp-t)*1000/hz)
        last = tick
    counts.append((len(lag), bad))
    require(bad == 0 and len(lag) > seconds * 14, f"Empfang bei {name}")
    require(min(lag) >= 0 and p(lag) < 1000, f"Verzögerung bei {name}")
    stat(f"Eintreffen bei {name.upper()}", lag)
emit()
emit(f"Am Server {sum(x>=deadline for x in pure)} reine und {sum(x>=deadline for x in whole)} gesamte Schritte "
     f"über {number(deadline)} ms. Von der Weltberechnung getrennt sind das Lesen, Dekodieren und Einreihen der Pakete. "
     "Der Messprotokollschreiber liegt außerhalb beider Zeitfenster.")
emit()
emit(f"A und B erhielten {counts[0][0]} und {counts[1][0]} ausgewertete Zustände mit "
     f"{counts[0][1]} und {counts[1][1]} Abweichungen. Vergleich pro Tick vor der Darstellung mit exakten "
     "Koordinaten, HP, Figurenziel, Aktionsziel, Türen, Rammbock, Winden, beiden Türmen und Glocke.")
emit()

# Test the frames actually passed through Playback.Step as well. Choose
# quiescent points from server events only, before reading either observer.
windows = []
for battle in sorted(actors):
    playing = [r for r in server if r["id"] == battle]
    joined = next(r["tick"] for r in playing if r["seats"] == 32)
    windows.append((battle, "Aufstellung", joined))
    if any(r["id"] == 0 and r["online"] == 32 and r["tick"] == playing[-1]["tick"]+1 for r in server):
        windows.append((battle, "Heimkehr", playing[-1]["tick"]+1))
emit("## Vorhersage und Korrektur")
emit()
emit("Für die Stabilisierung zählt der erste vollständige Serverstand nach Belegung des letzten Platzes oder nach Rückkehr. "
     "Beide Clients müssen nach lokaler Bewegungsvorhersage und Interpolation wieder damit übereinstimmen.")
emit()
emit("| Runde | Zeitpunkt | Tick | Client A | Client B |")
emit("| ---: | --- | ---: | ---: | ---: |")
delays = [[] for _ in windows]
for name in "ab":
    waiting = list(enumerate(windows))
    for stamp, tick, data in samples(name+"-play"):
        if not waiting:
            break
        idx, (_, _, goal) = waiting[0]
        goal += (-goal) % 3
        t, state = truth[goal]
        if stamp < t or tick < goal-2:
            continue
        dt = (stamp-t)*1000/hz
        if data == state or dt > 1000:
            delays[idx].append(dt if data == state else math.inf)
            waiting.pop(0)
for i, (battle, moment, start) in enumerate(windows):
    a, b = (delays[i] + [math.inf, math.inf])[:2]
    emit(f"| {battle} | {moment} | {start+(-start)%3} | {number(a)} ms | {number(b)} ms |")
    require(max(a,b) <= 1000, f"Stabilisierung {battle} {moment}")
emit()
emit("## Verlauf und Warteschlangen")
emit()
emit("| Aktive Minute | p95 Welt in ms | p95 Tiefe Server | p95 Tiefe Clients |")
emit("| ---: | ---: | ---: | ---: |")
srv, peers = [], []
for i in range(0, len(active), 3600):
    block = active[i:i+3600]
    anchors = [r for r in clients if block[0]["stamp"] <= r["stamp"] <= block[-1]["stamp"]]
    if not anchors:
        continue
    world = p([r["world"] for r in block])*1000/hz
    qs, qc = p([r["depth"] for r in block]), p([r["depth"] for r in anchors])
    srv.append(qs)
    peers.append(qc)
    emit(f"| {1+i//3600} | {number(world,3)} | {qs} | {qc} |")
if len(srv) >= 6:
    require(mean(srv[-3:]) < mean(srv[:3])+32, "Serverstau")
    require(mean(peers[-3:]) < mean(peers[:3])+32, "Clientstau")
emit()
emit("Vergleich der ersten und letzten drei aktiven Minuten ab sechs Minuten Laufzeit. "
     "Warnschwelle für jede Seite ist ein zusätzlich wartender Eintrag pro Verbindung im mittleren Minuten-p95. "
     "Die Ausgangsdaten stehen in server.csv und clients.csv. Die komprimierten Zustände enthalten keine Anmeldedaten.")
emit()
emit("## Runden")
emit()
for line in summary.splitlines():
    if re.match(r"^(ROUND|RESULT|REJOIN_OK|DETACH) ", line):
        emit("- `" + line + "`")
emit()
if failures:
    emit("Offen sind " + ", ".join(failures) + ".")
else:
    emit("Alle Messprüfungen dieses Laufs erfüllt." if primary else "Kurze Gegenprobe erfüllt. Kein Langzeitnachweis.")
(root / "Bericht.md").write_text("\n".join(output)+"\n")
print(f"active={len(active)} full={len(full)} world95={p(pure):.3f}ms host95={p(whole):.3f}ms snapshots={counts}")
if failures:
    sys.exit(", ".join(failures))
print("SIEGE_METER_OK")
