using System;
using System.Linq;
using static System.MathF;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    static string SiegeName(ArenaView war,int side)=>side==War.West?war.LeftName:war.RightName;
    static string Role(int side)=>side==War.West?"Angriff":"Verteidigung";
    void Crest(Vector2 at,float k,int team,Color color)
    {
        Vector2 P(float x,float y)=>at+new Vector2(x,y)*k;
        Vector2[] outline=[P(-15,-16),P(-6,-14),P(0,-18),P(6,-14),P(15,-16),
            P(14,3),P(10,11),P(0,18),P(-10,11),P(-14,3),P(-15,-16)];
        DrawColoredPolygon(outline,ink);
        DrawPolyline(outline,color,1.8f*k,true);
        if(team==War.West)
        {
            foreach(int s in new[]{-1,1})
            {
                DrawColoredPolygon([P(0,4),P(s*11,-11),P(s*10,-3),P(s*4,5)],color);
                Line(P(0,6),P(s*8,2),color,1.75f*k);
            }
            Diamond(P(0,-6),5*k,gold);
        }
        else
        {
            foreach(int s in new[]{-1,1})
            {
                Line(P(s*9,-3),P(s*6,7),color,2*k);
                Line(P(s*9,-3),P(s*4,-1),color,2*k);
                Line(P(s*3,-5),P(s*4,-1),color,2*k);
            }
            Line(P(-6,7),P(6,7),color,2*k);
            Diamond(P(0,-8),4.3f*k,gold);
        }
    }

    void SiegeBoard(Snapshot view,ArenaView match,SiegeView fort)
    {
        int age=Now-match.Start;
        bool red=Me.Side==War.West,ready=age<0;
        var local=view.People.Players.First(x=>x.Id==Me.Id);
        if(Pad.Panel is Layer.Map)return;
        if(Pad.Panel==Layer.War){Forces(view,match,fort);return;}
        if(Pad.Panel is not (Layer.Game or Layer.Chat))return;
        int left=Math.Max(0,(match.Limit-age+59)/60);
        bool crossed=fort.Open!=Access.None;
        bool held=fort.Held(War.West);
        var dark=Fade(ink,.932f);
        Box(new(24,22,233,108),dark,border);
        Crest(new(58,57),1.24f,Me.Side,mint);
        LabelAt(Role(Me.Side)+"   ·   "+Siege.Squad(local.Seat/4),94,45,17,pale,true,0,149);
        LabelAt(SiegeName(match,Me.Side),94,72,16,mint,false,0,145);
        Btn(37,92,207,28,Keys.Label(Button.Match)+"    Beide Aufstellungen",()=>Game.Open(Layer.War),false,14);
        Box(new(286,18,856,80),dark,border,10,1.52f);
        int phase=!crossed?0:held?2:1;
        string time=ready?$"In {Ceiling(-age/60f):0} s":$"{left/60:00}:{left%60:00}";
        LabelAt(time,361,46,22,gold,true,1);
        LabelAt(fort.Small?"Übung":"Grauwacht",361,75,15,muted,false,1);
        for(int i=0;i<3;i++)
        {
            int x=441+228*i;
            bool active=i==phase;
            var tone=active?gold:phase>i?mint:muted;
            Diamond(new(x,45),active?8:5,tone);
            if(active)Diamond(new(x,45),3,ink);
            LabelAt(i==0?"Zugänge":i==1?"Signaltürme":"Glocke",x+16,44,17,active?pale:muted,true);
            if(i==0)
            {
                string open=fort.Open switch{Access.Gate=>"Haupttor offen",Access.Locks=>"Mühlgraben offen",Access.All=>"Alle offen",
                    _=>$"Tor {fort.Ram*100/Siege.Run}%    ·    Winden {(fort.Turned==0?0:1)}/2"};
                LabelAt(open,x+16,72,15,tone,false,0,201);
                if(!crossed)Meter(new(x+14,88,174,3),fort.Ram/(float)Siege.Run,gold);
            }
            if(i==1)for(int j=0;j<2;j++)
            {
                var t=fort.Tower(j);int from=x+16+j*95;
                Color side=TeamColor(t.Owner);
                if(t.Owner==War.West)Diamond(new(from+6,72),7,side);
                else DrawRect(new(from+1,67,10,10),side);
                LabelAt(j==0?"Nord":"Süd",from+21,72,15,side);
                if(t.Change>0)Meter(new(from,88,69,3),t.Change/(float)Siege.Claim,t.Owner==Me.Side?rose:mint);
            }
            if(i==2)
            {
                if(fort.Bell is Hoist rope)
                {
                    float done=Math.Clamp((Now-rope.Start)/(float)Siege.Ring,0,1);
                    LabelAt((red?"Halten":"Unterbrechen")+$"   {8*done:0.0} / 8 s",x+16,71,16,red?mint:rose,true,0,193);
                    Meter(new(x+14,88,185,4),done,red?mint:rose);
                }
                else LabelAt(!held?"Turm erforderlich":red?"8 Sekunden läuten":"Seil schützen",x+16,72,15,tone);
            }
        }
        SiegeMini(view,fort);
        if(Pad.Panel!=Layer.Game)return;
        if(ready){Muster(view,match,local.Seat);return;}
        if(Game.Until<=Now && Now-fort.LastEvent<152)
        {
            float size=Min(635,Length(fort.News,16)+42);
            Box(new(720-size/2,112,size,35),dark,border);
            LabelAt(fort.News,720,129,16,pale,false,1,size-24);
        }
        if(!Me.Alive){ReturnPanel(view,match);return;}
        ContextAction(match,fort,local);
    }

    void SiegeMini(Snapshot view,SiegeView fort)
    {
        Vector2 Mini(V pos)=>new(1299+(pos.X)*1.47f,84+(pos.Y-360)*1.47f);
        var o=War.Center;
        Box(new(1172,21,254,157),Fade(ink,.89f),border);
        Vector2 a=Mini(o-new V(76,35));
        DrawRect(new(a,new Vector2(152*1.47f,70*1.47f)),new("203c3e"));
        void Vertical(float x,Color ink,float stroke)=>Line(Mini(o+new V(x,-35)),Mini(o+new V(x,35)),ink,stroke);
        Vertical(Citadel.Water,new Color("315978"),12);
        Vertical(Citadel.Gate,new Color("9b8b76"),4);
        foreach(float z in new[]{0f,Citadel.Stream,-Citadel.Stream})
        {
            Line(Mini(o+new V(-45,z)),Mini(o+new V(-32,z)),new("817462"),6);
            bool open=(fort.Open&(z==0?Access.Gate:Access.Locks))!=0;
            Line(Mini(o+new V(-27,z)),Mini(o+new V(-19,z)),open?gold:ink,4);
        }
        for(int i=0;i<2;i++)
        {
            var tower=fort.Tower(i);
            Diamond(Mini(Siege.Target(i)),5,fort.Latched(i)?aqua:muted);
            var p=Mini(Siege.Tower(i));
            DrawCircle(p,6,ink);
            if(tower.Owner==War.West)Diamond(p,5,TeamColor(tower.Owner),1);
            else DrawRect(new(p-Vector2.One*3.6f,Vector2.One*7.2f),TeamColor(tower.Owner));
        }
        Diamond(Mini(Siege.Target(2)),8,fort.Bell==null?gold:rose);
        if((fort.Open&Access.Gate)==0)Diamond(Mini(Siege.Cart(fort.Ram)),7,gold,1);
        foreach(var p in view.People.Players)
        {
            var u=Sim.At(p.Id);
            if(u==null || !u.Alive || u==Me || p.Seat<0)continue;
            bool ally=u.Side==Me.Side;
            if(!ally && (!Siege.Close(Me.At,u.At,14) || !Sim.Sight(Me,u)))continue;
            var k=Mini(u.At);
            if(ally)DrawCircle(k,2.1f,mint,true,-1,true);else Diamond(k,3,rose,1);
        }
        foreach(var m in view.You.Markers)
            if(m.Until>Now)DrawArc(Mini(m.At),7,0,Tau,18,gold,1.65f,true);
        var you=Mini(Me.At);
        DrawCircle(you,5,ink);
        DrawCircle(you,3.54f,white);
        Btn(1186,142,226,24,Keys.Label(Button.Map)+"   Lageplan   ·   "+Keys.Label(Button.Ping)+"   Signal",()=>Game.Open(Layer.Map),false,14);
    }
}
