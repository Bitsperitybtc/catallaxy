#!/usr/bin/env python3
"""Read the actual tournament output. Requires only the Python standard library."""
import argparse
import collections
import csv
import math
import statistics
from itertools import combinations
from pathlib import Path

HEROES = 'Kael Iven Liora Sera Orren Nyra Fenna Tamo'.split()
Counter = collections.Counter
Bins = lambda: collections.defaultdict(list)


def records(path, name):
    with (path / (name + '.csv')).open(encoding='utf-8', newline='') as stream:
        yield from csv.DictReader(stream)


def number(n):
    return f'{n:,}'.replace(',', '.')


def decimal(x):
    return f'{x:.1f}'.replace('.', ',')


def pct(value):
    return decimal(100 * value) + ' %'


def row(*values):
    return '| ' + ' | '.join(str(v) for v in values) + ' |'


def table(out, *names):
    out.extend(['', row(*names), row(*(['---'] * len(names)))])


def require(ok, message):
    if not ok:
        raise ValueError(message)


def interval(series):
    """Approximate standard error of the ratio, clustered by the sampled seed.

    The two sides and different builds of a seed must not count as independent.
    The design uses fixed inputs. This is a sensitivity estimate, not inference
    about a distribution of human players.
    """
    wins = sum(s for s, n in series.values())
    total = sum(n for s, n in series.values())
    if not total:
        return '–'
    p = wins / total
    g = len(series)
    if g < 2:
        return pct(p)
    var = sum((s - p * n) ** 2 for s, n in series.values()) * g / (g-1)
    margin = 1.96 * math.sqrt(var) / total
    if margin == 0:
        return pct(p) + ' (konstant)'
    return f'{decimal(p*100)} [{decimal(max(0, p-margin)*100)}–{decimal(min(1, p+margin)*100)}]'


def rates(values):
    bins = collections.defaultdict(lambda: [0, 0])
    for seed, result in values:
        if result not in (0, 1):
            continue
        bins[seed][0] += result
        bins[seed][1] += 1
    return interval(bins)


def summary(values):
    return pct(sum(w for _, w in values)/len(values)) if values else '–'


def duo(path, name, out):
    counts = Counter()
    seen = set()
    fights = Bins()
    times = Bins()
    by_hero = Bins()
    builds = Bins()
    styles = Bins()
    mixed = Bins()
    flags = []
    stalls = []
    samples = set()
    max_chain = 0
    side = []
    for r in records(path, name):
        a,b = r['a_hero'],r['b_hero']
        x,y = int(r['a_path']),int(r['b_path'])
        n,swap = int(r['sample']),int(r['flip'])
        outcome = int(r['result'])
        require(outcome in (-1, 0, 1, 2) and swap in (0,1), 'Unbekannter Ausgang')
        require(int(r['ticks'])<=5400 and (outcome!=2 or int(r['ticks'])==5400),'Zeitgrenze')
        require(int(r['a_seed'])!=int(r['b_seed']),'Gleiche Ströme')
        require(all(h in HEROES for h in (a,b)) and 1<=x<=3 and 1<=y<=3,'Klasse oder Pfad')
        key = (a,b,x,y,r['a_pair'],r['b_pair'],n,swap)
        require(key not in seen,'Doppelter Versuch')
        seen.add(key)
        samples.add(n)
        counts[outcome]+=1
        times[a,b].append(int(r['ticks'])/60)
        fights[a,b].append((n,outcome))
        max_chain = max(max_chain,int(r['a_chain']),int(r['b_chain']))
        if outcome in (0, 2):
            continue
        side.append((n,int((outcome==1) != bool(swap))))
        for h,p,k,f in ((a,x,'a_',1),(b,y,'b_',-1)):
            if k=='b_' and name not in ('ref','mirror'):
                continue
            point = (n,int(outcome==f))
            by_hero[h].append(point)
            builds[h,p].append(point)
            styles[h,r[k+'style']].append(point)
            if name=='pairs':
                mixed[h,p,r[k+'pair']].append(point)
    require(samples==set(range(len(samples))), 'Lücken in der Startreihe')
    for a,b,x,y,p,q,n,swap in seen:
        require((a,b,x,y,p,q,n,1-swap) in seen,'Fehlender Seitenwechsel')
        if name=='ref':
            require(a!=b and p==('12','34','56')[x-1] and q==('12','34','56')[y-1],'Falsche Vorlage')
        if name=='pairs':
            require(p in {str(u)+str(v) for u,v in combinations(range(1,7),2)} and b in ('Kael','Liora','Orren') and y==1 and q=='12','Falsche Paarung')
    expected = {'ref':252,'mirror':24,'pairs':1080,'focus':192,'reserve':192}[name]
    require(len(seen)==expected*len(samples)*2,'Lücken im Versuchsplan')
    labels = {'ref':'Referenzduelle','mirror':'Spiegelduelle','pairs':'Freie Technikpaare',
              'focus':'Starke Einzelkombinationen','reserve':'Schwache Einzelkombinationen'}
    out.extend(['','## '+labels[name],'',f'{number(len(seen))} Duelle mit {len(samples)} Startwerten und beiden Seiten. '
                f'{number(counts[1])} Siege der ersten und {number(counts[-1])} der zweiten Auswahl, '
                f'{counts[0]} Remis und {counts[2]} Zeitabläufe. '
                f'Siege vom Westufer in Prozent {rates(side)}. Längste ununterbrochene Betäubung {max_chain} Schritte.'])
    if name in ('ref','mirror'):
        table(out,'Auswahl A','B','A siegt','B siegt','Remis','Zeit','A in % [95 %]','Ø Sekunden')
        for (a,b),lst in fights.items():
            c=Counter(w for _,w in lst)
            decisions=[(n,int(w==1)) for n,w in lst if abs(w)==1]
            if not decisions or abs(sum(x for _,x in decisions)/len(decisions)-.5)>.15000001:
                flags.append(a+' / '+b)
            if c[2]>.1*len(lst):
                stalls.append(a+' / '+b)
            out.append(row(a,b,c[1],c[-1],c[0],c[2],rates(decisions),decimal(statistics.mean(times[a,b]))))
        out.extend(['','Außerhalb 35 bis 65 % über alle Vorlagen   '+(', '.join(flags) or 'keine Paarung')+'.',
                    'Mehr als 10 % Zeitabläufe   '+(', '.join(stalls) or 'keine Paarung')+'.'])
        if name=='ref':
            table(out,'Klasse','Siege in % [95 %]','Vorlage 1','Vorlage 2','Vorlage 3','Druck','Abwarten')
            for h in HEROES:
                out.append(row(h,rates(by_hero[h]),*(summary(builds[h,i]) for i in range(1,4)),
                               *(summary(styles[h,style]) for style in ('Press','Read'))))
    elif name=='pairs':
        out.extend(['','Pro Feld alle drei festen Gegner Kael, Liora und Orren mit Vorlage 1, je zweimal pro Startwert. '
                    'Die zwei Ziffern bezeichnen die Techniken in der Reihenfolge des Buches. Je Zelle stehen die Werte für die drei Talentabschlüsse in Prozent.'])
        with (path/'auswahl.csv').open('w',newline='',encoding='utf-8') as file:
            csv_out=csv.writer(file)
            csv_out.writerow(['hero','path','pair','decisions','wins','percent_ci'])
            for (hero,p,pair),lst in sorted(mixed.items()):
                csv_out.writerow([hero,p,pair,len(lst),sum(w for _,w in lst),rates(lst)])
        table(out,'Paar',*HEROES)
        for u,v in combinations(range(1,7),2):
            key=str(u)+str(v)
            def cell(hero):
                return ' / '.join(str(round(statistics.mean(w for _,w in mixed[hero,i,key])*100)) if mixed[hero,i,key] else '–' for i in range(1,4))
            out.append(row(key,*(cell(h) for h in HEROES)))
        out.extend(['','[Stichproben und Unsicherheit pro Zelle](auswahl.csv). '
                    'Eine Technik wie der Platztausch mit einem einwilligenden Partner hat im Duell keinen Partner. Der Dreiervergleich ist ein Suchlauf.'])
    else:
        out.extend(['','Je Klasse dieselbe vor der Gegenprobe festgelegte freie Kombination gegen alle acht Klassen mit allen drei Vorlagen.'])
        picks={a:(x,p) for a,b,x,y,p,q,n,swap in seen}
        table(out,'Klasse','Pfad','Techniken','Entscheidungen','Siege in % [95 %]')
        for h in HEROES:
            out.append(row(h,*picks[h],number(len(by_hero[h])),rates(by_hero[h])))
    return len(seen), flags, stalls
def team(path, name, out):
    matches = {}
    players = Bins()
    points = Bins()
    reasons = Counter()
    setups = collections.defaultdict(Counter)
    west = []
    longest = 0
    above = []
    below = []
    for r in records(path,name):
        i,swap = int(r['sample']),int(r['flip'])
        require((i,swap) not in matches and int(r['winner']) in (-1,1),'Doppelte Runde')
        matches[i,swap]=r
        reasons[r['reason']]+=1
        west.append((i,int((int(r['winner'])==1) != bool(swap))))
        require((int(r['west'])>int(r['east']))==west[-1][1],'Punkte widersprechen Sieg')
    for r in records(path,name+'-class'):
        i,swap,seat = int(r['sample']),int(r['flip']),int(r['seat'])
        h=r['hero']
        players[i,swap].append(r)
        require(int(r['won'])==int((int(matches[i,swap]['winner'])==1)==(seat<4)),'Falsche Zuordnung')
        if name in ('stack','formation') and seat!=0 or name=='pick' and HEROES[(i//35)%8]!=h:
            continue
        points[h].append((i,int(r['won'])))
        longest=max(longest,int(r['chain']))
    for i,swap in matches:
        crew=players[i,swap]
        mirror=players[i,1-swap]
        require(len(crew)==len(mirror)==8 and len(set(p['seat'] for p in crew))==8,'Keine zwei Viererteams')
        if name not in ('stack','formation'):
            require(len({p['hero'] for p in crew})==8, 'Klasse fehlt')
        key = lambda q:q['seat']
        for left,right in zip(sorted(crew,key=key), sorted(mirror,key=key)):
            require(left['side']!=right['side'] and all(left[t]==right[t] for t in ('hero','path','pair','style','seed')),'Kein echter Seitenwechsel')
    for r in records(path,name+'-skills'):
        setups[r['hero']][r['skill']]+=int(r['amount'])
    def comeback(threshold):
        return sum(int(r['comeback'])>=threshold for r in matches.values())
    def selected(h):
        return [r for crew in players.values() for r in crew if r['hero']==h]
    labels = {'bridge':'Brückenwacht','stack':'Viermal dieselbe Klasse gegen eine gemischte Gruppe',
              'formation':'Viermal dieselbe Klasse gegen alle 35 gemischten Aufstellungen ohne sie',
              'pick':'Eine starke Kombination unter sieben normalen Vorlagen',
              'draft':'Alle acht mit den ausgewählten freien Paaren'}
    out.extend(['','## '+labels[name],'',f'{number(len(matches))} Spiele. Pro Seite vier Personen. '
                f'{reasons["30 Sekunden Kontrolle"]} durch Kontrolle, {reasons["Zeit abgelaufen"]} bei Zeitablauf und {reasons["Erster freier Punkt"]} in der Verlängerung entschieden. '
                f'{comeback(300)} Siege nach mindestens fünf Sekunden Rückstand, davon {comeback(900)} nach mindestens 15 Sekunden. '
                f'Westufer in Prozent {rates(west)}.'])
    if name!='bridge':
        table(out,'Klasse','Spiele','Siege','Anteil in % [95 %]')
        for h in HEROES:
            out.append(row(h,len(points[h]),sum(w for _,w in points[h]),rates(points[h])))
        return
    table(out,'Klasse','Siege mit','Siege ohne','Siege in % [95 %]','1','2','3','Ø s am Ziel','Ø Kills','Ø Tode')
    for h in HEROES:
        units=selected(h)
        won=sum(w for _,w in points[h])
        p=won/len(units)
        if p>.55: above.append(h)
        if p<.45: below.append(h)
        mean = lambda k:statistics.mean(int(r[k]) for r in units)
        paths=[summary([(r['sample'],int(r['won'])) for r in units if int(r['path'])==j]) for j in (1,2,3)]
        out.append(row(h,won,len(units)-won,rates(points[h]),*paths,decimal(mean('goal')/60),decimal(mean('kills')),decimal(mean('deaths'))))
    out.append('')
    out.append('Oberhalb 55 %   '+(', '.join(above) or 'keine Klasse')+'. Unterhalb 45 %   '+(', '.join(below) or 'keine Klasse')+'.')
    table(out,'Klasse','Ø Schaden','Ø Heilung','Ø Schutz¹','Ø betäubt in s','Ø gefesselt in s','Längste Betäubung in s','Drei häufigste Vorbereitungen')
    for h in HEROES:
        units=selected(h)
        mean=lambda k:statistics.mean(int(r[k]) for r in units)
        leading=' · '.join(f'{k} ×{v}' for k,v in setups[h].most_common(3))
        out.append(row(h,*(number(round(mean(k))) for k in ('damage','heal','shield')),
                       *(decimal(mean(k)/60) for k in ('lock','root')),decimal(max(int(r['chain']) for r in units)/60),leading))
    out.extend(['','¹ Schutz zählt im Kampf protokollierte Absorption und Abfangaktionen. Mehrere Effekte können sich überschneiden. '
                'Betäubung verhindert Handeln. Eine Fessel blockiert die Bewegung, lässt aber weitere Fähigkeiten zu. '
                f'Längste ununterbrochene Betäubung über alle Spiele {longest} Schritte bei 60 Hz. '
                'Pro Tod werden alle unterschiedlichen Paare aus Urheber und vorbereitender Fähigkeit in den vorigen 150 Schritten gezählt. Der letzte Schadensstoß zählt dafür nicht. '
                'Basic ist ein Grundangriff, T1 bis T6 bezeichnen die Techniken in Buchreihenfolge. Der Luchs und das Geschütz stehen separat beim Besitzer. '
                'Das ist eine zeitliche Zuordnung. Sie misst keinen kausalen Anteil am Sieg.'])
    table(out,'Fehlende Klasse','Häufigstes siegreiches Team ohne sie','Siege dieses Teams','Verschiedene Siegesteams ohne sie')
    for h in HEROES:
        victories=Counter()
        for crew in players.values():
            group=tuple(sorted((p['hero'] for p in crew if p['won']=='1'),key=HEROES.index))
            if h not in group:
                victories[group]+=1
        combo,n=victories.most_common(1)[0] if victories else ((),0)
        out.append(row(h,', '.join(combo),n,len(victories)))
    return above+below


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('folder',type=Path)
    parser.add_argument('--complete',action='store_true')
    args=parser.parse_args()
    folder=args.folder
    out=['# Kampfprotokoll · '+folder.name,'',
         'Automatisierte Versuche mit nummerierten Eingaben. Jede Paarung wechselt die Seiten, behält aber Personen, Build, Reaktionsstil und Startwert. '
         'Die Duellquote bezieht sich auf Entscheidungen vor Ablauf der 90 Sekunden. Remis und Zeitabläufe bleiben getrennt. Bei Zeitablauf steht der Sieger nach Restleben zusätzlich in der Spalte `official` der Rohdaten. '
         'Die Intervalle sind näherungsweise 95-Prozent-Bereiche für die Streuung zwischen Startwerten. Beide Seiten und alle Vorlagen eines Startwerts bilden eine gemeinsame Stichprobeneinheit. '
         'Für den Anteil p ist der Standardfehler die Wurzel aus der um den Faktor g/(g−1) korrigierten Summe der quadratischen Abweichungen zwischen beobachteten und erwarteten Siegen je Startwert, geteilt durch alle Entscheidungen. '
         'Es gibt g Startwerte. Die feste Gegnerauswahl und die Botlogik grenzen die Aussage ein. Keine Schätzung der menschlichen Spielstärke.']
    n=0
    for name in ('ref','mirror','pairs','focus','reserve','bridge','pick','draft','stack','formation'):
        if not (folder/(name+'.csv')).exists():
            require(not args.complete,'Fehlt '+name)
            continue
        if name in ('ref','mirror','pairs','focus','reserve'):
            amount,flags,stalls=duo(folder,name,out)
            print(name,amount,'außerhalb',flags,'Zeit',stalls)
            if args.complete and name=='ref':
                require(amount==25200,'25.200 Duelle erforderlich')
            n+=amount
        else:
            outside=team(folder,name,out)
            print(name,'außerhalb',outside or [])
    require(n>0,'Keine Duelle')
    (folder/'Bericht.md').write_text('\n'.join(out)+'\n',encoding='utf-8')
    print(folder/'Bericht.md')


if __name__=='__main__':
    main()
