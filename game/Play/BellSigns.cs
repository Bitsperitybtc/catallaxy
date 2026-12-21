using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    void Boil(Field f)
    {
        bool steam=f.Kind==FieldKind.Steam;
        float age=Now-f.Born;
        var col=steam?new Color("97eee3"):new Color("ff703c");
        if(!steam)
        {
            Disc(f.A,f.Radius,col,.21f,f.Radius>1?2.45f:1.021f);
            if(f.Radius>1)DrawPolyline(Ring(f.A,f.Radius-.12f,.044f,42,PI/2,-Tau*(f.End-Now)/(f.End-f.Start)),gold,2.4f,true);
        }
        int count=f.Radius>1?34:5;
        if(Config.Reduced)count/=3;
        for(int i=0;i<count;i++)
        {
            float t=(age+17*i+f.Id*3)%37/37f;
            float a=i*2.39f+.32f*f.Id;
            var at=f.A+new V(Cos(a),Sin(a))*f.Radius*(.28f+.47f*Abs(Sin(a*2)));
            if(!steam && Foundry.Wet(at))continue;
            var p=Point(at,t*(steam?1.87f:1.31f)+.047f)+new Vector2(3.21f*Sin(t*4+a),0);
            float alpha=Sin(PI*t);
            if(steam)
            {
                Light(p,Game.Zoom*(.43f+t)*.87f,Fade(pale,alpha*.74f));
                DrawCircle(p,Game.Zoom*(.063f+.121f*t),Fade(col,.162f*alpha));
            }
            else
            {
                Light(p,Game.Zoom*(.64f-.22f*t),Fade(col,alpha*.85f));
                Line(p,p+Vector2.Down*(Game.Zoom*.23f*(1-t)),Fade(new("ffe26d"),alpha*.79f),2.6f);
                Diamond(p,3.8f*alpha,gold);
            }
        }
    }

    void Toll(Field f)
    {
        bool live=f.Start<=Now;
        float start=Atan2(f.B.Y,f.B.X),gap=Battle.HarmonicSpan;
        Color amber=new("ff9856");
        float progress=live?1:(Now-f.Born)/(float)(f.Start-f.Born);
        float radius=f.Radius;
        float faint=live?Math.Clamp((f.End-Now)/16f,.14f,1):1;
        if(!live)
        {
            for(int i=0;i<3;i++)
                DrawPolyline(Ring(f.A,3.24f+i*4.14f,.038f,64,start+gap,Tau-gap*2),Fade(amber,.41f),1.6f,true);
            DrawPolyline(Ring(f.A,3.53f,.038f,44,start+gap,(Tau-gap*2)*progress),pale,2.41f,true);
        }
        for(int side=-1;side<=1;side+=2)
        {
            V dir=Battle.Rotate(f.B,gap*side);
            Line(Point(f.A+dir*Max(live?radius-.76f:1.73f,.1f)),Point(f.A+dir*14.75f),Fade(mint,.92f*faint),2.5f);
        }
        if(!live || radius<8)
        {
            for(int i=0;i<3;i++)
            {
                V pt=f.A+f.B*(4.42f+i*.79f);
                Vector2 l=Point(pt-f.B*.23f+Battle.Side(f.B)*.32f),r=Point(pt-f.B*.23f-Battle.Side(f.B)*.32f);
                Line(l,Point(pt),mint,2);Line(r,Point(pt),mint,2);
            }
        }
        if(!live)return;
        float half=Battle.HarmonicWidth;
        var points=Ring(f.A,radius,.051f,72,start+gap,Tau-gap*2);
        DrawPolyline(points,Fade(rose,.24f*faint),Game.Zoom*half*1.52f,true);
        foreach(float r in new[]{Max(.032f,radius-half),radius+half})
            DrawPolyline(Ring(f.A,r,.063f,72,start+gap,Tau-gap*2),Fade(amber,faint),2.14f,true);
        DrawPolyline(points,Fade(pale,.91f*faint),1.66f,true);
        for(int i=1;i<72;i+=3)
        {
            float a=.6f+.42f*Sin(i+Now*.186f);
            var pixel=points[i]-new Vector2(0,Game.Zoom*.64f*a);
            if(!Config.Reduced)Line(pixel,points[i],Fade(amber,.83f*faint),1.74f);
            Diamond(points[i],a*4.75f,Fade(pale,faint));
        }
    }

    void Below(Snapshot frame)
    {
        if(frame.People.Furnace is not FurnaceView f || Province.Zone(Me.At)!=Region.Foundry)return;
        bool active=Foundry.Testing(f.Phase);
        bool valves=Foundry.NeedsValve(f.Phase);
        var boss=Sim.At(f.Boss);
        string use=Keys.Label(Button.Use);
        var label=Foundry.Name(f.Phase);
        if(active)label+="   ·   "+Distinctions.Duration(Math.Max(0,f.End-Now));
        Box(new(480,18,473,86),Fade(ink,.93f),border);
        LabelAt(label,720,40,20,pale,true,1,451);
        if(boss!=null)
        {
            Meter(new(499,61,442,6),boss.Hp/(float)boss.MaxHp,f.Phase is BellPhase.Last or BellPhase.Strike?rose:gold);
            Line(new(740,57),new(740,71),pale,1);
        }
        string help=f.Phase switch {
            BellPhase.Entry=>"Rußmolche im Wasser abfangen   ·   Weiter nach Osten",
            BellPhase.Ready=>Foundry.AtGate(Me.At)?use+"   ·   Die Glocke anschlagen":"Beim Amboss im Osten sammeln",
            BellPhase.Waves=>"Durch die türkisfarbene Öffnung der Ringe laufen",
            BellPhase.Cool or BellPhase.Storm=>(f.Valve==0?"Norden   ·   Kupfer":"Süden   ·   Jade")+
                $"   ·   {f.Count} / {f.Required}   ·   {use} am Rad",
            BellPhase.Strike=>"Den Glockengießer treffen   ·   Die Glut meiden",
            BellPhase.Last=>"Letzte Ringe   ·   Den Kern treffen",
            BellPhase.Won=>use+"   ·   Zum Förderkorb oder eine neue Runde",
            _=>use+"   ·   Zurück zur Schwelle"
        };
        LabelAt(help,720,84,16,mint,false,1,446);
        if(f.People<=1 && f.Actors.Length<=1)
            StatusLine(f.Clean?"Kühle Hände   ·   unversehrt":"Kühle Hände   ·   Versuch beendet",f.Clean?mint:muted);
        if(valves)
        {
            V at=Foundry.Valve(f.Valve);
            var point=Point(at,1.97f);
            float glow=.5f+.5f*Sin(Now*.11f);
            Color color=f.Valve==0?new("ffad45"):new("58ffd2");
            Light(Point(at,.74f),Game.Zoom*3,Fade(color,.729f));
            DrawPolyline(Ring(at,1.69f,.04f,40),color,2.2f,true);
            DrawPolyline(Ring(at,1.526f,.04f,4,Now*.022f),Fade(color,.75f),1.6f,true);
            if(Foundry.Turnable(f.Valve,Me.At))
                TextAt(use+"   ·   Drehen",point,18,pale,true,1,174,true);
            else
            {
                var dir=Battle.Normal(at-Me.At,V.UnitX);
                var tip=Point(Me.At+dir*(1.68f+.33f*glow),.074f);
                for(int s=-1;s<=1;s+=2)Line(tip,tip+Offset(dir*-.55f+Battle.Side(dir)*.32f*s),color,3.5f);
                Diamond(point,8.48f+2.34f*glow,color);
                if(f.Valve==0)Diamond(point,4,ink);
            }
            if(f.TurnedBy>=0)
            {
                var bridge=Point(at,2.55f);
                Meter(new(bridge-new Vector2(63,5),new(126,9)),(Now-f.Started)/(float)Math.Max(1,f.Complete-f.Started),color);
            }
        }
        if(f.Phase is BellPhase.Ready or BellPhase.Wipe)
            TextAt("Amboss",Point(Foundry.Threshold,1.87f),16,pale,true,1,116,true);
    }
    void FurnaceMenu(Snapshot frame,Action<string,Action,bool> add)
    {
        if(frame.People.Furnace is not FurnaceView f || Province.Zone(Me.At)!=Region.Foundry)return;
        void Offer(string label,Handle use)=>add(label,()=>Game.Send(new(Verb.Operate,f.Id,(int)use)),true);
        if(f.Phase==BellPhase.Wipe)
            Offer("Neuer Versuch ab der Schwelle",Handle.Encore);
        if(f.Phase==BellPhase.Won)Offer("Gießerei erneut betreten",Handle.Encore);
        if(Foundry.AtGate(Me.At) && f.Phase==BellPhase.Ready)Offer("Den Glockengießer wecken",Handle.Begin);
        if(!Foundry.Testing(f.Phase) && (Foundry.Approach(Me.At) || f.Phase is BellPhase.Won or BellPhase.Wipe))
            Offer("Zurück in den Flüsterforst",Handle.Exit);
    }
}
