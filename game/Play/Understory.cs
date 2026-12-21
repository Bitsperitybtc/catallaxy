using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    static readonly Color resin=new("f48d24"),waxy=new("ffdf56"),buff=new("fbe7b4"),
        slip=new("59f4f3"),lakeBlue=new("4995db"),shellGlaze=new("efefdb"),shardRed=new("ef673a");
    static float Dust(int i)=>.5f+.5f*Cos(13.13f*i+.437f*i*i);
    void Understory(Playfield viewer)
    {
        bool simple=viewer.Config.Reduced;
        foreach(var u in viewer.Sim.Actors)
        {
            if(!u.Alive || !ValeHunts.Local(u.Kind) || !viewer.Figures.TryGetValue(u.Id,out var model) ||
               !model.Parent.Visible || V.DistanceSquared(viewer.Hero.At,u.At)>31*31)continue;
            var a=u.Action;
            if(a.Ready || a.Landed)continue;
            float f=Math.Clamp((viewer.Time-a.Start)/(float)Max(1,a.Impact-a.Start),0,1);
            if(u.Kind==Kind.Heron)
            {
                var target=Axis(a.Goal,.056f);
                var light=model.Lure;
                float r=Species.Get(u.Kind).Area;
                float wiggle=.086f*Cos(viewer.Time*.27f);
                int n=ValeHunts.Echo(u)?2:1;
                for(int l=0;l<n;l++)
                {
                    var q=target+Axis(Battle.Side(a.Direction))*((l-(n-1)*.5f)*.41f);
                    ink.Stroke(q,q+Vector3.Up*(.27f+.39f*f),Vector3.Zero,.238f+.43f*f,waxy,.816f,Nib.Glint);
                    ink.Stroke(q-Vector3.Right*.541f,q+Vector3.Right*.541f,Vector3.Zero,.918f,resin,.211f+f*.22f,Nib.Mist);
                }
                ink.Arc(target,r*(1-f),.083f,wiggle,Tau,.101f,shellGlaze,.61f,Nib.String,7);
                if(!simple)ink.Stroke(light,target,Vector3.Up*.341f,.067f,buff,.349f*f,Nib.String);
            }
            if(u.Kind==Kind.Crab)
            {
                for(int s=-1;s<2;s+=2)
                {
                    var q=Axis(ValeHunts.Claw(a,s,false),.088f);
                    var to=Axis(ValeHunts.Claw(a,s,true),.088f);
                    var p=q.Lerp(to,Pow(f,3));
                    ink.Stroke(q,p,Vector3.Up*(1-f)*.374f,.361f,shellGlaze,.39f*f,Nib.Mist);
                    var wing=Axis(Battle.Side(a.Direction))*.434f;
                    ink.Stroke(p-wing,p+wing,Axis(a.Direction)*.247f,.131f,slip,f);
                }
            }
            if(u.Kind==Kind.Boar)Sod(u,viewer.Time,simple);
            if(u.Kind==Kind.Bumble)
            {
                for(int s=-1;s<2;s+=2)
                {
                    var q=Axis(u.At-u.Face*.277f+Battle.Side(u.Face)*(.564f*s),.819f+.4f*f);
                    for(int i=0;i<(simple?4:12);i++)
                    {
                        float r=viewer.Time*.064f+i*2.39f,spread=.58f+.031f*i-f*.3f;
                        var p=q+new Vector3(Cos(r),.831f*Cos(2*r-.68f),Sin(r))*spread;
                        var t=p+new Vector3(-Sin(r),.061f,Cos(r))*.157f;
                        ink.Stroke(p,t,Vector3.Zero,.043f+.134f*f,i%3==0?buff:waxy,.73f*f+.08f,Nib.Glint);
                    }
                }
            }
        }
        foreach(var flash in viewer.Feedback)
        {
            if(flash.Spark!=Spark.Burst || viewer.Sim.At(flash.Actor) is not {} u || !ValeHunts.Local(u.Kind) ||
               !viewer.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible ||
               V.DistanceSquared(flash.At,viewer.Hero.At)>30*30)continue;
            int age=viewer.Time-flash.Tick;
            if(age<0 || age>35)continue;
            if(u.Kind==Kind.Boar)
            {
                float t=age/36f;
                var p=Axis(flash.At,.11f);
                for(int l=0;l<(simple?5:21);l++)
                {
                    var r=Axis(Battle.Rotate(flash.Direction,Sin(13.71f*l)*2.34f));
                    var at=p+r*(.66f+(1.057f+Dust(l))*Sqrt(t))+Vector3.Up*Sin(PI*t)*Dust(l+4);
                    ink.Stroke(at-.317f*r,at,Vector3.Up*.214f,.181f,l%3==0?buff:resin,1-t,Nib.Feather);
                }
            }
            if(u.Kind==Kind.Heron)ReedSplash(flash,model.Bill,age,simple);
            if(u.Kind==Kind.Crab && u.Action.Step==ActionStep.Swat)CrockeryCrush(u.Action,age,simple);
            if(u.Kind==Kind.Bumble)PollenBloom(flash,age,simple);
        }
    }

    void ReedSplash(Flash flash,Vector3 tip,int age,bool reduced)
    {
        float off=1-age/36f;
        float burst=1-Pow(1-Min(1,(age+2)/11f),3);
        float target=Species.Get(Kind.Heron).Area;
        var q=Axis(flash.At,.059f);
        if(age<9)
        {
            float t=1-age/9f;
            ink.Stroke(q,tip,Vector3.Up*.213f,.314f,resin,t,Nib.Blade);
            ink.Stroke(q,tip,Vector3.Up*.213f,.068f,buff,t,Nib.String);
        }
        ink.Arc(q,target*burst,.144f*off*off,0,Tau,.21f,slip,off,Nib.Silk,7);
        ink.Arc(q,target*(1+.472f*(1-off)),.014f,0,Tau,.082f,shellGlaze,off*off,Nib.String,8);
        for(int j=0;j<(reduced?8:38);j++)
        {
            var r=Axis(Battle.Rotate(flash.Direction,j*2.39996f));
            var h=Vector3.Up*Sin(PI*off)*Dust(j)*1.362f;
            var at=q+r*burst*(.41f+1.27f*Dust(j+7))+h;
            ink.Stroke(at-h*.271f-r*.194f,at,Vector3.Up*.048f,.114f+.061f*Dust(j),j%4==0?waxy:slip,off,Nib.Glint);
        }
    }

    void CrockeryCrush(ActionState a,int age,bool reduced)
    {
        float fade=1-age/36f;
        float t=1-Pow(1-Min(1,(age+1)/13f),3);
        var side=Axis(Battle.Side(a.Direction));
        var dir=Axis(a.Direction);
        for(int s=-1;s<2;s+=2)
        {
            var q=Axis(ValeHunts.Claw(a,s,false),.091f);
            var p=Axis(ValeHunts.Claw(a,s,true),.142f);
            for(int i=-1;i<=1;i+=2)
            {
                var off=side*i*(.91f-.78f*t);
                var arc=Vector3.Up*(.141f+.524f*t)+off*.46f;
                ink.Stroke(q+off,p+off,arc,.652f,lakeBlue,fade*fade,Nib.Blade);
                ink.Stroke(q+off,p+off,arc,.11f,shellGlaze,fade*fade,Nib.String);
            }
            for(int j=0;j<(reduced?5:28);j++)
            {
                float seed=Dust(j+8);
                var v=Vector3.Up*(seed*1.173f+.341f);
                var pos=q.Lerp(p,Dust(j+148));
                var splinter=pos+v*Sin(PI*fade)+side*((1-fade)*Cos(1.64f*j)*1.64f);
                var spin=side*Cos(j+.314f*age)+dir*Sin(j+.314f*age);
                ink.Stroke(splinter,splinter+spin*(.203f+seed*.214f),v*.083f,.183f+.059f*seed,
                    j%3==0?lakeBlue:shellGlaze,fade,Nib.Quartz);
            }
        }
    }

    void Sod(Unit u,int time,bool simple)
    {
        var a=u.Action;
        int left=a.Impact-time;
        float step=ValeHunts.Step(a,time);
        var behind=Axis(-u.Face);
        var offset=Axis(Battle.Side(u.Face))*(a.Charge<0?.39f:-.39f);
        var baseAt=Axis(u.At,.073f);
        for(int i=0;i<(simple?5:19);i++)
        {
            float t=1-(left*.061f+i*.619f)%1;
            var at=baseAt+offset*(.24f+Dust(i)*1.33f)+Vector3.Up*.14f;
            if(step>0)at=Axis(ValeHunts.Bend(a,Max(.0f,step-t*.52f)),.183f)+offset*Cos(i*2.7f);
            var p=at+behind*(t*1.41f-.331f)+Vector3.Up*Sin(PI*t)*Dust(i+73)*.51f;
            ink.Stroke(p,p+behind*.694f,Vector3.Up*.189f,.923f,buff,.281f*(1-t),Nib.Mist);
            if(i%2==0)ink.Stroke(p,p+behind*.239f,Vector3.Up*.141f,.107f,bronzeEdge,.86f*(1-t),Nib.Petal);
        }
    }

    void PollenBloom(Flash flash,int age,bool reduced)
    {
        var species=Species.Get(Kind.Bumble);
        var d=flash.Direction;
        V origin=flash.At-d*species.Reach;
        float heading=Atan2(d.Y,d.X);
        float t=age/36f;
        float f=1-Pow(1-Min(1,(age+2)/12f),2);
        float tail=1-Pow(1-Min(1,age/19f),2);
        float density=reduced?.57f:1;
        float off=1-t;
        var center=Axis(origin,.239f+.293f*Sin(t*PI));
        ink.Arc(center,f*species.Reach,.279f,heading-species.Area,species.Area*2,.193f,waxy,
            (1-tail)*density,Nib.Silk,6);
        for(int i=0;i<(reduced?5:13);i++)
        {
            float angle=species.Area*(i/(reduced?2f:6f)-1);
            var ray=Axis(Battle.Rotate(d,angle));
            var p=Axis(origin,1.376f);
            var tip=center+ray*species.Reach;
            var a=p.Lerp(tip,tail*.99f);
            var b=p.Lerp(tip,f);
            var bend=Axis(Battle.Rotate(d,angle*2),.73f)*(f-tail);
            ink.Stroke(a,b,bend,.88f+i%3*.411f,resin,.417f*(1-tail)*density,Nib.Mist);
            if(i%2==0)ink.Stroke(a,b,bend,.172f,waxy,.781f*(1-tail)*density,Nib.String);
        }
        for(int i=0;i<(reduced?17:96);i++)
        {
            float seed=Dust(i);
            float a=species.Area*Sin(i*13.873f);
            var ray=Axis(Battle.Rotate(d,a));
            float length=species.Reach*(.23f+.77f*Dust(113+i));
            float z=1-Pow(1-Min(1,t*(1.121f+2.42f*seed)),3);
            var p=Axis(origin,Max(.079f,.666f+(1-z)*.47f+seed*Sin(6.7f*t+seed)*off-.64f*t));
            var end=p+ray*z*length;
            float size=.091f+.137f*Dust(207+i);
            var left=ray*(size*1.14f+length*.117f*(1-z));
            var tint=i%5==1?buff:i%2==0?resin:waxy;
            ink.Stroke(end-left,end,Vector3.Up*size*.244f,size,tint,off*density,i%3==0?Nib.Petal:Nib.Glint);
        }
    }
}
