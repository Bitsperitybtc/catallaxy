using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    void RisingStone(Field f,Unit owner,int now,bool foe,bool low,bool echo)
    {
        float age=Mathf.SmoothStep(0,8,now-f.Born);
        float end=Mathf.SmoothStep(0,24,f.End-now);
        float time=(now-f.Born)*.04f;
        var a=owner.Action;
        bool reserved=a is {Slot:Slot.R,Step:ActionStep.First,Landed:false,Charge:>0} &&
            (f.A==a.Origin || a.Charge==2 && f.A==a.Goal);
        float cast=reserved?Mathf.Clamp((now-a.Start)/(float)Max(1,a.Impact-a.Start),0,1):0;
        float fall=owner.Build.A==4?1:1-Mathf.SmoothStep(.77f,1,cast);
        float lift=Mathf.SmoothStep(.087f,.78f,cast)*fall;
        var point=reserved && owner.Build.A==4?V.Lerp(f.A,(a.Origin+a.Goal)*.5f,.77f*lift):f.A;
        float y=age*((.87f+.099f*Sin(time))*fall+(owner.Build.A==4?5.25f:3.21f)*lift);
        var dye=foe?roseFire:echo?electrum:glacier;
        var foot=Clearing.Ground(f.A,.106f);
        var head=Clearing.Ground(point,y);
        Gem(point,y,Max(.07f,end*age)*(.79f+.46f*lift),time+cast*3);
        float fade=end*(1-.86f*lift);
        Dial(foot,glassRight,Vector3.Back,f.Radius*1.08f,time*.28f,dye,.76f*fade);
        if(!low || reserved)
        {
            ink.Stroke(foot,head,Vector3.Zero,.106f,dye,.78f);
            float strength=age*(echo?1:.76f);
            Glint(head,.97f*strength,dye,.76f*strength);
            var tilt=new Vector3(0,.29f*Sin(time),1);
            Orbit(head,glassRight*.61f,tilt*.61f,time,1.63f*PI,.066f,foe?evening:electrum,.92f*age);
            for(int i=0;i<3;i++)
            {
                float q=i*Tau/3+time*1.67f;
                var p=point+new V(Cos(q),Sin(q))*(.62f+lift*.43f);
                Chip(Clearing.Ground(p,y*.76f+Sin(q)*.21f),-q,Sin(q)*.64f,.18f+lift*.27f);
            }
        }
        // A narrow exterior band marks the slow only when the talent is learned.
        if(owner.Build.B>0)
            ink.Arc(foot,f.Radius,0,0,Tau,.059f,dye,fade*.76f,Nib.String,7);
    }

    void ThreadArt(Field f,int now,bool foe,bool low)
    {
        var dye=foe?roseFire:glacier;
        bool wave=f.Kind==FieldKind.Surge;
        int age=now-f.Born;
        float span=Max(.001f,V.Distance(f.A,f.B));
        if(span<.19f)return;
        float fade=f.Flipped?1:Mathf.SmoothStep(0,wave?5:13,f.End-now);
        float height=wave?.7f:.32f;
        var front=Clearing.Ground(f.A,height);var back=Clearing.Ground(f.B,height);
        var along=Battle.Normal(f.B-f.A,V.UnitX);
        float vibrate=(1-Mathf.SmoothStep(0,18,age));
        if(!wave && !foe)fade*=.57f+.43f*vibrate;
        ink.Stroke(front,back,loft*.263f,.235f,dye,.89f*fade,Nib.String);
        if(wave)
        {
            var move=Axis(Battle.Normal(f.Move,V.UnitY));var ray=Axis(along);
            int steps=low?3:Math.Clamp((int)(span*1.28f),6,15);
            for(int i=0;i<steps;i++)
            {
                float weight=Sin(PI*(i+.43f)/steps);
                var heel=front.Lerp(back,i/(steps-1f));
                var crest=heel+move*.12f+loft*(.49f+.97f*weight+.24f*Sin(age*.42f+i));
                ink.Stroke(heel-loft*.52f-move*1.61f,crest,loft*.51f+move*.32f,.89f,foe?redIce:depthBlue,.82f*fade);
                ink.Stroke(crest,heel+move*1.21f,-move*.08f+loft*.35f,.48f,dye,fade);
                if(!low)ink.Stroke(heel-loft*.52f,crest+ray*.17f,default,.31f,dye,.84f*fade,Nib.Quartz);
            }
            return;
        }
        if(low)return;
        var off=Axis(Battle.Side(along));
        ink.Stroke(front,back,loft*.27f+off*Sin(age*.31f)*.18f,.76f+vibrate*.86f,
            foe?redIce:indigo,fade*(.41f+vibrate*.55f),Nib.StringVibration);
        int n=Math.Clamp((int)span/3,1,5);
        for(int i=0;i<n;i++)
        {
            float q=(i+age%64/64f)/n;
            var at=front.Lerp(back,q)+loft*(.29f*4*q*(1-q));
            ink.Stroke(at-loft*.21f,at+loft*.22f,default,.157f,electrum,fade,Nib.Quartz);
            Glint(at,.51f,dye,.72f*fade);
        }
    }

    void FacetedDome(Field f,Unit owner,int now,bool foe,bool low)
    {
        float age=now-f.Born;
        var dye=foe?roseFire:jade;
        var accent=foe?redIce:depthBlue;
        var a=owner.Action;
        bool collapse=a is {Slot:Slot.R,Step:ActionStep.Follow};
        float q=collapse?Mathf.SmoothStep(0,22,now-a.Start):0;
        float fade=Mathf.SmoothStep(0,8,f.End-now);
        float lift=Mathf.SmoothStep(0,15,age)*(1-q*.84f);
        var foot=Clearing.Ground(f.A,.14f);
        var top=foot+loft*(lift*3.47f);
        var jewel=foot+loft*(.92f+q*.48f);
        Gem(f.A,1.06f+q*.48f,1.23f-q*.59f,age*.07f+q*4);
        Dial(top,Vector3.Right,Vector3.Back,1.8f-q*.66f,age*.02f,dye,fade*.85f);
        Glint(jewel,1.56f,dye,.9f);
        Orbit(jewel,glassRight*1.016f,glassUp*1.013f,age*.035f,Tau*f.Health/Battle.DomeHealth,.165f,electrum,fade);
        int n=low?4:8;
        for(int i=0;i<n;i++)
        {
            var at=foot+Axis(Battle.Rotate(V.UnitX,i*Tau/n))*f.Radius;
            var next=foot+Axis(Battle.Rotate(V.UnitX,(i+1)*Tau/n))*f.Radius;
            var bend=loft*(1.15f*lift)+(at-foot)*.224f;
            ink.Stroke(at,top,bend,.136f,dye,fade*.76f);
            ink.Stroke(at,next,loft*(1.67f*lift),.195f,dye,fade*.79f);
            if(!low)
            {
                ink.Stroke(at,top,bend,.81f,accent,fade*.27f,Nib.Mist);
                float load=1-f.Health/(float)Battle.DomeHealth;
                if(i%2==0 || load>.46f)ink.Stroke(at,jewel,loft*.6f,.68f,dye,fade*(.23f+load*.44f),Nib.StringVibration);
            }
        }
    }
}
