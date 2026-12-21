using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy;

public partial class Hud : Control
{
    public Clearing World=null!;
    readonly List<(Effect data,float born)> effects=[];
    readonly SystemFont title=new(){FontNames=["DejaVu Serif","Georgia","serif"],FontWeight=700};
    readonly SystemFont text=new(){FontNames=["Lato","DejaVu Sans"],FontWeight=700};
    readonly Color ink=new("102536"), dark=new("091923ee"), frame=new("d69d4c"),
                   gold=new("ffe499"), white=new("fffae0"), mint=new("68ffe2");
    Duel D => World.State;
    float T => World.Time;

    readonly List<(Vector3 grip,Vector3 tip,float time)> steel=[],violet=[];
    void Trail(ICombatant c,Fighter f,List<(Vector3,Vector3,float)> history)
    {
        history.RemoveAll(s=>T-s.Item3>.112f);
        if(f.Motion.Damage==0 || Math.Abs(f.Frame-f.Motion.Impact)>5 || World.EndTime>0)return;
        if(history.Count>0 && history[^1].Item3==T)return;
        history.Add((c.Grip,c.Edge,T));
    }
    public void Tick()
    {
        Trail(World.Hero,D.Kael,steel);
        Trail(World.Enemy,D.Veyra,violet);
        foreach(var e in D.Events) effects.Add((e,T));
        effects.RemoveAll(e=>T-e.born>.7f);
    }
    public void Reset(){effects.Clear();steel.Clear();violet.Clear();}

    void Label(string str, Vector2 center, int size, Color color, bool serif=false)
    {
        var font=serif?title:text;
        var pos=(center+new Vector2(-font.GetStringSize(str,fontSize:size).X*.5f,size*.33f)).Round();
        DrawStringOutline(font,pos+Vector2.Down,str,HorizontalAlignment.Left,-1,size,4,new Color("0d1924d9"));
        DrawString(font,pos,str,HorizontalAlignment.Left,-1,size,color);
    }

    void Stroke(Vector2 a,Vector2 b,Color c,float width=2)=>DrawLine(a,b,c,width,true);
    void Jewel(Vector2 p,float s, Color c)
    {
        DrawColoredPolygon([p+Vector2.Up*s,p+Vector2.Right*(s*.73f),p+Vector2.Down*s,p+Vector2.Left*(s*.73f)],c);
    }
    void Panel(Vector2 p,Vector2 s,Color c,Color rim,float bevel=9)
    {
        float x=s.X/2,y=s.Y/2,b=bevel;
        Vector2[] outline=[new(-x+b,-y),new(x-b,-y),new(x,-y+b),new(x,y-b),new(x-b,y),new(-x+b,y),
            new(-x,y-b),new(-x,-y+b),new(-x+b,-y)];
        for(int i=0;i<outline.Length;i++)outline[i]+=p;
        DrawColoredPolygon(outline,c);
        DrawPolyline(outline,rim,1.6f,true);
    }
    void Bar(Vector2 p,float w,float h,float ratio,Color color)
    {
        DrawRect(new Rect2(p-new Vector2(2,2),new Vector2(w+4,h+4)),new Color("071521"));
        var rect=new Rect2(p,new Vector2(w*ratio,h));
        DrawRect(rect,color);
        DrawRect(new Rect2(p, new Vector2(w*ratio,h*.27f)),new Color(1,1,1,.28f));
    }

    readonly Color danger=new("ff734d"),blue=new("5ae1f7"),pink=new("ff86ce");
    float Unit=>810/World.Zoom;

    const float HeroTag=3.79f;
    void Plate(Fighter f,string name,Color hue,Vector2 offset)
    {
        var top=World.Screen(f.Position,(f==D.Kael?HeroTag:3.26f)+f.Height)+offset+Vector2.Up*4;
        Label(name,top+new Vector2(0,-17),15,white);
        Bar(top-new Vector2(46,4),92,7,f.Health/(float)f.MaxHp,hue);
        for(int i=1;i<6;i++)Stroke(top+new Vector2(92*i/6f-46,-4),top+new Vector2(92*i/6f-46,3),ink,1);
        if(f==D.Kael)Bar(top+new Vector2(-46,5),92,3,D.Empowered?D.Ult/(float)Duel.UltDuration:D.Momentum/100,D.Empowered?mint:gold);
    }

    void DangerZone()
    {
        var f=D.Veyra;
        if(!f.Winding)return;
        var m=f.Motion;
        float t=f.Frame/(float)m.Impact;
        var fill=new Color(1,.123f,.12f,.09f+t*.16f);
        var outline=t>.73f?new Color("ffdb82"):danger;
        var axis=f.Face;
        var side=new V(-axis.Y,axis.X);
        Vector2 At(V v)=>World.Screen(v,.04f);
        if(f.Action==Act.Thrust)
        {
            Vector2 Point(float x,float y)=>At(f.Start+axis*x+side*y*m.Angle);
            Vector2[] rect=[Point(0,-1),Point(m.Range,-1),Point(m.Range,1),Point(0,1)];
            DrawColoredPolygon(rect,fill);
            for(int j=0;j<4;j++)Stroke(rect[j],rect[(j+1)%4],outline,2);
            for(int j=0;j<4;j++)
            {
                float x=(j+t)*m.Range*.25f;
                Stroke(Point(x-.4f,.42f),Point(x,0),outline);
                Stroke(Point(x-.4f,-.42f),Point(x,0),outline);
            }
        }
        else
        {
            bool disc=f.Action==Act.Smash;
            var center=disc?f.End:f.Position;
            var points=new Vector2[disc?65:67];
            var inner=new Vector2[65];
            for(int j=0;j<=64;j++)
            {
                float angle=m.Angle*(j/32f-1);
                var dir=(Cos(angle)*axis+Sin(angle)*side)*m.Range;
                points[j]=At(center+dir);inner[j]=At(center+dir*t);
            }
            if(!disc){points[65]=At(center);points[66]=points[0];}
            DrawColoredPolygon(points,fill);
            DrawPolyline(points,outline,2.4f,true);
            DrawPolyline(inner,outline,1.4f,true);
        }
    }

    void Ribbon(List<(Vector3 grip,Vector3 tip,float time)> path,Color c)
    {
        for(int i=1;i<path.Count;i++)
        {
            var a=path[i-1];var b=path[i];
            if(b.time-a.time>.04f)continue;
            var p=World.Project(a.tip);var q=World.Project(b.tip);
            var u=World.Project(a.grip.Lerp(a.tip,.57f));var v=World.Project(b.grip.Lerp(b.tip,.57f));
            var opacity=1-(T-a.time)/.12f;
            c.A=opacity*.5f;
            if(Abs((p-u).Cross(q-u))>.5f)DrawColoredPolygon([p,u,q],c);
            if(Abs((q-u).Cross(v-u))>.5f)DrawColoredPolygon([q,u,v],c);
            Stroke(p,q,new Color(c,opacity*.9f),5);
            Stroke(p,q,new Color(white,opacity),2);
        }
    }

    void Effects()
    {
        Ribbon(steel,D.Empowered?mint:blue);
        Ribbon(violet,pink);
        if(D.Guarding)
        {
            var p=World.Screen(D.Kael.Position,1.28f);
            DrawCircle(p,1.24f*Unit,new Color("6cfaff28"));
            DrawCircle(p,1.24f*Unit,mint,false,2,true);
            DrawArc(p,1.29f*Unit,-PI/2,-PI/2+Tau*(1-D.Kael.Frame/(D.Empowered?19f:13f)),60,white,3,true);
        }
        if(D.Link>0 || D.HookLife>0)
        {
            var a=World.Project(World.Hero.Hand);
            var b=World.Screen(D.Link>0?D.Veyra.Position:D.Hook,1.14f);
            var dir=(b-a).Normalized();
            float n=Max(1,Ceiling(a.DistanceTo(b)/(Unit*.27f)));
            for(int j=0;j<n;j++)
            {
                var p=a.Lerp(b,j/n);
                var q=a.Lerp(b,(j+1)/n);
                Stroke(p,q,ink,5);
                Stroke(p,q,j%2==0?blue:gold,2.5f);
                Stroke(p-dir.Orthogonal()*2,p+dir.Orthogonal()*2,white,1);
            }
            Jewel(b,9,mint);
        }
        foreach(var (e,born) in effects)
        {
            if(e.Cue is Cue.Slash or Cue.Cast or Cue.Warn or Cue.Win or Cue.Down)continue;
            float age=(T-born)/.7f;
            var pos=World.Screen(e.At,1.29f);
            var c=e.Cue switch{Cue.Hurt or Cue.Slam=>danger,Cue.Parry=>white,Cue.Hit=>gold,_=>blue};
            if(e.Value>0 && age<.92f)
                Label($"{e.Value}",pos+new Vector2(e.Cue==Cue.Hurt?-52:52,-Unit*.55f-79*Sqrt(age)),24,c,true);

            if(e.Cue is Cue.Slam or Cue.Parry or Cue.Awaken)
                DrawArc(pos,Unit*(.53f+1.91f*Sqrt(age)),0,Tau,60,new Color(c,1-age),3,true);
            if(age>.51f)continue;
            for(int j=0;j<16;j++)
            {
                var dir=Vector2.Right.Rotated(2.4f*j);
                var p=pos+dir*Unit*(.12f+Sqrt(age)*(1+j%4*.52f))+Vector2.Down*(age*age*Unit);
                Stroke(p,p+dir*Unit*(.51f-age)*.55f,new Color(c,1-age*1.8f),2.3f);
            }
        }
    }
    static readonly string[] hints=[
        "Spalthieb   ·   Dreimal drücken, der dritte Treffer schleudert hoch",
        "Eiserner Eid   ·   Kurz vor dem Treffer parieren und automatisch kontern",
        "Bannkette   ·   Zielen, treffen, erneut drücken zum Heranziehen",
        "Eidbruch   ·   Bei 100 Momentum für acht Sekunden verstärken",
        "Ausweichen   ·   Zum Cursor oder in Laufrichtung"];
    void Skill(int i)
    {
        var a=(Ability)(i+1);
        var p=new Vector2(596+62*i,753);
        var cd=D.Cooldown[i+1];
        bool active=a switch{Ability.Chain=>D.Link>0,Ability.Awaken=>D.Empowered,Ability.Guard=>D.Guarding,_=>false};
        if(active)cd=0;
        var c=i switch{0=>gold,1=>mint,2=>blue,3=>new Color("ff9565"),_=>steelColor};
        if(active)c=mint;
        Panel(p,new(52,52),dark,active || (i==3 && D.Momentum>=100)?gold:new Color("8f805f"),6);
        if(i==0)
        {
            Stroke(p+new Vector2(-13,10),p+new Vector2(10,-13),c,5);
            Stroke(p+new Vector2(-11,-1),p+new Vector2(0,10),white,3);
            DrawArc(p+new Vector2(-2,1),16,-1.7f,-.04f,14,c,2,true);
            for(int j=0;j<3;j++)Jewel(p+new Vector2(-9+j*9,-20),3,j==D.Combo?c:steelColor);
        }
        else if(i==1)
        {
            DrawPolyline([p+new Vector2(0,-17),p+new Vector2(12,-11),p+new Vector2(10,4),
                p+new Vector2(0,12),p+new Vector2(-10,4),p+new Vector2(-12,-11),p+new Vector2(0,-17)],c,3,true);
            Jewel(p+Vector2.Up*3,7,white);
        }
        else if(i==2)
        {
            for(int j=-1;j<2;j++)DrawCircle(p+new Vector2(j*8,-j*8-2),7,c,false,3,true);
        }
        else if(i==3)
        {
            Jewel(p+Vector2.Up*2,17,c);Jewel(p+Vector2.Up*2,11,ink);
            Jewel(p+Vector2.Up*2,6,gold);
            for(int j=-1;j<=1;j+=2)Jewel(p+new Vector2(15*j,-7),6,c);
            Bar(p+new Vector2(-20,15),40,3,D.Empowered?D.Ult/480f:D.Momentum/100,c);
        }
        else
            for(int j=-1;j<2;j++)DrawPolyline([p+new Vector2(10*j-4,-12),p+new Vector2(10*j+4,-3),p+new Vector2(10*j-4,6)],white,3,true);
        if(cd>0)
        {
            Panel(p,new(49,49),new Color("05141aed"),ink,5);
            Label((cd/60f).ToString("0.0"),p,16,white);
        }
        string letter=i switch{0=>"Q",1=>World.Wasd?"F":"W",2=>"E",3=>"R",_=>"LEER"};
        Label(letter,p+new Vector2(0,23),14,white);
    }

    readonly Color steelColor=new("98a5b3");
    public override void _Draw()
    {
        if(World.Portrait)return;
        DangerZone();
        Effects();
        if(World.Destination is V dest)
        {
            var to=World.Screen(dest);
            DrawArc(to,12+3*Sin(T*10),0,Tau,32,mint,2,true);
            Jewel(to,5,gold);
        }
        if(World.Chasing)DrawArc(World.Screen(D.Veyra.Position),Unit*.83f,0,Tau,48,danger,1.5f,true);
        var gap=World.Screen(D.Kael.Position,HeroTag)-World.Screen(D.Veyra.Position,3.26f+D.Veyra.Height);
        bool crowded=Abs(gap.X)<109 && Abs(gap.Y)<53;
        var nudge=crowded?Vector2.Right*((gap.X<0?-1:1)*(112-Abs(gap.X))*.5f):Vector2.Zero;
        foreach(var (e,born) in effects)
            if(e.Cue==Cue.Parry)
                Label("PARADE",World.Screen(D.Kael.Position,HeroTag)+nudge+new Vector2(0,-45-35*(T-born)),17,mint);
        Plate(D.Kael,"Kael",new Color("85d79a"),nudge);
        Plate(D.Veyra,"Veyra",new Color("ed6652"),-nudge);
        if(D.Veyra.Winding)
        {
            var p=World.Screen(D.Veyra.Position,3.26f)-nudge+new Vector2(0,-38);
            Bar(p-new Vector2(36,0),72,3,D.Veyra.Frame/(float)D.Veyra.Motion.Impact,gold);
        }
        Panel(new(720,42),new(390,52),dark,frame,5);
        Label("Kael",new(572,29),16,white,true);
        Label("Veyra",new(863,29),16,white,true);
        Label($"{D.Kael.Health}",new(664,29),15,mint);
        Label($"{D.Veyra.Health}",new(776,29),15,pink);
        Bar(new(542,48),147,7,D.Kael.Health/(float)D.Kael.MaxHp,new Color("6cc6ad"));
        Bar(new(750,48),147,7,D.Veyra.Health/(float)D.Veyra.MaxHp,new Color("da5b58"));
        Jewel(new(720,42),16,gold);
        Jewel(new(720,42),10,ink);
        for(int i=0;i<5;i++)Skill(i);
        string info=World.Movie?"":World.Demo?"F2   ·   Demo beenden":D.Mode==Mode.Ready?
            (World.Wasd?"WASD   ·   Laufen":"Rechtsklick   ·   Laufen oder angreifen")+"     /     Tab   ·   Steuerung wechseln     /     F2   ·   Demo":"";
        var mouse=GetViewport().GetMousePosition();
        for(int i=0;i<5;i++)if(mouse.DistanceTo(new Vector2(596+62*i,753))<28)info=hints[i];
        if(D.Link>0 && !World.Movie)info="E   ·   Zur Gegnerin ziehen";
        if(D.Momentum>=100 && !World.Movie)info="R   ·   Eidbruch bereit";
        if(info!="")Label(info,new(720,700),16,white);
        if(World.Paused || World.EndTime>.61f)
        {
            DrawRect(new Rect2(0,0,1440,810),new Color("0b182c88"));
            Panel(new(720,405),new(570,168),ink,frame,14);
            Label(World.Paused?"Pause":D.Mode==Mode.Won?"Duell gewonnen":"Niederlage",new(720,365),31,gold,true);
            Label($"{D.Parries} Paraden    ·    {D.Tick/60f:0.0} s Kampfzeit",new(720,411),17,white);
            Label(World.Paused?"Esc   ·   Weiterspielen":"Enter   ·   Neues Duell",new(720,453),17,white);
        }
    }
}
