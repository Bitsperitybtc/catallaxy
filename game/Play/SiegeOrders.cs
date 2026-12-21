using System;
using System.Linq;
using static System.MathF;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    void Muster(Snapshot scene,ArenaView match,int seat)
    {
        Framed(new(353,527,734,191));
        bool red=Me.Side==War.West;
        Crest(new(410,592),1.81f,Me.Side,mint);
        LabelAt("Trupp "+Siege.Squad(seat/4)+"    ·    "+Role(Me.Side),462,562,23,pale,true,0,586);
        LabelAt(red?"Rammbock begleiten oder beide Winden bedienen.":"Am Rammbock in der Überzahl bleiben oder einzelne Winden zurückdrehen.",462,599,17,white,false,0,596);
        LabelAt(red?"Dann einen Turm nehmen und 8 Sekunden das Seil halten.":"Erobert die Türme zurück. Betäubung und Fesseln lösen den Griff.",462,626,16,muted,false,0,595);
        int places=match.Fort!.Small?8:32;
        LabelAt($"{scene.People.Players.Count(p=>p.Seat>=0 && !p.Bot)} von {places} Plätzen belegt. Bots ergänzen beide Seiten.",394,675,16,gold,false,0,414);
        Btn(832,652,218,46,"Zurückziehen",()=>Game.Send(new(Verb.ExitMatch)));
    }
    void ReturnPanel(Snapshot view,ArenaView match)
    {
        int left=Siege.UntilWave(Now,match.Start,Me.LostAt);
        var slayer=Sim.At(Me.Slayer);
        var owner=slayer?.Pet==true?Sim.At(slayer.Owner):null;
        string who=slayer==null?"Grauwacht":owner==null?slayer.Name:owner.Name+" · "+slayer.Name;
        Framed(new(365,509,710,190));
        LabelAt("Gefallen   ·   "+who,400,546,21,rose,true,0,417);
        LabelAt($"Welle in {Ceiling(left/60f):0} s",1041,546,21,gold,true,-1);
        LabelAt("Nächster Anlauf. Bei Verlust eines Turms rückt dein Trupp zum nächsten sicheren Ort.",402,581,15,muted,false,0,628);
        for(int i=0;i<4;i++)
        {
            int k=i;
            bool available=k is 0 or 3 || match.Fort!.Tower(k-1).Owner==Me.Side;
            string point=k switch{0=>"Trupp",1=>"Nordturm",2=>"Südturm",_=>"Rückraum"};
            Btn(400+i*160,608,148,42,point,()=>Game.Send(new(Verb.Reinforce,match.Id,k)),view.You.Reinforce==i,16,!available);
        }
        LabelAt("Drei Sekunden Schutz bis zur ersten eigenen Aktion",720,673,15,mint,false,1);
    }
    void Forces(Snapshot scene,ArenaView match,SiegeView fort)
    {
        using var panel=PanelZoom();
        Framed(new(155,57,1130,691));
        LabelAt(fort.Small?"Übung in Grauwacht":"Die Glocke von Grauwacht",207,102,27,pale,true);
        LabelAt(Keys.Label(Button.Ping)+"   Signal für deinen Trupp",1067,102,16,muted,false,-1);
        Btn(1084,82,153,42,"Schließen",()=>Game.Open(Layer.Game));
        for(int s=0;s<2;s++)
        {
            int side=War.West+s,x=203+s*536;
            var tone=TeamColor(side);
            var team=scene.People.Players.Where(p=>p.Seat>=0 && Sim.At(p.Id)?.Side==side).OrderBy(p=>p.Seat).ToArray();
            Crest(new(x+14,164),.96f,side,tone);
            LabelAt(SiegeName(match,side),x+49,163,22,tone,true,0,283);
            LabelAt(Role(side)+$"   {team.Count(p=>!p.Bot)} / {(fort.Small?4:16)}",x+485,163,15,white,false,-1);
            for(int i=0;i<(fort.Small?4:16);i++)
            {
                var member=Array.Find(team,p=>p.Seat==i);
                int y=218+(i/4)*125+i%4*24;
                if(i%4==0)
                {
                    Line(new(x,y-17),new(x+489,y-17),Fade(tone,.32f));
                    LabelAt(Siege.Squad(i/4),x+4,y,14,muted);
                }
                if(member==null)
                {
                    LabelAt(Now<match.Start?"Frei":"Verbindung getrennt",x+83,y,14,muted);
                    continue;
                }
                var u=Sim.Actors[member.Id];
                var text=u==Me?gold:u.Alive?white:muted;
                if(u==Me)Diamond(new(x+76,y),4.6f,gold);
                LabelAt(u.Name,x+86,y,15,text,false,0,144);
                LabelAt(u.Kind.ToString(),x+236,y,14,tone,false,0,67);
                string techniques=u.Kit!.SkillAt(Slot.D,u.Build).Name+" / "+u.Kit.SkillAt(Slot.F,u.Build).Name;
                LabelAt(u.Alive?techniques:"Welle in "+Ceiling(Siege.UntilWave(Now,match.Start,u.LostAt)/60f)+" s",x+485,y,14,text,false,-1,176);
            }
        }
        if(fort.Small)
        {
            Line(new(208,338),new(1229,338),border);
            int i=0;
            foreach(string stage in new[]{"Begleite den Rammbock in der Überzahl. Eine andere Gruppe kann zwei Winden öffnen.",
                "Am Turm zählt die stärkere Seite im Kreis. Ein gehaltener Turm bringt die Verstärkung nach vorn.",
                "Am Glockenseil einmal "+Keys.Label(Button.Use)+" drücken und acht Sekunden ruhig bleiben. Eine Fessel unterbricht das Läuten."})
            {
                Diamond(new(225,390+i*62),7,gold);
                LabelAt(stage,257,390+i++*62,18,white,false,0,948);
            }
        }
        LabelAt(Keys.Label(Button.Map)+"   Lageplan    ·    Enter   Chat    ·    Tab   Kanal wechseln    ·    "+Keys.Label(Button.Match)+"   Zurück",720,709,16,muted,false,1,941);
    }
    void ContextAction(ArenaView war,SiegeView fort,Presence local)
    {
        bool red=Me.Side==War.West;
        int key=Siege.Near(Me.At);
        if(key>=0 && fort.Work(key) is Hoist active && active.Id==Me.Id)
        {
            float t=(Now-active.Start)/(float)(active.End-active.Start);
            Box(new(491,563,458,78),Fade(ink,.94f),gold);
            LabelAt(Siege.Point(key)+"    ·    Stillhalten",518,590,19,pale,true);
            LabelAt($"{(active.End-Now)/60f:0.0} s",921,590,19,gold,false,-1);
            Meter(new(520,616,400,7),t,gold);return;
        }
        if(key>=0 && fort.Work(key)==null && Siege.CanTurn(key,Me.Side,fort.Open,fort.Turned,fort.Held(War.West)))
        {
            string job=key==2?"Glocke läuten":Siege.Point(key)+(red?" öffnen":" zurückdrehen");
            Btn(510,568,420,53,Keys.Label(Button.Use)+"   "+job+"   ·   "+(key==2?8:fort.Small?4:6)+" s",Game.Use,true,19);
        }
        if(Me.Safe>Now && Me.Safe-Me.SpawnTick>60)
            TextAt("Schutz    "+((Me.Safe-Now)/60f).ToString("0.0")+" s",Point(Me.At,3.8f),15,aqua,true,1,173,true);
        Mission call=SiegePilot.Assign(fort,Now-war.Start,local.Seat,red,Strategy.Split,0);
        string label=call.Job switch {Objective.Tower=>Siege.Flag(call.Lane),Objective.Winch=>Siege.Point(call.Lane),
                                      Objective.Escort=>"Rammbock",_=>"Glocke"};
        string description=call.Job switch{
            Objective.Winch=>red?"Winde in Ruhe bedienen":"Geöffnete Winde zurückdrehen",
            Objective.Escort=>red?"In der Überzahl schieben":"Geleit an der Brücke stoppen",
            Objective.Tower=>fort.Tower(call.Lane).Owner==Me.Side?"Am Turm Verstärkung sichern":"Die Mehrheit im Kreis halten",
            _=>red?"Seil der Glocke erreichen":"Glockenseil unterbrechen"};
        Vector2 from=new(1288,574);
        Box(new(1153,530,269,101),Fade(ink,.91f),border);
        V delta=call.Center-Me.At;
        Vector2 compass=Offset(delta).Normalized();
        var tip=new Vector2(1187,565);
        DrawArc(tip,18,0,Tau,36,border,1.35f,true);
        if(delta.LengthSquared()>10)
        {
            var edge=compass.Orthogonal()*6.8f;
            DrawColoredPolygon([tip+compass*14,tip-compass*9+edge,tip-compass*4,tip-compass*9-edge],gold);
        }
        else Diamond(tip,8,gold);
        LabelAt(label,1222,554,17,pale,true,0,182);
        LabelAt($"Empfehlung   ·   {delta.Length():0} m",1222,577,14,muted,false,0,171);
        LabelAt(description,from.X,606,15,white,false,1,244);
    }
}
