using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    Observation? huntLesson;
    public override void _ExitTree(){huntLesson?.Dispose();huntLesson=null;}

    void TrailWatch(Snapshot scene)
    {
        if(Pad.Panel!=Layer.Game || !Me.Alive || Me.InCombat(Now))return;
        var p=scene.You;var d=p.Data;
        if(d.BrewUntil>Now)
        {
            string label=d.Surefoot?"Sicherer Tritt":"Wegzehrung";
            string suffix=d.VeilUntil>Now?"Schleier":d.StarBegin!=0 || d.StreakStart!=0?"Ruhend":
                d.Surefoot?Province.Rough(Me.At)?"Fester Schritt":"Bereit":Province.Pathway(Me.At)?"+15 %":"Neben dem Weg";
            StatusLine(label+"   ·   "+suffix+"   ·   "+Ceiling((d.BrewUntil-Now)/60f)+" s",copper);
        }
        if(p.RouteEnd>Now && p.Quarry>=0 && Sim.Live(p.Quarry,out var animal))
            StatusLine(animal.Name+"   ·   "+Ceiling(V.Distance(Me.At,p.Route))+" m",laurel);
        Offer? closest=null;
        foreach(var o in scene.People.Offers)
        {
            if(o.Kind is not (Service.Study or Service.Explore) || !o.Triggered || o.End<=Now || !o.Near(Me.At))continue;
            if(closest==null || o.Activated>closest.Activated)closest=o;
        }
        // Keep the live hunt diagram out of the group portraits and chat.
        float top=22+(99+27*statusCount)*Config.Interface+12;
        float scale=Min(Config.Interface,(InfoHeight-top)/355);
        using var zoom=PlaceAt(new(1411-(closest?.Kind==Service.Study?387:351)*scale,top-194*scale),scale);
        if(closest?.Kind==Service.Study)StudyWild(closest);
        else
        {
            if(huntLesson!=null){huntLesson.Dispose();huntLesson=null;}
            if(closest!=null)WatchBeetle(closest);
        }
    }

    void WatchBeetle(Offer o)
    {
        var c=new Vector2(188,330);
        Framed(new(24,194,327,331));
        LabelAt("Spähkäfer",47,225,19,pale,true);
        LabelAt((o.Goal.X<o.At.X?"Westen":"Osten")+$"   ·   {V.Distance(o.At,o.Goal):0} m",326,225,16,aqua,false,-1);
        DrawCircle(c,80,slate);
        for(int i=1;i<=3;i++)DrawArc(c,i*25,0,Tau,58,Fade(muted,.52f),1,true);
        for(int x=-14;x<14;x++)
        {
            V a=Province.OnRoad(o.Goal.X+x)-o.Goal,b=Province.OnRoad(o.Goal.X+x+1)-o.Goal;
            if(a.Length()<16 && b.Length()<16)Line(c+new Vector2(a.X,a.Y)*5,c+new Vector2(b.X,b.Y)*5,Fade(gold,.46f),6);
        }
        for(int i=0;i<4;i++)Line(c+Vector2.Right.Rotated(PI*.5f*i)*74,c+Vector2.Right.Rotated(PI*.5f*i)*81,muted,2);
        Line(c,c+Vector2.FromAngle((Now-o.Activated)*.027f)*76,aqua,1.3f);
        Diamond(c,5.9f,aqua);
        LabelAt("N",c.X,241,12,muted,false,1);
        if(o.Sightings==null)
        {
            LabelAt("Zum Abzweig unterwegs",c.X,456,17,aqua,false,1);
            Meter(new(56,485,264,5),(Now-o.Activated)/(float)Realm.ScoutFlight,aqua);
            return;
        }
        foreach(var entry in o.Sightings)
        {
            var diff=entry.At-o.Goal;
            var at=c+new Vector2(diff.X,diff.Y)*5;
            bool elite=entry.Animal is Kind.Willow or Kind.Matriarch;
            Paw(at,.87f,ink);
            Paw(at,.69f,elite?rose:laurel);
        }
        string list=string.Join("    ·    ",o.Sightings.GroupBy(s=>s.Animal).Select(group=>$"{group.Count()} × {Catalog.Name(group.Key)}"));
        LabelAt(list==""?"Kein Tier in Sicht":list,c.X,444,17,pale,true,1,285);
        LabelAt($"Sichtkreis 15 m    ·    noch {Ceiling((o.End-Now)/60f)} s",c.X,489,16,muted,false,1,286);
    }

    // Isolated client-side playback of a real encounter. Both the pose and
    // the training diagram sample the same tick, including lingering fields.
    void StudyWild(Offer o)
    {
        int frame=85+Math.Max(0,Now-o.Activated)%360;
        if(huntLesson==null || huntLesson.Now>frame || huntLesson.Subject.Kind!=o.Animal)
        {
            huntLesson?.Dispose();
            huntLesson=new Observation(o.Animal);
        }
        while(huntLesson.Now<frame)huntLesson.Next(true,false);
        var beast=huntLesson.Subject;
        var action=beast.Action;
        var spec=Species.Get(o.Animal);
        Framed(new(24,206,363,341));
        LabelAt("Wildkunde",45,233,19,pale,true);
        LabelAt(Catalog.Name(o.Animal),365,234,17,laurel,false,-1,167);
        Box(new(42,262,162,136),slate,border);
        Sample(o.Animal,new(43,271),huntLesson,.49f);
        Vector2 c=new(289,329);
        DrawCircle(c,70,slate);
        DrawArc(c,70,0,Tau,54,border,1.5f,true);
        V middle=(huntLesson.Me.At+beast.At)*.5f;
        Vector2 At(V pt)
        {
            var d=Battle.Limit(middle,pt,10)-middle;
            return c+new Vector2(d.X,d.Y)*6.12f;
        }
        bool tell=!action.Ready && frame<action.Impact;
        bool impact=!action.Ready && frame-action.Impact is >=0 and <=7;
        void Hazard(V a,V b,float radius,bool live)
        {
            Color tone=live?rose:gold;
            if(a!=b)Line(At(a),At(b),Fade(tone,.56f),Max(3,12.24f*radius));
            foreach(var pos in new[]{At(a),At(b)})
            {
                DrawCircle(pos,6.12f*radius,Fade(tone,.25f));
                DrawArc(pos,6.12f*radius,0,Tau,20,tone,1.4f,true);
                if(a==b)break;
            }
        }
        if((tell || impact) && !Battle.Vines(beast) && beast.Kind!=Kind.Moth)
        {
            if(beast.Kind==Kind.Crab)
                for(int s=-1;s<=1;s+=2)Hazard(ValeHunts.Claw(action,s,false),ValeHunts.Claw(action,s,true),spec.Area,impact);
            else if(beast.Kind==Kind.Boar)
            {
                var path=new Vector2[ValeHunts.Stride+1];
                for(int i=0;i<path.Length;i++)path[i]=At(ValeHunts.Bend(action,i/(float)ValeHunts.Stride));
                DrawPolyline(path,Fade(impact?rose:gold,.61f),spec.Area*12.24f,true);
            }
            else if(beast.Kind==Kind.Bumble)
            {
                Vector2[] fan=new Vector2[22];fan[0]=At(action.Origin);
                for(int j=0;j<=20;j++)fan[j+1]=At(action.Origin+Battle.Rotate(action.Direction,(j*.1f-1)*spec.Area)*spec.Reach);
                DrawColoredPolygon(fan,Fade(impact?rose:gold,.43f));
            }
            else
            {
                bool lane=beast.Kind is Kind.Stag or Kind.Otter or Kind.Ram;
                Hazard(lane?action.Origin:action.Goal,action.Goal,spec.Area,impact);
            }
        }
        foreach(var effect in huntLesson.World.Sim.Fields)
            if(effect.Kind is FieldKind.Thorns or FieldKind.Pollen or FieldKind.Rockfall)
                Hazard(effect.A,effect.Kind==FieldKind.Thorns?effect.B:effect.A,effect.Radius,effect.Active(frame));
        Paw(At(beast.At),.63f,pale);
        Diamond(At(huntLesson.Me.At),7,mint);
        if(tell)Meter(new(46,407,316,5),(frame-action.Start)/(float)Math.Max(1,action.Impact-action.Start),gold);
        LabelAt(impact?"Kontakt":tell?"Ausholen":huntLesson.Stage,49,433,16,impact?rose:tell?gold:muted,true,0,195);
        LabelAt("Übung   ·   "+Ceiling((o.End-Now)/60f)+" s",361,433,15,mint,false,-1);
        string line="";int y=472;
        foreach(var word in spec.Advice.Split(' '))
        {
            if(Length(line+word,16)>304){LabelAt(line,48,y,16,white);y+=21;line="";}
            line+=word+" ";
        }
        LabelAt(line,48,y,16,white);
    }
}
