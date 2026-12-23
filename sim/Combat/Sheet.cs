#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;

namespace Catallaxy.World;

// Persisted order. Append only.
public enum Stat:byte { Str,Agi,Vit,Int,Dex,Luk }
public enum Art:byte
{
    // Nyra. Ten techniques, then four passives.
    Cut,Shade,Hook,Rift,Dance,Veil,Dark,Parry,Steal,Venom,Twin,Edge,Thread,Paws,
    // Thessa. Twelve spells, then four passives.
    Ember=0,Flood,Rock,Concord,Orbs,Gale,Spring,Bulwark,Blaze,Bolt,Vortex,Shell,Flame,Tide,Breeze,Stone,
    None=255
}

public record StatSpec(string Short,string Name,string Gives);
// Column and row place the node in the book. A stage is the rank at which
// the technique itself changes. All ranks in between scale its numbers and
// the drawn blade alike.
public record ArtSpec(string Name,string Idea,int Column,int Row,(Art Art,int Rank)[] Needs,
    (int Rank,string Text)[] Stages,bool Passive=false);

// Everything one class writes into its sheet.
public sealed record Primer(StatSpec[] Stats,ArtSpec[] Arts,Loadout Novice,Loadout Veteran,(Art Art,int Rank)[] Plan,(Stat Stat,int Limit)[] Growth);

// A character sheet with base level, job level, six attributes and a skill
// tree. All of it is packed into the loadout, so profiles, duels, the wire
// format and the training yard need no second path.
public static class Sheet
{
    public const int MaxRank=10,MaxStat=99,MaxBase=99,MaxJob=50,Stats=6,XpCap=4800;
    const float Curve=1.8f;
    // The first three techniques belong to everybody who starts out.
    const int Gift=3;

    public static readonly StatSpec[] StatBook=
    [
        new("STR","Stärke","Klingenschaden. Je zehn Punkte ein zusätzlicher Bonus."),
        new("AGI","Beweglichkeit","Angriffstempo und FLEE. Jeder volle FLEE-Balken lässt einen Grundangriff ins Leere gehen."),
        new("VIT","Vitalität","Lebenspunkte, Abwehr und kürzere Betäubung."),
        new("INT","Geist","Schaden von Gift und Vollmond. Mehr SP und schnellere Erholung."),
        new("DEX","Geschick","Kürzeres Ausholen, kürzere Abklingzeit und etwas Klingenschaden."),
        new("LUK","Glück","Lädt den kritischen Treffer schneller auf. Kein Zufall: Der KRIT-Balken zeigt ihn an.")
    ];

    public static readonly ArtSpec[] ArtBook=
    [
        new("Mondklinge","Tippen: Wurf, der an Wänden abprallt und liegen bleibt. Halten: Die Maus biegt die Bahn, die Klinge bleibt genau am Zeiger liegen. Sind beide fort, ruft dieselbe Taste sie zurück.",0,0,[],
            [(4,"Die Klinge prallt zweimal ab"),(7,"Jeder Abpraller macht sie schärfer"),(10,"Nach dem Abpraller sucht sie ihr Ziel")]),
        new("Schattenbild","Tippen: Dein Schatten läuft voraus, auch über Wände. Halten: Er bleibt dir am gewählten Punkt immer genau gegenüber. Er macht Klinge, Tanz und Gift nach. Erneut drücken: Ihr tauscht die Plätze.",1,0,[],
            [(4,"Der Tausch bremst Gegner an beiden Plätzen"),(7,"Der Schatten bleibt für einen Rückweg"),(10,"Er trifft härter und füllt eine eigene Mondphase")]),
        new("Fadenhaken","Wand, liegende Klinge oder Schatten: Der Haken reißt dich hin und schleudert dich zum gezeigten Punkt weiter. Zeigst du auf Klinge oder Schatten, bleibst du dort. Drück im Flug noch einmal, um umzulenken. Gegner ziehen dich zu sich, kleine Monster kommen zu dir.",0,1,[(Art.Cut,1)],
            [(4,"Nach Wand, Klinge oder Schatten ist er doppelt so schnell bereit"),(7,"Du schneidest alle, an denen du vorbeifliegst"),(10,"Nach Wand, Klinge oder Schatten ist sofort ein zweiter Haken frei")]),
        new("Mondsturz","Der Kreis folgt kurz dem Zeiger, dann stürzt du herab. Liegende Klingen und dein Schatten in der Nähe schlagen mit zu und füllen den Mond. Schwache Gegner werden hingerichtet. Stirbt jemand, darfst du noch einmal.",0,3,
            [(Art.Parry,1),(Art.Twin,1)],
            [(4,"Der Aufprall verlangsamt"),(7,"Der Aufprall zieht Gegner zur Mitte"),(10,"Eine Hinrichtung macht dich kurz unsichtbar")]),
        new("Klingentanz","Ein Wirbel aus vielen Hieben vor dir. Du kannst dabei weitergehen.",-1,1,[(Art.Cut,3)],
            [(4,"Der letzte Hieb trifft weit härter"),(7,"Der letzte Hieb nagelt Gegner an die Wand"),(10,"Der letzte Hieb füllt zwei Mondphasen")]),
        new("Nebelgang","Drei Sekunden unsichtbar und schnell. Angriffe und Treffer lassen dich nur kurz aufflackern. Der erste Hieb springt ans Ziel und trifft kritisch.",-2,1,[(Art.Paws,2)],
            [(4,"Löst Fesseln und Verlangsamung"),(7,"Ein Trugbild läuft für dich weiter"),(10,"Der erste Hieb füllt zwei Mondphasen")]),
        new("Finsternis","Eine Kuppel aus Nacht. Von drinnen sieht niemand hinaus, von draußen niemand hinein. Nur du siehst alles.",1,2,[(Art.Twin,2)],
            [(4,"In der Kuppel läufst du schneller"),(7,"Gegner darin werden langsamer"),(10,"Klingen kehren in der Kuppel sofort zurück")]),
        new("Gegenschnitt","Kurz parieren. Wer dich dabei trifft, hat dich im nächsten Moment im Rücken.",0,2,[(Art.Hook,2)],
            [(4,"Der Schnitt unterbricht den Angreifer"),(7,"Gelungen ist er doppelt so schnell bereit"),(10,"Gelungen macht er alle Techniken eine Sekunde früher bereit")]),
        new("Diebesgriff","Ziel anklicken. Du stiehlst Schild und Tempo, und sein letzter Skill lädt länger.",-2,2,[(Art.Veil,2)],
            [(4,"Stiehlt auch 20 SP"),(7,"Der letzte Skill lädt noch länger"),(10,"Füllt eine Mondphase und trifft alle neben dem Ziel")]),
        new("Giftklinge","Deine Klingen tropfen vor Gift. Jeder Treffer stapelt es bis zu fünfmal, eine geworfene Klinge trägt es zum nächsten Gegner.",-1,2,[(Art.Dance,1)],
            [(4,"Volles Gift bremst"),(7,"Wer an Gift stirbt, vergiftet Gegner daneben"),(10,"Volles Gift füllt eine Mondphase")]),
        new("Mondphasen","Jede andere Trefferart füllt den Mond über dem Ziel. Bei Vollmond zerreißt ihn dein nächster Hieb, umso härter, je schwächer das Ziel ist.",1,1,[(Art.Cut,2)],
            [(5,"Das Zerreißen macht den Fadenhaken bereit"),(10,"Der Riss gibt Gegnern daneben eine Phase")],true),
        new("Klingenkunde","Mehr Klingenschaden, Reichweite und kritische Wucht.",-1,0,[],
            [(5,"Die Klingen leuchten im Mondlicht"),(10,"Volle Mondklingen mit größter Reichweite")],true),
        new("Seelenernte","Besiegte Gegner heilen dich. Die Schwelle zur Hinrichtung steigt.",-1,3,[(Art.Venom,1)],
            [(5,"Jeder Sieg gibt 30 SP"),(10,"Jeder Sieg macht den Fadenhaken bereit")],true),
        new("Katzenpfoten","Mehr FLEE und Lauftempo. Ausweichen ist früher wieder bereit.",-2,0,[],
            [(5,"Ein ausgewichener Hieb gibt 15 SP"),(10,"Jede geholte Klinge macht dich schnell")],true)
    ];
    // The first byte of a sheet names its book: 0 for Nyra, 1 for Thessa.
    // Both books share every rule below.
    static byte Volume(Kind kind)=>(byte)(kind==Kind.Thessa?1:0);
    public static Primer Of(Loadout kit)=>kit.A==1?ElementBook.Primer:Night;
    public static Primer Of(Kind kind)=>kind==Kind.Thessa?ElementBook.Primer:Night;
    public static bool Belongs(Loadout kit,Kind kind)=>kit.Sheet && kit.A==Volume(kind);
    public static ArtSpec Spec(Loadout kit,Art art)=>Of(kit).Arts[(int)art];
    public static int Count(Loadout kit)=>Of(kit).Arts.Length;

    // Levels
    static float Share(int xp)=>Pow(Math.Clamp(xp,0,XpCap)/(float)XpCap,1/Curve);
    public static int Base(int xp)=>1+(int)((MaxBase-1)*Share(xp)+.0005f);
    public static int Job(int xp)=>1+(int)((MaxJob-1)*Share(xp)+.0005f);
    static int XpFor(int level,int max)=>(int)Ceiling(XpCap*Pow((level-1)/(float)(max-1),Curve));
    public static float BaseProgress(int xp)=>Fill(xp,Base(xp),MaxBase);
    public static float JobProgress(int xp)=>Fill(xp,Job(xp),MaxJob);
    static float Fill(int xp,int level,int max)
    {
        if(level>=max)return 1;
        int a=XpFor(level,max),b=XpFor(level+1,max);
        return Math.Clamp((xp-a)/(float)Math.Max(1,b-a),0,1);
    }

    // 48 points at the start, then a slowly growing gift per level. Raising
    // an attribute costs more every ten points.
    public static int StatPoints(int level)
    {
        int sum=48;
        for(int l=1;l<level;l++)sum+=l/5+3;
        return sum;
    }
    public static int Price(int value)=>value>=MaxStat?0:(value-1)/10+2;
    public static int StatCost(int value)
    {
        int sum=0;
        for(int x=1;x<value;x++)sum+=Price(x);
        return sum;
    }
    // One per level and one more every fourth. Enough to master a style, never
    // enough for everything.
    public static int ArtPoints(int job)=>job-1+job/4;
    public static int Spent(Loadout kit)
    {
        int n=-Gift;
        for(int i=0;i<Count(kit);i++)n+=kit.Rank((Art)i);
        return n;
    }
    public static int StatsSpent(Loadout kit)
    {
        int n=0;
        for(int i=0;i<Stats;i++)n+=StatCost(kit.Value((Stat)i));
        return n;
    }

    public static bool Unlocked(Loadout kit,Art art)
    {
        foreach(var (need,rank) in Spec(kit,art).Needs)if(kit.Rank(need)<rank)return false;
        return true;
    }
    public static bool Valid(Loadout kit,int level=MaxBase,int job=MaxJob)
    {
        if(!kit.Sheet || kit.A>1 || kit.B!=0 || kit.C!=0 || kit.First!=0 || kit.Second!=0 || kit.Stats>>(7*Stats)!=0)return false;
        int arts=Count(kit);
        if(arts<16 && kit.Ranks>>(4*arts)!=0)return false;
        for(int i=0;i<arts;i++)
        {
            int rank=kit.Rank((Art)i);
            if(rank>MaxRank || rank>0 && !Unlocked(kit,(Art)i))return false;
        }
        for(int i=1;i<=Loadout.Keys;i++)
        {
            var art=kit.On((Slot)i);
            if(art==Art.None)continue;
            if((int)art>=arts || Spec(kit,art).Passive || kit.Rank(art)==0 || kit.Key(art)!=(Slot)i)return false;
        }
        for(int i=0;i<Stats;i++)if(kit.Value((Stat)i) is <1 or >MaxStat)return false;
        return kit.Rank((Art)0)>0 && kit.Rank((Art)1)>0 && kit.Rank((Art)2)>0 &&
            Spent(kit)<=ArtPoints(job) && StatsSpent(kit)<=StatPoints(level);
    }
    // Lowering a rank may orphan a technique further down. Refuse instead of
    // silently refunding something the player did not click.
    public static Loadout? Learn(Loadout kit,Art art,int delta,int level,int job)
    {
        int rank=kit.Rank(art)+delta;
        if(rank is <0 or >MaxRank)return null;
        var next=kit.With(art,rank);
        if(rank==0 && next.Key(art) is not Slot.None and var gone)next=next.Clear(gone);
        if(rank==1 && delta>0 && !Spec(kit,art).Passive)next=Place(next,art);
        return Valid(next,level,job)?next:null;
    }
    // A new technique lands on its usual key, else on the first free one.
    static Loadout Place(Loadout kit,Art art)
    {
        var usual=Of(kit).Veteran.Key(art);
        if(usual!=Slot.None && kit.On(usual)==Art.None)return kit.Put(usual,art);
        for(int i=1;i<=Loadout.Keys;i++)if(kit.On((Slot)i)==Art.None)return kit.Put((Slot)i,art);
        return kit;
    }
    public static Loadout? Raise(Loadout kit,Stat stat,int delta,int level,int job)
    {
        int value=Math.Clamp(kit.Value(stat)+delta,1,MaxStat);
        if(value==kit.Value(stat))return null;
        var next=kit.With(stat,value);
        while(!Valid(next,level,job) && delta>1 && value>kit.Value(stat)+1)next=kit.With(stat,--value);
        return Valid(next,level,job)?next:null;
    }

    // True when nothing is taken back between the two sheets.
    public static bool Grows(Loadout old,Loadout kit)
    {
        for(int i=0;i<Count(kit);i++)if(kit.Rank((Art)i)<old.Rank((Art)i))return false;
        for(int i=0;i<Stats;i++)if(kit.Value((Stat)i)<old.Value((Stat)i))return false;
        return true;
    }

    internal static Loadout Make(int[] arts,int[] stats,Art[] bar,byte volume)
    {
        var kit=new Loadout(volume,0,0,0,0);
        for(int i=0;i<Stats;i++)kit=kit.With((Stat)i,stats[i]);
        for(int i=0;i<arts.Length;i++)kit=kit.With((Art)i,arts[i]);
        for(int i=0;i<bar.Length;i++)if(bar[i]!=Art.None)kit=kit.Put((Slot)(i+1),bar[i]);
        return kit;
    }
    // Every rank and attribute of the yard and the arena is spent, so a new
    // player can cast everything before reading the book.
    // The plan is the legal order in which companions and scripted journeys
    // spend their points.
    // The bar is written in the order Q W E R D F A S.
    static readonly Primer Night=new(StatBook,ArtBook,Make([1,1,1,0,0,0,0,0,0,0,0,0,0,0],[1,1,1,1,1,1],[Art.Cut,Art.Shade,Art.Hook],0),
        Make([10,7,7,7,4,4,4,4,1,4,5,3,2,2],[70,70,35,60,30,35],[Art.Cut,Art.Shade,Art.Hook,Art.Rift,Art.Dance,Art.Venom,Art.Veil,Art.Parry],0),
    [
        (Art.Hook,2),(Art.Cut,2),(Art.Twin,1),(Art.Parry,1),(Art.Rift,1),(Art.Cut,3),(Art.Dance,1),(Art.Paws,2),(Art.Veil,1),(Art.Venom,1),
        (Art.Shade,4),(Art.Cut,7),(Art.Hook,4),(Art.Twin,5),(Art.Rift,4),(Art.Dance,4),(Art.Cut,10),(Art.Parry,4),(Art.Veil,4),(Art.Venom,4),
        (Art.Shade,7),(Art.Rift,7),(Art.Hook,7),(Art.Edge,3),(Art.Thread,2),(Art.Steal,1),(Art.Dark,4)
    ],[(Stat.Agi,70),(Stat.Str,70),(Stat.Int,60),(Stat.Vit,35),(Stat.Dex,30),(Stat.Luk,35)]);
    public static Loadout Novice(Kind kind)=>Of(kind).Novice;
    public static Loadout Veteran(Kind kind)=>Of(kind).Veteran;
    public static Loadout Normal(Kind kind,Loadout kit)=>Belongs(kit,kind) && Valid(kit)?kit:Veteran(kind);

    public static Loadout Suggest(Loadout kit,int xp)
    {
        int level=Base(xp),job=Job(xp);
        foreach(var (art,rank) in Of(kit).Plan)
            while(kit.Rank(art)<rank)
            {
                if(Learn(kit,art,1,level,job) is not {} next)break;
                kit=next;
            }
        for(bool moved=true;moved;)
        {
            moved=false;
            foreach(var (stat,limit) in Of(kit).Growth)
                if(kit.Value(stat)<Math.Min(limit,1+level) && Raise(kit,stat,1,level,job) is {} next){kit=next;moved=true;}
        }
        return kit;
    }
}

// Everything the attributes turn into. Recomputed when a sheet is applied,
// never during a hit. No value in here is rolled.
public readonly record struct Derived(float Blade,float Moon,float Interval,float Windup,float Haste,float Flee,float Crit,
    float CritPower,float Defence,float Tenacity,int Health,float Sp,float Regen,float Speed,float Reach)
{
    public int Aspd=>(int)Math.Round(200-Interval*50/60f);
    public static Derived From(Loadout kit,Hero body)
    {
        if(kit.A==1)return ElementBook.Derive(kit,body);
        int str=kit.Value(Stat.Str),agi=kit.Value(Stat.Agi),vit=kit.Value(Stat.Vit),
            mind=kit.Value(Stat.Int),dex=kit.Value(Stat.Dex),luk=kit.Value(Stat.Luk);
        int edge=kit.Rank(Art.Edge),paws=kit.Rank(Art.Paws);
        float attack=str+(str/10)*(str/10)+dex/5+luk/5;
        float magic=mind+(mind/7)*(mind/7);
        return new(
            Blade:1+attack*.0009f+edge*.012f,
            Moon:1+magic*.0007f,
            Interval:body.Interval*Max(.54f,1-(agi+dex*.25f)*.0036f),
            Windup:1-dex*.003f,
            Haste:1-dex*.0022f,
            Flee:Min(35,agi*.16f+luk*.03f+paws*1.2f),
            Crit:Min(60,luk*.34f+edge*1.2f),
            CritPower:1.45f+edge*.03f,
            Defence:vit*.0018f,
            Tenacity:vit*.004f,
            Health:(int)(body.Health*NightTable.Health*(.94f+vit*.0036f)),
            Sp:100+mind*.8f,
            Regen:(8+mind*.05f)/Battle.Hz,
            Speed:body.Speed*NightTable.Speed*(1+paws*.006f+agi*.0004f),
            Reach:body.Reach+edge*.035f);
    }
}
