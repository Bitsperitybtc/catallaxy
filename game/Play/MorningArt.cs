using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    // Each half opens from the back over two joints and sweeps down on the
    // chord. The primary feathers travel furthest and take longest to fold.
    void Fanfare(Vector3 root,V heading,float spread,float beat,float lift,Color shadow,Color edge,bool low)
    {
        if(spread<.02f)return;
        var front=Axis(heading);
        var across=Axis(Battle.Side(heading));
        var width=(glassRight*.87f+across*(across.X>=0?.46f:-.46f)).Normalized();
        var rear=(-front*.69f+Vector3.Forward*.79f).Normalized();
        int n=low?5:12;
        for(int s=-1;s<=1;s+=2)
        {
            var side=width*s;
            var at=root+side*.122f;
            var elbow=at+side*(.4f+.38f*spread)+loft*(.43f+lift*.43f-beat*.254f)+rear*.48f;
            var wrist=elbow+side*(.87f*spread)+loft*(.32f+lift*.63f-beat*.627f)+rear*.48f;
            var tip=wrist+(side*(1.56f+.85f*beat)+loft*(1.26f*lift-.47f*beat+.25f)+rear*.19f)*spread;
            for(int i=n-1;i>=0;i--)
            {
                float k=i/(float)(n-1);
                var palm=at.Lerp(elbow,Min(1,k*2.83f)).Lerp(wrist,Mathf.SmoothStep(.24f,1,k));
                float curl=Sin(k*PI);
                var near=at+side*.937f+rear*1.17f-loft*(.91f+.19f*beat);
                var far=near.Lerp(tip,k)+side*(.868f*curl)-loft*(.44f*curl);
                var acrossFeather=glassUp*(.31f+.46f*k)+side*(-.63f+.71f*k);
                var tail=palm.Lerp(far,spread);
                var flex=side*(.081f+.176f*k)-loft*(.13f-.31f*k)+rear*.23f;
                ink.Put(Nib.Pinion,palm,tail,flex,acrossFeather*(low?1.53f:1.04f),i%3==0?edge:shadow,.93f*spread);
                if(!low && i%2==1)
                {
                    var pearlTip=palm.Lerp(tail,.735f)+loft*.37f;
                    ink.Put(Nib.Petal,palm+loft*.106f,pearlTip,flex*.67f,acrossFeather*.69f,edge,.91f*spread);
                }
            }
            ink.Stroke(at,wrist,loft*.046f,.28f,edge,spread);
            ink.Stroke(wrist,tip,loft*.217f,.203f,edge,spread);
            if(!low)Glint(wrist,.517f+beat*.74f,edge,spread);
        }
    }

    void Ascend(Unit u,int now,bool foe,bool low)
    {
        var a=u.Action;
        int age=now-a.Start,until=a.End-now;
        bool sacred=u.Build.A==4,quiet=u.Build.B==4,moving=u.Build.C==4;
        float reach=moving?3.12f:4.78f;
        int next=Battle.NextPulse(u,now);
        int period=Battle.ChorusInterval(u);
        int dt=now-a.Impact;
        float release=dt>=0?1-Mathf.SmoothStep(0,16,dt%period):0;
        float prepare=next==0?0:1-Mathf.SmoothStep(0,25,next-now);
        float attention=(u.StrongBeat>0 && Abs(u.StrongBeat-now)<26)?1:.49f;
        float spread=Mathf.SmoothStep(5,sacred?39:25,age)*Mathf.SmoothStep(0,17,until);
        float bright=spread*Min(1,.64f+.37f*prepare+.57f*release);
        var glow=foe?roseFire:quiet?iris:sacred?honey:lagoon;
        var shade=foe?garnet:quiet?azalea:coral;
        var speaker=Clearing.Ground(u.At,1.58f+(sacred?.95f:moving?.23f:.41f)*spread-.52f*release);
        var center=Clearing.Ground(moving?u.At:a.Goal,.129f);
        var halo=speaker+loft*1.84f+Vector3.Forward*.41f;
        float clock=age*.017f;
        float height=.62f+.42f*prepare+.043f*Cos(clock*8);
        Fanfare(speaker,a.Direction,spread,release,height,shade,glow,low);
        Window(halo,glassRight,glassUp,(.69f+.556f*spread+.376f*prepare)*spread,-clock,glow,bright);
        if(!low)
        {
            Orbit(halo,glassRight,glassUp,clock,5.94f,.077f,glow,bright,Nib.String,9);
            Glint(halo,.78f+.31f*prepare,glow,bright);
            for(int i=0;i<6;i++)
            {
                var ray=glassRight*Cos(PI*i/3+clock)+glassUp*Sin(PI*i/3+clock);
                ink.Stroke(halo+ray*1.13f,halo+ray*(1.52f+.417f*prepare),default,.121f,glow,bright,Nib.Blade);
            }
        }
        // The tall pipes are at the far wall of the circle. Near-side
        // details stay below the knees and never obscure another avatar.
        float span=reach*(.869f+.077f*prepare);
        Window(center,glassRight,Vector3.Back,span,-clock*.366f,glow,bright*.65f);
        int bars=low?6:15;
        for(int i=0;i<bars;i++)
        {
            float k=i/(float)(bars-1);
            var axis=Compass(PI*(1.05f+.9f*k));
            var basePos=center+axis*reach*.928f;
            float top=1.94f+2.38f*Sin(PI*k)+1.62f*Pow(.5f+.5f*Cos(k*PI*6+clock*3),2);
            var peak=basePos+loft*top*spread*(.64f+.31f*prepare+release*.447f);
            ink.Put(Nib.Organ,basePos,peak,default,axis.Cross(loft)*(.531f+release*.44f),glow,bright*.93f);
            if(low)continue;
            ink.Stroke(basePos,basePos.Lerp(peak,.74f),default,.09f,glow,bright*(.51f+.49f*release),Nib.Silk);
            var topPoint=basePos.Lerp(peak,.69f);
            ink.Stroke(topPoint,topPoint+loft*.44f,default,.225f,i%2==0?glow:shade,bright,Nib.Quartz);
        }
        if(next>0 && !low)
        {
            int length=next==a.Impact?a.Impact-a.Start:period;
            float inTime=1-(next-now)/(float)length;
            for(int i=0;i<3;i++)
            {
                float phase=clock*.6f+Tau*i/3;
                ink.Arc(center,reach*inTime,.08f,phase,1.82f,.16f,glow,spread*attention,Nib.Silk,4);
            }
        }
        if(prepare>.1f)
        {
            var apex=center+loft*(7.86f-6.38f*Pow(prepare,5));
            ink.Put(Nib.Organ,center,apex,default,glassRight*(1.55f+attention*prepare*2.58f),glow,
                    attention*prepare*(low?.44f:.67f));
            Glint(apex,1.57f,glow,attention*prepare);
        }
    }
}
