#!/usr/bin/env python3
"""Independent bridge run for the leading pairs of 17-auswahl."""
from pathlib import Path
from itertools import groupby
from statistics import mean
import sys
from balance_report import HEROES, Bins, records, require, row, table, rates, summary

folder=Path(sys.argv[1])
picks={h:sorted((-int(r['wins']),r['path_pair']) for r in records(folder.parent/'17-auswahl','optionen') if r['hero']==h)[:2] for h in HEROES}
fights=Bins()
counters=Bins()
teams=Bins()
sides=Bins()
styles=Bins()
starts={}
sizes={'aces':1680,'rematch':8960,'pursuit':8960,'squad':3360}
for mode,count in sizes.items():
    matches=set()
    for (n,flip),members in groupby(records(folder,mode+'-class'),key=lambda p:(int(p['sample']),int(p['flip']))):
        line=list(members)
        require(len(line)==8 and sum(int(p['won']) for p in line)==4 and (n,flip) not in matches,'Verlorene Aufstellung')
        matches.add((n,flip))
        assigned=HEROES[(n//70)%8]
        if mode=='squad':
            require(len(set(p['hero'] for p in line[:4]))==1 and len(set(p['hero'] for p in line))==5,'Stapel')
        else:
            require(set(p['hero'] for p in line)==set(HEROES),'Klassen')
        for p in line:
            h=p['hero']
            code=p['path']+p['pair']
            if mode!='pursuit':
                require(code in dict((b,a) for a,b in picks[h]), 'Unbekannte Wahl')
            if mode in ('pursuit','rematch'):
                if h!=assigned:
                    key=mode,n//2,flip,p['seat']
                    opts=(h,code,p['seed'],p['style'],p['side'])
                    require(opts==starts.setdefault(key,opts),'Wechsel der übrigen Gruppe')
                    continue
                require(code==picks[h][n%2][1],'Wahl')
            elif mode=='squad':
                if p['seat']!='0':
                    continue
                code='x4'
            else:
                require(code==picks[h][0][1],'Erste Wahl')
            opponents=[q['hero'] for q in line if q['side']!=p['side']]
            group=mode,h,code
            point=n,int(p['won'])
            fights[group].append(point)
            sides[group,p['side']].append(point)
            styles[group,p['style']].append(point)
            for other in opponents:
                counters[group,other].append(point)
            teams[group,tuple(sorted(opponents))].append(point)
    require(len(matches)==count,'Anzahl')
out=['# Brücke mit freier Wahl','',
     'Neue Startwerte der Serie 31. Für jede Klasse die zwei häufigsten Sieger aus dem vollständigen Vergleich, bei Gleichstand der kleinere Code. '
     'Jede Begegnung wird auf beiden Seiten gespielt. Die Klammern beschreiben die Streuung nach Startwerten. '
     'Alle Prozentzahlen geben Siege des Teams der geprüften Klasse an. Die Gegner sind in jeder Aufstellung eine andere Auswahl aus den übrigen sieben Klassen.']
for mode,title,help_text in [
    ('aces','Alle mit ihrer ersten Wahl','1.680 Spiele. Alle wählen die jeweils bestplatzierte Kombination.'),
    ('rematch','Gegner mit starker Auswahl','8.960 Spiele. Sieben Mitspieler und Gegner wählen unabhängig aus ihren beiden besten Kombinationen. Die achte Person probiert gegen diese Aufstellung beide Kombinationen aus.'),
    ('pursuit','Gegner mit beliebiger Auswahl','8.960 Spiele nach demselben Verfahren, diesmal mit freier Zufallsauswahl aus allen 45 Kombinationen für die sieben übrigen Spieler.'),
    ('squad','Vier gleiche Klassen','3.360 Spiele. Alle acht wählen aus ihren beiden besten Kombinationen. Vier gleiche Klassen spielen gegen vier verschiedene, alle 35 Aufstellungen.')]:
    out.extend(['','## '+title,'',help_text+' Die letzte Spalte zählt die gegnerischen Aufstellungen mit mehr Niederlagen als Siegen für die geprüfte Klasse.'])
    table(out,'Klasse','Wahl','Anzahl','Siege in %','West / Ost','Druck / Abwarten','Gegenwind')
    for h in HEROES:
        codes=['x4'] if mode=='squad' else [u for _,u in picks[h]][:1 if mode=='aces' else 2]
        for code in codes:
            g=mode,h,code
            v=fights[g]
            require(len(v)=={'aces':1680,'squad':420}.get(mode,560),'Stichprobe')
            comps=sorted((mean(x for _,x in vec),tup) for (a,tup),vec in teams.items() if a==g)
            require(len(comps)==35,'Aufteilungen')
            out.append(row(h,code,len(v),rates(v),' / '.join(summary(sides[g,x]) for x in ('11','12')),
                      ' / '.join(summary(styles[g,x]) for x in ('Press','Read')) if mode!='squad' else '–',sum(s<.5 for s,_ in comps)))
    out.extend(['','### Wenn diese Klasse im Gegnerteam steht','',
               'Ein Anteil pro Kombination und möglicher Gegenklasse. Ein Zusammenhang kann auch an der übrigen Aufstellung liegen.'])
    table(out,'Klasse','Wahl',*HEROES)
    for h in HEROES:
        for g in sorted(k for k in fights if k[:2]==(mode,h)):
            out.append(row(h,g[2],*(summary(counters[g,x]) for x in HEROES)))
(folder/'Bericht.md').write_text('\n'.join(out)+'\n',encoding='utf-8')
for line in out:
    if line.startswith(('## ','| Nyra','| Tamo','| Orren')) and line.count('|')<10:
        print(line)
