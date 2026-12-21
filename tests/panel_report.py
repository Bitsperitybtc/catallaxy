#!/usr/bin/env python3
"""The seven teammates and opponents including their orders' starting seeds are held fixed."""
from pathlib import Path
from itertools import groupby,combinations
from collections import defaultdict
from statistics import mean
import csv
import sys
from balance_report import HEROES, records, require, row, table, rates, decimal

folder=Path(sys.argv[1])
fixtures={}
choices=defaultdict(list)
per_path=defaultdict(list)
per_pair=defaultdict(list)
per_skill=defaultdict(list)
matched=set()
for (n,flip),roster in groupby(records(folder,'panel-class'),key=lambda p:(int(p['sample']),int(p['flip']))):
    hero=HEROES[(n//35)%8]
    crew=list(roster)
    require(len(crew)==8 and set(u['hero'] for u in crew)==set(HEROES),'Aufstellung')
    player=next(p for p in crew if p['hero']==hero)
    setup=tuple(sorted((p['hero'],p['seat'],p['side'],p['style'],p['seed'],
                        '' if p is player else p['path']+p['pair']) for p in crew))
    key=(n%280,flip)
    require(setup==fixtures.setdefault(key,setup),'Andere Siebenergruppe')
    p,pair=player['path'],player['pair']
    idx=(hero,n%35,flip,p,pair)
    require(idx not in matched,'Doppelter Versuch')
    matched.add(idx)
    point=(n%35,int(player['won']))
    choices[hero,p+pair].append(point)
    per_path[hero,p].append(point)
    per_pair[hero,pair].append(point)
    for code in pair:
        per_skill[hero,code].append(point)
require(len(matched)==8*45*70 and len(choices)==360 and all(len(v)==70 for v in choices.values()),'Fehlende Paarungen')


def rate(group):
    return mean(v for n,v in group)


def percent(group):
    return decimal(100*rate(group))


text=['# Alle Technikpaare im Brückenvergleich','',
      '25.200 echte Simulationen mit acht Spielfiguren. Pro Klasse und Auswahl 35 Gruppen auf beiden Ufern. '
      'Die sieben übrigen Builds, Positionen, Startwerte und Spielweisen sind innerhalb jedes direkten Vergleichs gleich. '
      'Die Werte zeigen den Anteil der Siege für das Team der wechselnden Person. '
      'Eine einzelne Zelle umfasst nur 70 Spiele. Bei 360 Zellen können die Extremwerte stark schwanken. '
      'Die ausführliche Tabelle enthält zusätzlich die Streuung über die 35 Gruppen und die Stichprobenumfänge.']
table(text,'Klasse','Pfad 1','Pfad 2','Pfad 3','Paar mit den meisten Siegen, alle Pfade','Paar mit den wenigsten Siegen, alle Pfade')
for h in HEROES:
    pairs=sorted((rate(v),code) for (a,code),v in per_pair.items() if h==a)
    def pair_at(i):
        _,code=pairs[i]
        return code+' · '+rates(per_pair[h,code])
    text.append(row(h,*(percent(per_path[h,x]) for x in '123'),pair_at(-1),pair_at(0)))
    print(h,pair_at(-1),pair_at(0))
text.extend(['','## Technikbeiträge in Prozent','',
             'Pro Technik über alle fünf möglichen Partner und alle drei Pfade. Das beschreibt die Leistung mit dieser Technik im jeweiligen Feld, keine isolierte Effektstärke.'])
table(text,'Klasse',*('T'+x for x in '123456'))
for h in HEROES:
    text.append(row(h,*(percent(per_skill[h,x]) for x in '123456')))
text.extend(['','## Alle Kombinationen in Prozent','','Pro Zelle die drei Pfade in Buchreihenfolge. [Aufschlüsselung mit Stichproben und Unsicherheit](optionen.csv).'])
table(text,'Techniken',*HEROES)
for u,v in combinations('123456',2):
    text.append(row(u+v,*(' / '.join(percent(choices[h,k+u+v]) for k in '123') for h in HEROES)))
(folder/'Bericht.md').write_text('\n'.join(text)+'\n',encoding='utf-8')
with (folder/'optionen.csv').open('w',newline='',encoding='utf-8') as file:
    writer=csv.writer(file)
    writer.writerow(['hero','path_pair','wins','n','percent_ci'])
    for (h,code),v in sorted(choices.items()):
        writer.writerow([h,code,sum(q for _,q in v),len(v),rates(v)])
