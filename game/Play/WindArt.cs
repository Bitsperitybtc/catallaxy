using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    static readonly Color viridian=new("068967"),jade=new("3fffb0"),coin=new("ffbc39"),
        sun=new("fff0a7"),sea=new("6ffbff"),emberWing=new("ff5436"),evening=new("ff9662");
    static readonly Vector3 loft=Vector3.Up;

    // Fold from the carpal joint. The trailing feathers open in sequence.
    // The same wing anatomy belongs to the decoy and the great arrow.
    void Wings(Vector3 at,V heading,float scale,float spread,float beat,float alpha,bool foe,bool simple)
    {
        if(alpha<.005f || scale<=0)return;
        Vector3 front=Axis(heading),across=Axis(Battle.Side(heading));
        var accent=foe?evening:coin;
        var tone=foe?emberWing:jade;
        for(int side=-1;side<=1;side+=2)
        {
            var outwards=across*side;
            // Glide the near wing back during the upstroke. Viewed down
            // the bow the wrist would otherwise line up with the shoulder.
            float near=Mathf.SmoothStep(-.16f,.96f,outwards.Z);
            float tilt=beat*(.87f-.76f*near);
            outwards-=front*(near*.72f*spread);
            var elbow=at+scale*(outwards*(.28f+.24f*spread)+loft*(.28f+.3f*tilt)-front*.23f);
            var wrist=elbow+scale*(outwards*(.17f+.48f*spread)+loft*(.05f+.48f*tilt)+front*.5f);
            int n=simple?5:10;
            for(int j=0;j<n;j++)
            {
                float t=j/(n-1f),l=1-t;
                var start=at.Lerp(elbow,Min(1,t*1.93f)).Lerp(wrist,Mathf.SmoothStep(.43f,1,t));
                var end=start+scale*(
                    outwards*((.3f+1.01f*t*t)*spread)+
                    loft*(.66f*tilt*t+(.32f-.38f*near)*t-.24f*l)+
                    front*(-.57f-l*.55f+.76f*t*t-(1-spread)*.72f));
                var span=outwards*l+loft*(.47f+.29f*tilt)+front*t;
                var tip=scale*(front*.08f+loft*(.18f+.13f*l)-outwards*(.12f*t));
                Color tint=j==n-1?accent:foe?emberWing.Lerp(evening,t):viridian.Lerp(jade,.24f+.76f*t);
                ink.Put(Nib.Feather,start,end,tip,span*(scale*(simple?.77f:.576f)),tint,alpha);
                if(!simple && (j&1)==0)
                {
                    var p=start.Lerp(end,.66f);
                    ink.Put(Nib.Feather,start+loft*.024f,p,tip*.81f,span*(scale*.38f),
                        j==n-2?sun:tone.Lightened(.38f),alpha*.9f);
                }
            }
            ink.Stroke(at,elbow,loft*(.067f*scale),.22f*scale,tone,alpha);
            ink.Stroke(elbow,wrist,loft*(.056f*scale),.19f*scale,sun,alpha);
            ink.Stroke(at,wrist,-front*(.34f*scale),.11f*scale,accent,alpha);
        }
    }

    void Flight(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;var me=game.Hero;
        bool low=game.Config.Reduced;
        bool crowd=game.InMatch && game.View?.People.Arena?.Fort is {Small:false};
        foreach(var u in sim.Actors)
        {
            if(u.Kind!=Kind.Liora || !u.Alive || !game.Figures.TryGetValue(u.Id,out var model) ||
               !model.Parent.Visible || model.Body is not Body body || V.DistanceSquared(me.At,u.At)>27*27)continue;
            bool foe=sim.Enemies(me,u);
            bool spare=low || crowd && u!=me;
            var a=u.Action;
            var dye=foe?emberWing:jade;
            var warm=foe?evening:coin;
            if(a.Slot==Slot.R)
            {
                int after=now-a.Impact;
                float age=Math.Clamp((now-a.Start)/(float)(a.Impact-a.Start),0,1);
                float rise=Mathf.SmoothStep(.03f,.67f,age);
                float snap=Mathf.SmoothStep(0,11,after);
                float fade=1-Mathf.SmoothStep(7,19,after);
                var rear=Clearing.Ground(u.At,1.22f)+Axis(-a.Direction)*.38f;
                float wing=rise*(1.54f+.24f*Cos((age-.6f)*5))*(1-snap*.87f);
                Wings(rear+Axis(a.Direction)*(snap*2.7f),a.Direction,wing,
                    .26f+.74f*rise,.31f-.92f*Cos(PI*age)-snap*2,.87f*fade,foe,spare);
                if(!spare && after<0)
                {
                    var center=body.Grip;
                    float stage=Mathf.SmoothStep(.19f,.8f,age);
                    for(int j=0;j<7;j++)
                    {
                        float t=(age*1.27f+j*.142857f)%1;
                        float ang=Tau*(age*.8f+j*.37f);
                        var dir=Axis(Battle.Rotate(a.Direction,ang),.7f*Sin(ang*3));
                        var p=center+dir*((1-t)*2.77f);
                        ink.Stroke(p,p.Lerp(center,.67f),loft*.17f,.17f,j%3==0?coin:dye,stage*Sin(PI*t),Nib.Feather);
                    }
                }
            }
            if(u.DrawFrom>0 || a.Slot==Slot.R && now<a.Impact && now-a.Start>=22)
            {
                Vector3 p=body.PointOfArrow,b=body.Nock;
                float q=u.DrawFrom>0?u.Gauge/100f:Mathf.SmoothStep((a.Start+a.Impact)*.5f,a.Impact,now);
                bool prime=u.Gauge>=100 || a.Slot==Slot.R && a.Impact-now<13;
                var tone=prime?coin:dye;
                ink.Stroke(b,p,default,.31f*q,tone,.56f,Nib.Mist);
                ink.Stroke(b,p,default,.062f,tone,1,Nib.String);
                if(!spare && q>.44f)
                {
                    float open=(q-.44f)*1.78f;
                    for(int j=0;j<3;j++)
                    {
                        float rot=now*.093f+j*Tau/3;
                        var off=loft*Cos(rot)+Axis(Battle.Side(u.Face))*Sin(rot);
                        var bend=off*open*(prime?.36f:.25f);
                        ink.Stroke(b-off*.09f,p,bend,.092f,prime?sun:tone,.31f+.56f*open);
                    }
                }
            }
            if(a.Slot==Slot.E || a.Slot is Slot.D or Slot.F && u.Build.Technique(a.Slot)==4)
            {
                bool slide=a.Slot!=Slot.E;
                float t=a.Fraction(now);
                float pulsing=Sin(PI*t);
                V d=Battle.Normal(a.To-a.Origin,a.Direction);
                var cross=Axis(Battle.Side(d));
                var end=Clearing.Ground(u.At,slide?.29f:.56f+pulsing*.64f);
                var start=Clearing.Ground(a.Origin,.19f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var flank=cross*sign;
                    var curve=flank*(.46f+.22f*t)+loft*(slide?.15f:.64f*t);
                    var tip=end+flank*.34f;
                    ink.Stroke(start+flank*.06f,tip,curve,.36f,dye,pulsing);
                    ink.Stroke(start+flank*.14f,tip,curve*.74f,.088f,warm,pulsing);
                    if(!spare)
                    {
                        for(int j=0;j<3;j++)
                        {
                            float k=(now-a.Start-j*2)/12f;
                            if(k<=0 || k>=1)continue;
                            var hinge=start.Lerp(end,.24f+j*.18f)+curve*(.42f+.86f*k);
                            ink.Stroke(hinge,hinge-Axis(d)*.69f+flank*(.22f*k),loft*.083f,.26f,
                                j==1?warm:dye,Sin(PI*k),Nib.Feather);
                        }
                    }
                }
            }
        }
        foreach(var s in sim.Shots)
        {
            if(sim.At(s.Owner)?.Kind!=Kind.Liora || V.DistanceSquared(me.At,s.At)>27*27)continue;
            var u=sim.Actors[s.Owner];
            WindArrow(s,now,sim.Enemies(me,u),low || crowd && u!=me);
        }
        WindFields(game,low,crowd);
        WindBursts(game,low,crowd);
    }
void WindArrow(Shot s,int now,bool foe,bool low)
    {
        bool huge=s.Kind==ShotKind.Longshot;
        bool pin=s.Kind==ShotKind.Pierce;
        bool dart=s.Kind is ShotKind.Basic or ShotKind.Needle or ShotKind.Fan;
        bool punch=s.Kind==ShotKind.Retreat;
        int age=now-s.Start;
        var d=Battle.Normal(s.Velocity,V.UnitX);
        var dir=Axis(d);var side=Axis(Battle.Side(d));
        var end=Clearing.Ground(s.At,1.26f);
        var dye=foe?emberWing:pin?coin:s.Kind==ShotKind.Needle?sea:jade;
        var trim=foe?evening:pin?jade:coin;
        float gain=huge?2.16f:pin?1.27f:punch?1.42f:dart?.64f:1;
        float length=Min(huge?6.96f:pin?4.7f:dart?1.86f:3.09f,1.08f+(age+1)*s.Velocity.Length());
        var tail=end-dir*length;
        if(!low || huge)ink.Stroke(tail,end,default,.77f*gain,dye,.47f,Nib.Mist);
        ink.Stroke(tail,end,default,.32f*gain,dye,.98f);
        ink.Stroke(end-dir*1.12f,end,default,.084f*gain,sun,1,Nib.String);
        ink.Stroke(end-dir*(.44f*gain),end+dir*.06f,default,(punch?.52f:.39f)*gain,trim,1,Nib.Head);
        if(huge)
        {
            Wings(end-dir*.72f,d,.69f,.59f,Sin(age*.57f)*.83f,.93f,foe,low);
            if(!low)for(int j=0;j<3;j++)
            {
                float q=(j*.333f+age*.102f)%1;
                Vector3 p=end-dir*(1+4*q);
                ink.Arc(p,.2f+.64f*q,.83f,Atan2(d.Y,d.X)+1.2f,3.98f,.062f,dye,.78f*(1-q));
            }
        }
        if(low && !pin && !huge)return;
        for(int i=0;i<2;i++)
        {
            float angle=(age*.48f+i*PI);
            var tilt=side*Cos(angle)+loft*Sin(angle);
            ink.Stroke(end-dir*1.04f+tilt*(.22f*gain),end-dir*.65f,default,.17f*gain,i==0?dye:trim,1,Nib.Feather);
            if(!dart)
            {
                var off=(loft*Cos(angle)-side*Sin(angle))*.25f*gain;
                ink.Stroke(tail-off,end,tilt*(.24f*gain),.083f*gain,i==0?dye:trim,.94f);
            }
        }
    }

    void WindFields(Playfield game,bool low,bool crowd)
    {
        var sim=game.Sim;int now=sim.Now;var me=game.Hero;
        foreach(var f in sim.Fields)
        {
            if(f.End<=now || V.DistanceSquared(f.A,me.At)>26*26 || sim.At(f.Owner)?.Kind!=Kind.Liora)continue;
            var u=sim.Actors[f.Owner];
            bool foe=sim.Enemies(me,u);
            bool spare=low || crowd && u!=me;
            var dye=foe?emberWing:jade;var warm=foe?evening:coin;
            int age=now-f.Born;
            float fade=Mathf.SmoothStep(0,13,f.End-now);
            var p=Clearing.Ground(f.A,.106f);
            switch(f.Kind)
            {
                case FieldKind.Tripwire:
                case FieldKind.Trap:
                {
                    bool pair=f.Kind==FieldKind.Tripwire;
                    float open=Mathf.SmoothStep(f.Born,f.Start,now);
                    int n=pair?2:spare?3:6;
                    if(pair)ink.Stroke(p,Clear(f.B),loft*.079f,.085f,warm,fade,Nib.String);
                    for(int i=0;i<n;i++)
                    {
                        float angle=i*Tau/n+PI*.173f;
                        Vector3 edge=new(Cos(angle),0,Sin(angle));
                        var seed=pair?i==0?p:Clear(f.B):p+edge*(f.Radius-.12f);
                        var tip=seed-edge*.24f+loft*(.19f+.24f*open);
                        ink.Stroke(seed,tip,edge*.12f,.25f,i%2==0?warm:dye,fade,Nib.Feather);
                        if(!spare && !pair)
                            ink.Arc(p,f.Radius-.099f,.074f,angle+.04f,.971f,.076f,dye,fade,Nib.String,2);
                    }
                    break;
                }
                case FieldKind.Footprints when f.Power>0:
                {
                    V d=Battle.Normal(f.B-f.A,u.Face);
                    var center=Clearing.Ground(Battle.LurePoint(f,now),1.04f+.21f*Sin(age*.18f));
                    float k=.45f*Mathf.SmoothStep(0,8,age)*fade;
                    Wings(center,d,k,.68f,Sin(age*.41f),.95f,foe,spare);
                    ink.Stroke(center-Axis(d)*.39f,center+Axis(d)*.47f,loft*.083f,.38f*fade,dye,1,Nib.Blade);
                    for(int i=-1;i<=1;i+=2)
                    {
                        var tail=Battle.Rotate(-d,.31f*i);
                        ink.Stroke(center,center+Axis(tail)*1.23f-loft*.32f,
                            loft*(.29f*Sin(age*.18f)),.137f*i,warm,fade,Nib.Feather);
                    }
                    break;
                }
                case FieldKind.Sightline:
                {
                    if(foe)break;
                    var d=Battle.Normal(f.B-f.A,u.Face);
                    Vector3 side=Axis(Battle.Side(d));
                    ink.Stroke(p,p+loft*1.5f,default,.092f,coin,fade,Nib.String);
                    for(int i=0;i<(spare?2:5);i++)
                    {
                        var flag=p+loft*(1.55f-.12f*i);
                        var bend=side*(.139f*Cos(age*.234f-i*.54f))+.11f*loft;
                        ink.Stroke(flag,flag+Axis(d)*(1.08f+.16f*Sin(i+age*.077f)),bend,.215f,
                            i%2==0?dye:warm,fade,Nib.Feather);
                    }
                    if(!spare)for(int j=0;j<8;j++)
                    {
                        float k=(age/89f+j*.613f)%1;
                        var pos=p.Lerp(Clear(f.B),k)+loft*(.25f+.18f*Cos(age*.127f+j*3))
                            +side*(.8f*Sin(j*2.39f+age*.049f));
                        ink.Stroke(pos-Axis(d)*(1.4f*k),pos,side*.08f,.138f,j%3==0?coin:dye,fade*Sin(PI*k));
                    }
                    break;
                }
            }
        }
        static Vector3 Clear(V at)=>Clearing.Ground(at,.102f);
    }

    void WindBursts(Playfield game,bool low,bool crowd)
    {
        var sim=game.Sim;var me=game.Hero;
        foreach(var f in game.Feedback)
        {
            int age=sim.Now-f.Tick;
            if(age<0 || age>41 || V.DistanceSquared(f.At,me.At)>26*26 ||
                sim.At(f.Actor) is not {Kind:Kind.Liora} u)continue;
            bool spare=low || crowd && u!=me && f.Target!=me.Id;
            bool foe=sim.Enemies(me,u);
            var dye=foe?emberWing:jade;var warm=foe?evening:coin;
            var at=Clearing.Ground(f.At,.098f);
            if(f.Spark==Spark.Burst && f.Slot==Slot.W && age<=27)
            {
                float t=age/27f;
                float high=1-Pow(1-t,3);
                float close=1-.71f*Mathf.SmoothStep(.07f,.47f,t);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float rot=t*1.72f+sign*PI*.5f;
                    ink.Arc(at+loft*high,1.26f*close,high*.44f,rot,PI,.126f,
                        sign==1?warm:dye,1-t*t,Nib.String,spare?3:6);
                    if(!spare)
                    {
                        var spike=Axis(Battle.Rotate(V.UnitX,rot));
                        var head=at+spike*.27f+loft*1.62f*high;
                        ink.Stroke(at-spike,head,Axis(Battle.Rotate(V.UnitX,rot+1.6f))*.71f,.4f,dye,1-t,Nib.Feather);
                    }
                }
            }
            if(f.Spark==Spark.Cast && f.Slot is Slot.Q or Slot.R && age<=14)
            {
                bool major=f.Slot==Slot.R;
                var d=Axis(f.Direction);
                var off=Axis(Battle.Side(f.Direction));
                var p=at+loft*1.16f;
                float q=age/14f,k=1-Pow(1-q,3);
                float size=major?1.18f:f.Amount>150?.83f:.52f;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var r=off*sign;
                    ink.Stroke(p-d*(.24f+.46f*k)+r*size*k,p+1.36f*d,r*(size*.42f),.184f*size,
                        f.Amount>=150?warm:dye,1-q);
                    ink.Stroke(p+d*.94f,p-d*k+r*(.61f+.39f*k)*size,loft*(.41f*sign),.42f*size,dye,1-q,Nib.Feather);
                }
            }
            bool cross=f.Spark==Spark.Crosscut;
            bool finisher=f.Spark==Spark.Contact && f.Slot==Slot.R;
            if(!cross && !finisher)continue;
            var center=at+loft*1.17f;
            float size2=finisher?1.62f:1;
            float prog=age/(finisher?41f:32f);
            if(prog>=1)continue;
            float bloom=1-Pow(1-prog,4);
            var light=foe?evening:sun;
            var inner=1-Mathf.SmoothStep(.14f,.57f,prog);
            if(finisher)
            {
                V force=Battle.Normal(f.Direction,u.Face);
                var dir=Axis(force);var flank=Axis(Battle.Side(force));
                float crest=1-Mathf.SmoothStep(.15f,.84f,prog);
                var wave=center+dir*(.47f*bloom);
                ink.Stroke(wave-dir*1.04f,wave+dir*(.56f+1.66f*bloom),loft*.16f,.89f,light,inner,Nib.Blade);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var outside=flank*sign;
                    int count=spare?3:7;
                    for(int i=0;i<count;i++)
                    {
                        float s=i/(count-1f);
                        var toward=wave+outside*(.23f+.71f*s)*bloom;
                        var end=toward+(outside*(1.36f-s*.87f)+dir*(s*1.97f-.21f)+loft*(.31f+.46f*s))
                            *(.21f+1.12f*bloom);
                        ink.Put(Nib.Feather,toward,end,-dir*.16f+loft*.16f,
                            (dir*(1-s)+outside*s+loft*.33f)*.41f,i==0 || i==count-1?warm:dye,crest);
                    }
                }
            }
            if(cross)for(int j=0;j<2;j++)
            {
                float q=(j==0?1:-1)*.84f;
                var axis=new Vector3(Cos(q),Sin(q)*.77f,-Sin(q)*.67f);
                var perp=new Vector3(-Sin(q),Cos(q)*.77f,-Cos(q)*.67f);
                float length=size2*(.68f+1.16f*bloom);
                var top=center+axis*length;
                var foot=center-axis*(length*(1-bloom*.61f));
                var b=perp*(-.11f*length);
                var tint=j==0?warm:dye;
                if(!spare)ink.Stroke(foot,top,b,1.1f*size2,tint,inner*.61f,Nib.Mist);
                ink.Stroke(foot,top,b,.372f*size2,tint,inner,Nib.Blade);
                ink.Stroke(foot,top,b,.093f,light,inner);
            }
            if(spare)continue;
            float radius=size2*(.37f+1.42f*bloom);
            for(int j=0;j<3;j++)
            {
                float from=j*Tau/3+prog*1.46f;
                ink.Arc(at,radius,.16f,from,1.77f,.098f,light,1-Mathf.SmoothStep(.1f,.72f,prog),Nib.String,4);
            }
            for(int i=0;i<(finisher?16:9);i++)
            {
                float seed=i*2.39f+.18f*f.Tick;
                var plume=new Vector3(Cos(seed),.29f+.64f*Sin(seed*2.3f),Sin(seed));
                float spin=seed+3.1f*prog;
                var flutter=new Vector3(Cos(spin),Sin(spin)*.72f,-Cos(spin));
                var loc=center+plume*(size2*(.21f+1.35f*bloom)*(1+.37f*Sin(seed*13)))
                    +loft*(prog*(3.92f-4.92f*prog));
                ink.Stroke(loc,loc+flutter*(size2*(.44f+.32f*Cos(seed*3))),loft*.091f,.213f*size2,
                    i%3==0?warm:dye,1-prog*prog,Nib.Feather);
            }
        }
    }
}
