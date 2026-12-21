#!/usr/bin/env python3
"""A dedicated series for one nominated class pairing. Do not mix in the main release sample."""
import sys
from pathlib import Path
from statistics import mean
from balance_report import records, require, rates, table, row, Bins, number, decimal

folder=Path(sys.argv[1])
a,b=folder.name.split('-')
series=int(sys.argv[2])
sample_size=int(sys.argv[3])
total=Bins()
seen=set()
for v in records(folder,'ref'):
    i=int(v['sample'])
    flip=int(v['flip'])
    x,y=int(v['a_path']),int(v['b_path'])
    parts=i,flip,x,y
    require(v['a_hero']==a and v['b_hero']==b and parts not in seen and 0<=i<sample_size,'Paarung')
    require(int(v['a_seed'])==101+series*1000000+100*i and int(v['b_seed'])==int(v['a_seed'])+1,'Startwert')
    require(flip in (0,1) and 1<=x<=3 and 1<=y<=3,'Seite und Pfad')
    seen.add(parts)
    for name in ('Alle',a+' im '+('Westen' if flip==0 else 'Osten'),a+' · '+str(x),b+' · '+str(y),
                 str(x)+' / '+str(y),v['a_style']+' / '+v['b_style']):
        total[name].append((i,int(v['result'])))
require(len(seen)==sample_size*18,'Lücken im Versuchsplan')
out=['# '+a+' und '+b,'',f'Gezielte Nachprüfung mit Serie {series} und {number(sample_size)} frischen Startwerten. '
     'Alle neun Kombinationen mit Seitenwechsel. Prozentanteil der entschiedenen Duelle für '+a+' und Streuung nach Startwerten. '
     'Bei den Spielweisen kommt die erste Klasse zuerst.']
table(out,'Auswahl',a,b,'Unentschieden','Zeitablauf',a+' in % [95 %]')
for key,values in total.items():
    counters=[sum(v==k for n,v in values) for k in (1,-1,0,2)]
    out.append(row(key,*(number(z) for z in counters),rates([(n,int(v==1)) for n,v in values if abs(v)==1])))
(folder/'Bericht.md').write_text('\n'.join(out)+'\n',encoding='utf-8')
print('\n'.join(out[6:10]))
