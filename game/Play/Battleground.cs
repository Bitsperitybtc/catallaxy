using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    internal Loadout Versus=Loadout.Template(0);
    internal WarMode Selected=WarMode.Bridge;
    internal bool SmallSiege;
    internal int scoreboardSide;
    long lastScore;
    string Team(int side)=>War.SideName(side);
    Color TeamColor(int side)=>side==Me.Side?mint:side==0?gold:rose;
    void MatchLobby(Snapshot view)
    {
        using var panel=PanelZoom();
        var active=view.People.Arena;
        Framed(new(238,71,964,644));
        LabelAt("Gefechte",282,120,31,pale,true);
        Btn(845,99,167,42,"Letzter Bericht",()=>{scoreboardSide=0;Game.Open(Layer.Results);},false,16,view.People.Report==null);
        Btn(1026,99,128,42,"Schließen",()=>Game.Open(Layer.Game));
        for(int i=0;i<4;i++)
        {
            WarMode mode=i switch{0=>WarMode.Duel,1=>WarMode.Bridge,_=>WarMode.Siege};
            bool practice=i==2;
            string label=i switch{0=>"Duell   1 : 1",1=>"Brücke   4 : 4",2=>"Burgübung   4 : 4",_=>"Grauwacht   16 : 16"};
            Btn(283+220*i,165,210,48,label,()=>{Selected=mode;SmallSiege=practice;},
                Selected==mode && (mode!=WarMode.Siege || SmallSiege==practice),18);
        }
        bool duel=Selected==WarMode.Duel;
        bool siege=Selected==WarMode.Siege;
        LabelAt(siege?"Tor oder beide Winden öffnen. Einen Turm halten und acht Sekunden lang die Glocke läuten.":
            duel?"90 Sekunden, ein Leben. Bei Ablauf entscheidet der verbleibende Lebensanteil.":
            "Haltet die Mitte insgesamt 30 Sekunden. Solange beide Seiten im Kreis sind, zählt keine Zeit.",285,250,17,white,false,0,861);
        bool canPlay=Province.Refuge(Me.At) && !Me.InCombat(Now);
        string note=!canPlay?"Zum Anmelden in Ruhe zu einem Wegstein zurückkehren.":
            siege?SmallSiege?"Acht Minuten zum Üben. Das Banner bleibt beim bisherigen Besitzer.":
                "20 Minuten. Die siegreiche Gilde verteidigt beim nächsten Termin. Freie Plätze füllen Bots.":
                "Freie Plätze füllen Bots. Für alle gelten sieben Punkte und volle Technikauswahl.";
        LabelAt(note,285,282,16,canPlay?muted:gold,false,0,856);
        LabelAt("Für diese Runde",285,339,20,gold,true);
        for(int i=0;i<3;i++)
        {
            int path=i;
            var draft=Loadout.Template(i);
            Btn(282+i*218,370,208,42,Me.Kit!.Paths[i].Name,()=>Versus=Loadout.Template(path),Versus==draft);
        }
        Btn(940,370,211,42,"Eigene Wahl",()=>Book(true),Enumerable.Range(0,3).All(i=>Loadout.Template(i)!=Versus));
        LabelAt(FieldNotes.Summary(Me.Kind,Versus),286,445,18,white,false,0,585);
        int power=Battle.TeamPower(Me.Kind);
        string pace=duel?"Duellwerte":$"Gruppenschaden {power} % des Duellwerts";
        if(Me.Kind==Kind.Sera)
        {
            string attack=duel?$"Schaden {Battle.CantorDamage} %":$"Team {power} % des Duells";
            LabelAt($"{attack}   ·   Eigene Heilung {Battle.CantorSelfHeal} %   ·   Eigener Schild {Battle.CantorSelfWard} %   ·   Heilung anderer {Battle.CantorAllyHeal} %",286,478,16,muted,false,0,842);
        }
        else LabelAt($"{pace}    ·    Talente und Abklingzeiten bleiben gleich. Reisehilfen ruhen.",286,478,16,muted,false,0,842);
        bool open=active==null || active.Mode==Selected && active.Start>Now && (!siege || active.Fort?.Small==SmallSiege);
        bool camp=Province.Refuge(Me.At) && !Me.InCombat(Now);
        var notice=active==null?"Wähle deine Seite. Der erste Beitritt startet den Countdown.":
            War.Name(active.Mode)+(active.Start>Now?" beginnt in "+Ceiling((active.Start-Now)/60f)+" s":" läuft bereits.");
        if(!camp)notice="Betritt im Frieden einen Rastplatz, um mitzumachen.";
        LabelAt(notice,285,519,18,gold,false,0,856);
        string champion=view.People.Defenders;
        if(siege && !SmallSiege)
        {
            string own=view.You.Data.Guild;
            string status=(champion==""?view.People.Banner==""?"Noch kein Wappen an der Glocke":"Frei verteidigbar   ·   "+view.People.Banner:"Verteidigung    "+champion)+
                (own==""?"     ·     Gildenlos auf beiden Seiten spielbar":"     ·     Deine Gilde    "+own);
            LabelAt(status,285,555,16,muted,false,0,847);
        }
        else if(active!=null && active.Start>Now)
        {
            string roster=string.Join("    ·    ",active.Parties.Select(id=>Sim.At(id)?.Name));
            LabelAt(roster,285,555,15,muted,false,0,847);
        }
        for(int i=0;i<2;i++)
        {
            int side=i==0?War.West:War.East;
            int fill=active?.Parties.Count(id=>Sim.At(id)?.Side==side)??0;
            int capacity=duel?1:siege && !SmallSiege?16:4;
            string guild=view.You.Data.Guild;
            string left=active?.Fort?.Attack??"",right=active?.Fort?.Defense??champion;
            string same=i==0?left:right,opposing=i==0?right:left;
            bool reserved=siege && !SmallSiege && guild!="" && (guild==opposing || same!="" && guild!=same);
            string name=siege?(i==0?"Angriff":"Verteidigung")+(!SmallSiege && same!=""?"  ·  "+same:""):Team(side);
            var verb=duel?Verb.Duel:!siege?Verb.JoinBridge:SmallSiege?Verb.SiegePractice:Verb.JoinSiege;
            Btn(284+i*443,596,423,65,name+$"   ·   {fill}/{capacity}",()=>
                Game.Send(new(verb,Index:side,Build:Versus)),true,19,!camp || !open || reserved || fill>=capacity);
        }
    }

    void WarHUD(Snapshot view)
    {
        var match=view.People.Arena;
        if(match==null)return;
        if(match.Fort is {} fort){SiegeBoard(view,match,fort);return;}
        int age=Now-match.Start;
        int side=Me.Side;
        bool preparation=age<0;
        bool duel=match.Mode==WarMode.Duel;
        if(!duel)
        {
            var c=TeamColor(match.Control);
            Disc(War.Center,4.13f,c,.045f,2.4f);
            for(int j=0;j<20;j++)
            {
                var d=Battle.Rotate(V.UnitX,j*Tau/20);
                Diamond(Point(War.Center+d*4.13f,.051f),j%5==0?6:3,c);
            }
        }
        Box(new(355,19,730,79),Fade(ink,.958f),border,10,1.66f);
        int remain=Math.Max(0,(match.Limit-age)/60);
        string text=preparation?$"Start in {Ceiling(-age/60f)}":remain==0?"Verlängerung":$"{remain/60}:{remain%60:00}";
        LabelAt(text,720,46,22,gold,true,1,145);
        LabelAt(duel?"Duell":match.Control==0?"Mitte frei halten":Team(match.Control),720,75,15,pale,false,1,183);
        for(int i=0;i<2;i++)
        {
            int team=i==0?War.West:War.East;
            int progress=i==0?match.Left:match.Right;
            var units=match.Parties.Select(id=>Sim.Actors[id]).Where(u=>u.Side==team).ToArray();
            float x=i==0?385:831;
            var hue=TeamColor(team);
            LabelAt(Team(team)+(team==side?"   ·   Wir":""),x,44,18,hue,true);
            if(!duel)
            {
                LabelAt($"{progress/60f:0.0} s",x+223,44,16,white,false,-1);
                Meter(new(x,69,223,6),progress/(float)War.Capture,hue);
            }
            else if(units.Length>0)Meter(new(x,69,223,6),units[0].Hp/(float)units[0].MaxHp,hue);
        }
        Btn(1222,28,187,39,Keys.Label(Button.Match)+"    Aufstellung",()=>Game.Open(Layer.War),false,16);
        if(!Me.Alive)
        {
            string source=Sim.At(Me.Slayer)?.Name??"Grauwacht";
            Box(new(438,520,564,99),Fade(ink,.94f),border);
            LabelAt("Gefallen   ·   "+source,720,552,22,rose,true,1);
            int next=War.BridgeWave-(age%War.BridgeWave);
            if(next+Now-Me.LostAt<War.BridgeDelay)next+=War.BridgeWave;
            LabelAt(duel?"Duell entschieden":$"Zurück in {Ceiling(next/60f)} s",720,590,19,pale,false,1);
        }
        else if(preparation)
        {
            LabelAt(Keys.Label(Button.Match)+" öffnet beide Aufstellungen",720,629,19,pale,true,1);
            Btn(576,658,288,44,"Zurückziehen",()=>Game.Send(new(Verb.ExitMatch)));
        }
        if(Pad.Panel==Layer.War)
        {
            using var scale=PanelZoom();
            Framed(new(260,152,920,486));
            LabelAt(War.Name(match.Mode),296,202,26,pale,true);
            Btn(1003,182,134,42,"Schließen",()=>Game.Open(Layer.Game));
            for(int i=0;i<2;i++)
            {
                int team=i==0?War.West:War.East;
                int x=307+i*430, row=0;
                LabelAt(Team(team),x,265,23,TeamColor(team),true);
                foreach(int id in match.Parties)
                {
                    var u=Sim.Actors[id];if(u.Side!=team || row>3)continue;
                    float y=315+row++*74;
                    LabelAt($"{u.Name}   /   {u.Kind}",x,y,18,white,false,0,391);
                    LabelAt(u.Kit!.SkillAt(Slot.D,u.Build).Name+"   ·   "+u.Kit.SkillAt(Slot.F,u.Build).Name,x,y+28,16,muted,false,0,383);
                }
            }
        }
    }

    void Results(MatchReport report)
    {
        using var panel=PanelZoom();
        Framed(new(150,72,1140,661));
        if(lastScore!=report.Id){lastScore=report.Id;scoreboardSide=0;}
        string NameOf(int team)=>report.Fort is {} f?(team==War.West?f.Attack:f.Defense):Team(team);
        string result=report.Winner==0?"Ohne Sieger":NameOf(report.Winner)+" gewinnt";
        LabelAt(War.Name(report.Mode)+"   ·   "+result,198,122,27,pale,true,0,875);
        LabelAt(report.Reason+$"    /    {report.Ticks/60f:0.0} s",198,163,18,gold);
        Btn(1094,106,145,43,"Schließen",()=>Game.Open(Layer.Game));
        float[] x=[440,576,707,837,961,1088,1203];
        int i=0;
        foreach(var header in new[]{"Klasse","K / T","Schaden","Heilung","Rettung","Kontrolle","Am Ziel"})
            LabelAt(header,x[i++],225,16,muted,false,1);
        LabelAt("Name",195,225,17,muted);
        int count=0;
        foreach(var entry in report.Lines.OrderBy(u=>u.Team).ThenByDescending(u=>u.Goal).Skip(scoreboardSide*8).Take(8))
        {
            float y=270+count++*46;
            var color=entry.Team==War.West?rose:aqua;
            Box(new(184,y-19,1066,39),Fade(color,.072f),Fade(color,.18f));
            LabelAt(entry.Name,197,y,17,color,true,0,161);
            string[] values=[entry.Kind.ToString(),$"{entry.Kills} / {entry.Deaths}",entry.Damage.ToString(),
                entry.Healing.ToString(),entry.Saves.ToString(),$"{entry.Control/60f:0.0}s",$"{entry.Goal/60f:0.0}s"];
            for(int k=0;k<values.Length;k++)LabelAt(values[k],x[k],y,16,white,false,1);
        }
        LabelAt(NameOf(War.West),203,675,17,rose,true,0,246);
        LabelAt(NameOf(War.East),457,675,17,aqua,true,0,240);
        if(report.Fort is SiegeResult stats)
        {
            string access=stats.RamAt<0?stats.LocksAt<0?"Mauer gehalten":"Mühlgraben":stats.LocksAt<0?"Rammbock":"Beide Zugänge";
            string details=$"{access}   ·   {stats.Captures} Turmwechsel   ·   {stats.Broken} Unterbrechungen   ·   {stats.TotalWaves} Wellen";
            LabelAt(details,1238,176,15,muted,false,-1,739);
        }
        if(report.Lines.Length>8)
        {
            LabelAt($"{scoreboardSide+1} / {(report.Lines.Length+7)/8}",716,623,15,muted,false,1);
            Btn(716,649,144,42,"Zurück",()=>scoreboardSide--,false,15,scoreboardSide==0);
            Btn(879,649,132,42,"Weiter",()=>scoreboardSide++,false,15,scoreboardSide*8+8>=report.Lines.Length);
        }
        Btn(1032,649,206,42,"Zu den Gefechten",()=>Game.Open(Layer.War),true);
    }
}
