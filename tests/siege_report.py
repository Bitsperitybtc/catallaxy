"""Analyse coupled pairs of siege runs. No client or rendering data enters here."""
import csv
import random
import sys
from pathlib import Path
from statistics import mean, median
from collections import defaultdict

tactics = {"Split": "Geteilt", "Bridge": "Brücke", "Wheels": "Winden"}
root = Path(sys.argv[1])
lines = []


def emit(line=""):
    lines.append(line)


def number(n):
    return f"{n:.1f}".replace(".", ",")


def clock(t):
    m, s = divmod(round(t / 60), 60)
    return f"{m} min {s:02d} s"


def access(row):
    a, b = [row[q] for q in ["gate", "locks"]]
    if min(a, b) < 0:
        return "Keiner" if max(a, b) < 0 else "Brücke" if a >= 0 else "Winden"
    return "Beide" if a == b else "Brücke" if a < b else "Winden"


def red(r):
    return int(r["winner"] == 11)


def load(filename):
    with (root / f"{filename}.csv").open() as f:
        return [{k: int(v) if k not in ("attack", "defense", "red", "blue") else v
                 for k, v in r.items()} for r in csv.DictReader(f)]


def interval(rows):
    # Both starts, all tactics and each pair per seed travel together.
    grouped = defaultdict(list)
    for r in rows:
        grouped[r["seed"]].append(red(r))
    scores = [mean(q) for q in grouped.values()]
    if len(scores) < 8:
        return "zu wenige verschiedene Startwerte für ein belastbares Intervall"
    rand = random.Random(117)
    series = sorted(sum(rand.choices(scores, k=len(scores))) / len(scores) for _ in range(10000))
    return f"95-%-Intervall {number(series[249]*100)} bis {number(series[9749]*100)} %"


def group(rows, n):
    selected = [r for r in rows if r["players"] == n]
    seeds = sorted({r["seed"] for r in selected})
    defenders = sorted({r["defense"] for r in selected})
    pairs = defaultdict(list)
    for r in selected:
        limit = (8 if n == 4 else 20) * 3600
        assert r["winner"] in (11, 12) and r["ticks"] <= limit
        assert (r["bell"] == 480) == bool(red(r)) and (red(r) or r["ticks"] == limit)
        assert not red(r) or (r["tower"] > 0 and access(r) != "Keiner")
        pairs[r["seed"], r["attack"], r["defense"]].append(r)
    assert len(pairs) == len(seeds) * len(defenders) * 3
    for a, b in pairs.values():
        assert a["swapped"] == 0 and b["swapped"] == 1
        assert a["red"] == b["blue"] and b["red"] == a["blue"]
    w = sum(map(red, selected))
    count = len(selected)
    times = [r["ticks"] for r in selected]
    aggregate = lambda col: sum(r[col] for r in selected)
    emit(f"### {n} gegen {n} · Startwerte {seeds[0]} bis {seeds[-1]}")
    emit()
    emit(f"Angriff {w}/{count} ({number(100*w/count)} %, {interval(selected)}). "
         f"Verteidigung {count-w}/{count} durch Zeitablauf. Dauer im Mittel {clock(mean(times))}, "
         f"Median {clock(median(times))}.")
    emit()
    emit("| Erste Öffnung | Runden | Glocke | Zeitablauf |")
    emit("| --- | ---: | ---: | ---: |")
    for route in ["Brücke", "Winden", "Beide", "Keiner"]:
        part = [r for r in selected if access(r) == route]
        if part:
            score = sum(map(red, part))
            emit(f"| {route} | {len(part)} | {score} | {len(part)-score} |")
    emit()
    emit("| Angriff ↓ / Abwehr → | " + " | ".join(tactics[d] for d in defenders) + " |")
    emit("| --- |" + " ---: |" * len(defenders))
    for k in tactics:
        cells = []
        for d in defenders:
            sub = [r for r in selected if r["attack"] == k and r["defense"] == d]
            cells.append(f"{sum(map(red,sub))}/{len(sub)}")
        emit(f"| {tactics[k]} | " + " | ".join(cells) + " |")
    emit()
    both = sum(red(a) and red(b) for a, b in pairs.values())
    neither = sum(not red(a) and not red(b) for a, b in pairs.values())
    usual = sum(red(a) for a, b in pairs.values())
    flipped = sum(red(b) for a, b in pairs.values())
    emit(f"Siege im Angriff vor dem Tausch {usual}/{len(pairs)}, danach {flipped}/{len(pairs)}. "
         f"In {both} Paaren gewinnt jeweils der Angriff, in {neither} jeweils die Verteidigung, "
         f"in {len(pairs)-both-neither} gewinnt dieselbe Aufstellung auf beiden Seiten.")
    emit()
    deaths = aggregate("redDeaths") + aggregate("blueDeaths")
    total = sum(times) * n
    emit(f"Zielzeit pro Platz und Runde im Mittel {clock(aggregate('redGoal')/count/n)} im Angriff "
         f"({number(100*aggregate('redGoal')/total)} %), {clock(aggregate('blueGoal')/count/n)} in der Abwehr "
         f"({number(100*aggregate('blueGoal')/total)} %). {aggregate('spawn')} von {deaths} Niederlagen einer Figur "
         f"({number(100*aggregate('spawn')/deaths)} %) innerhalb der ersten sechs Sekunden ab der Welle.")
    emit()
    emit(f"{aggregate('captures')} Turmwechsel, davon {aggregate('retakes')} Rückeroberungen. "
         f"{aggregate('attempts')} Griffe zum Seil, {aggregate('breaks')} Unterbrechungen, "
         f"{aggregate('attempts')-aggregate('breaks')-w} laufende Versuche bei Zeitablauf. "
         f"{aggregate('stuck')} auffällige Wegproben.")
    emit()


emit("# Grauwacht · Seiten, Wege und Ziele")
emit()
emit("Freie Botrunden direkt in der Simulation. Zwei Plätze senden reguläre Befehle von außen, "
     "alle übrigen spielen als Ersatz. Die taktischen Vorgaben betreffen die Eröffnung. "
     "Die Tabellen nach Vorgabe geben jeweils Glockensiege pro Runde an. Der tatsächlich "
     "erste geöffnete Zugang kann davon abweichen. Die Route ist kein isolierter Ursache-Wirkungs-Test.")
emit()
emit("Beim Seitentausch wechseln die Klassenlisten einschließlich der Reihenfolge. "
     "Der Auftrag der Plätze und die Karte bleiben gleich. Ein Block umfasst alle Runden "
     "mit demselben Startwert. Die Intervalle stammen aus 10.000 Wiederholungen mit Zurücklegen "
     "ganzer Blöcke. Drei Startwerte dienen nur als zusätzliche Gegenprobe.")
emit()
emit("Zielzeit zählt aktive Schritte in Reichweite eines noch umkämpfbaren Ziels. "
     "Dazu gehören Rammbock, nutzbare Winden, Türme nach Durchbruch und Glocke bei gehaltenem Turm. "
     "Schutz, Tod und Anreise bleiben im Nenner. Eine Wegprobe schlägt alle zwei Sekunden "
     "an, wenn eine Figur nach mindestens 20 Sekunden ohne Kontakt kaum vom Fleck kommt "
     "und noch vor dem offenen Tor oder im westlichen Startgebiet steht.")
emit()
for name, title in [("aufstellung", "Aufstellungen gegen geteilte Verteidigung"), ("taktik", "Alle Eröffnungen gegeneinander")]:
    emit("## " + title)
    emit()
    data = load(name)
    for size in (16, 4):
        group(data, size)
emit("Die Daten treffen keine Aussage über menschliche Spielstärke, Netzlaufzeit oder Bildrate.")
(root / "Bericht.md").write_text("\n".join(lines)+"\n")
