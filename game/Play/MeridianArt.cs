using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;

// Iven's brass astrolabe projects the same dial on three planes. The mark
// below the feet is the hit area. Suspended rings only describe the motion.
internal sealed partial class SpellArt
{
    static readonly Color glacier=new("23d6ff"),depthBlue=new("3350ed"),indigo=new("8c5bff"),
        electrum=new("ffcf5c"),glaze=new("86ffff"),roseFire=new("ff5a37"),redIce=new("ed2d65");
    static readonly Vector3 glassRight=Vector3.Right;
    static Vector3 glassUp=>Playfield.GlassUp;

    void Glint(Vector3 at,float size,Color shade,float strength=1,float width=1.31f)
    {
        ink.Put(Nib.Glint,at-glassUp*size,at+glassUp*size,default,glassRight*(size*2*width),shade,strength);
    }
    void Dial(Vector3 center,Vector3 x,Vector3 y,float size,float spin,Color shade,float fade=1)
    {
        var line=(x*Cos(spin)+y*Sin(spin))*size;
        var radius=(y*Cos(spin)-x*Sin(spin))*size;
        ink.Put(Nib.Meridian,center-radius,center+radius,default,line*2,shade,fade);
    }
    void Orbit(Vector3 center,Vector3 x,Vector3 y,float angle,float span,float weight,Color shade,float fade,
        Nib brush=Nib.String,int steps=5)
    {
        Vector3 Spot(float phase)=>center+x*Cos(angle+span*phase)+y*Sin(angle+span*phase);
        for(int i=0;i<steps;i++)
        {
            var a=Spot(i/(float)steps);var b=Spot((i+1f)/steps);
            var mid=Spot((i+.5f)/steps);
            ink.Stroke(a,b,mid-(a+b)*.5f,weight,shade,fade,brush);
        }
    }

    void QuartzTrail(Puppet model,Unit u,int now,bool foe,bool low)
    {
        var body=model.Body!;
        var a=u.Action;
        int previous=-1,release=-1;
        var last=Vector3.Zero;var hold=Vector3.Zero;
        bool echo=a is {Slot:Slot.Q,Step:ActionStep.Follow};
        var dye=foe?roseFire:echo || u.TagEnd>now?electrum:glacier;
        foreach(var pose in model.Trail)
        {
            float t=(now-pose.Born)/8f;
            float phase=(1-Mathf.SmoothStep(0,low?.56f:.92f,t))*
                (1-Mathf.SmoothStep(2,6,Abs(pose.Born-pose.Contact)));
            if(release==pose.Contact && pose.Born-previous<4 && phase>.03f && pose.Tip.DistanceSquaredTo(last)>.0009f)
            {
                var old=last-hold;var ray=pose.Tip-pose.Grip;
                var middle=(old+ray)*.5f;
                var curve=middle.Normalized()*Max(0,(old.Length()+ray.Length())*.5f-middle.Length());
                ink.Stroke(last,pose.Tip,curve,.168f,dye,phase,Nib.String);
                if(!low)
                {
                    ink.Stroke(last-old*.16f,pose.Tip-ray*.16f,curve,.32f,foe?redIce:indigo,.37f*phase,Nib.Mist);
                    ink.Stroke(last+old*.14f,pose.Tip+ray*.14f,curve,.054f,electrum,.72f*phase,Nib.String);
                }
            }
            previous=pose.Born;release=pose.Contact;last=pose.Tip;hold=pose.Grip;
        }
        if(a.Ready && u.TagEnd<=now)return;
        float contact=a.Ready?0:1-Mathf.SmoothStep(0,8,Abs(a.Impact-now));
        if(contact>.04f || u.TagEnd>now)
            Glint(echo?body.Hand:body.Quartz,.54f+contact*.64f,dye,.46f+contact*.45f);
        if(u.TagEnd>now)
        {
            for(int i=-1;i<=1;i++)
            {
                float phase=now*.078f+i*Tau/3;
                var p=body.Quartz+new Vector3(Cos(phase)*.71f,Sin(phase)*.43f,.27f*Cos(phase));
                ink.Stroke(p-loft*.1f,p+loft*.2f,default,.14f,electrum,.91f,Nib.Quartz);
            }
        }
        if(a.Ready || a.Landed || a.Impact<=now || a.Slot is Slot.Basic or Slot.Dodge)return;
        float q=(now-a.Start)/(float)Max(1,a.Impact-a.Start);
        bool big=a.Slot==Slot.R,spin=a.Step==ActionStep.Follow;
        int tech=u.Build.Technique(a.Slot);
        if(a.Slot==Slot.E || tech==1 || big)
        {
            int n=tech==1?1:2;
            for(int j=0;j<n;j++)
            {
                var target=Clearing.Ground(tech==1 || j==1?a.Goal:a.Origin,.4f);
                if(j==1 && a.Goal==a.Origin)continue;
                var start=j==0?body.Quartz:body.Hand;
                float reach=Mathf.SmoothStep(0,.7f,q);
                var bend=loft*(big?1.64f:.81f)*Sin(PI*q);
                ink.Stroke(start,start.Lerp(target,reach),bend,.115f,j==0?dye:foe?roseFire:indigo,.7f);
                if(!low)ink.Stroke(start,start.Lerp(target,reach),bend+Vector3.Right*Sin(q*11)*.19f,.048f,electrum,.76f);
            }
        }
        if(a.Slot==Slot.W)
        {
            var floor=Clearing.Ground(a.Goal,.122f);
            var at=floor+loft*(2.18f*(1-q*q));
            Dial(floor,glassRight,Vector3.Back,.51f+q*.96f,q*.73f,dye,.4f+.5f*q);
            ink.Stroke(at-loft*.53f,at+loft*.69f,default,.38f,dye,.96f,Nib.Quartz);
            Glint(at,.81f,dye);
            ink.Stroke(body.Quartz,at,loft*.73f,.125f,dye,.85f);
        }
        if(a.Slot==Slot.Q && spin)
        {
            var center=Clearing.Ground(a.Origin,1.14f);
            ink.Stroke(body.Hand,center,loft*.53f,.21f,dye,.91f);
            Glint(center,.41f+q*.71f,dye);
        }
        if(!big)return;
        var origin=Clearing.Ground(u.At,.13f);
        float lift=Min(1,q*3.1f);
        var tone=foe?redIce:u.Build.C==4?jade:indigo;
        Dial(origin,glassRight,Vector3.Back,lift*1.77f,q*-1.72f,tone,low?.45f:.91f);
        var soul=body.Quartz;
        if(!low && !spin)
        {
            Glint(soul,1.4f*lift,dye,.95f);
            Orbit(soul,Vector3.Right*.95f,loft*.71f+Vector3.Back*.34f,q*8,PI*1.66f,.077f,electrum,.83f);
            for(int i=0;i<4;i++)
            {
                float turn=q*6.28f+i*PI*.5f;
                var off=new Vector3(Cos(turn),0,Sin(turn))*(1.21f+lift*.16f);
                ink.Stroke(origin+off,soul,off.Cross(loft)*.79f+loft*.31f,.126f,i%2==0?dye:tone,.66f*lift);
            }
        }
        if(u.Build.B==4)
        {
            var dir=Axis(Battle.WaveDirection(a.Origin,a.Goal,a.Direction));
            for(int i=0;i<5;i++)
            {
                var at=Clearing.Ground(V.Lerp(a.Origin,a.Goal,.08f+i*.21f),.14f);
                ink.Stroke(at,at+dir*(1.93f+q*.78f),loft*.12f,.29f,dye,lift,Nib.Head);
            }
        }
        if(u.Build.C==4)return;
        var dest=Clearing.Ground((a.Origin+a.Goal)*.5f,.14f);
        float clench=Mathf.SmoothStep(.25f,.93f,q);
        if(u.Build.A==4)
        {
            var center=dest+loft*(1.14f+4.9f*clench);
            float size=clench*2.35f;
            Sky(center,size*2.25f,q,0,foe,low?.69f:.97f);
            Sky(dest,8.52f,q,1,foe,low?.41f:1);
            Dial(center,glassRight,glassUp,size,q*2.69f,dye,.82f);
            if(!low)
            {
                Orbit(center,glassRight*size,Vector3.Back*size,q*-4.4f,1.73f*PI,.103f,electrum,clench);
                ink.Stroke(dest,center,default,.39f,dye,lift*.47f);
            }
            Glint(center,clench*2.26f,dye,.92f);
        }
    }
    void IceMissile(Playfield game,Shot s,int t,bool foe,bool low)
    {
        bool echo=s.Kind==ShotKind.EchoShard;
        bool small=s.Child || s.Kind==ShotKind.Basic;
        var shade=foe?roseFire:echo?electrum:glacier;
        var dark=foe?redIce:echo?glacier:indigo;
        var v=Battle.Normal(s.Velocity,V.UnitX);
        int age=t-s.Start;
        var front=Axis(v);var cross=Axis(Battle.Side(v));
        float unit=small?.62f:echo?1.07f:.97f;
        var p=Clearing.Ground(s.At,echo?1.13f:1.21f);
        var head=p+front*.43f*unit;
        float length=Min(2.91f,.93f+age*.42f)*unit;
        var tail=p-front*length;
        if(age<4 && !s.Child && !echo && game.Figures.TryGetValue(s.Owner,out var caster) && caster.Body is {} model)
        {
            var muzzle=s.Kind==ShotKind.Basic?model.Hand:model.Quartz;
            tail=muzzle.Lerp(tail,Mathf.SmoothStep(0,4,age));
        }
        ink.Stroke(tail,head,loft*.02f,.44f*unit,dark,.91f);
        ink.Stroke(p-front*(.99f*unit),head,default,.473f*unit,shade,1,Nib.Quartz);
        Glint(p,.79f*unit,shade,.84f);
        if(low)return;
        float q=t*.395f;
        for(int i=-1;i<=1;i+=2)
        {
            var off=(cross*Cos(q)+loft*Sin(q))*unit*i;
            ink.Stroke(tail+off*.45f,head,off*-.44f,.13f*unit,i==1?shade:dark,.9f);
            ink.Stroke(p-front*1.03f+off*.46f,p-front*.32f,default,.19f*unit,i==1?glaze:shade,.97f,Nib.Quartz);
        }
        if(!small)
        {
            var collar=p-front*.54f;
            Dial(collar,cross,loft,.51f,q,shade,.9f);
            ink.Stroke(tail,head,default,.81f,dark,.43f,Nib.Mist);
        }
    }
}
