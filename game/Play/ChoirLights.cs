using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    void Shower(Vector3 start,float age,float radius,Color tint,bool low,int seeds=15)
    {
        float t=Math.Clamp(age/32,0,1);
        for(int i=0;i<(low?4:seeds);i++)
        {
            float rand=(i*.618034f)%1;
            var ray=Compass(2.399963f*i);
            float e=t*(1.07f+.37f*rand);
            if(e>=1)continue;
            var foot=start+ray*(radius*e*(.627f+.7f*rand));
            float altitude=.271f+(1.1f+2.67f*rand)*4*e*(1-e);
            float a=e*8.6f+i;
            var pos=foot+loft*altitude+ray.Cross(loft)*(.367f*Sin(a));
            var h=ray*.37f+loft*(.31f*Cos(a));
            var span=ray.Cross(loft)*Cos(a)+loft*Sin(a);
            float power=1-Mathf.SmoothStep(.43f,1,e);
            ink.Put(Nib.Petal,pos-h*.24f,pos+h,loft*.06f,span*(.21f+rand*.16f),i%3==0?pearl:tint,power);
            if(i%4==0 && !low)Glint(pos,.39f,tint,power*.94f);
        }
    }

    void ProtectLight(Vector3 at,float age,Color color,bool shield,bool low)
    {
        if(age>24)return;
        float t=age/24f,fade=1-Mathf.SmoothStep(.22f,1,t);
        int n=low?2:shield?6:4;
        for(int i=0;i<n;i++)
        {
            float p=i*Tau/n+t*1.63f;
            var ray=Compass(p);
            var basePos=at+ray*.39f+loft*(.09f+t*.39f);
            var top=at+ray*(shield?.71f:.927f)+loft*(.74f+(shield?1.12f:1.75f)*t);
            var span=ray.Cross(loft);
            ink.Put(shield?Nib.Pinion:Nib.Petal,basePos,top,ray*.291f,span*(shield?.62f:.42f),color,
                fade*(low?.52f:.79f));
            if(!low && !shield)Glint(top,.48f,color,fade);
        }
    }

    void ChorusFlash(Flash e,Unit u,int now,bool foe,bool low)
    {
        int age=now-e.Tick;
        if(age<0 || age>36)return;
        float k=Mathf.SmoothStep(0,14,age);
        float fade=1-Mathf.SmoothStep(7,28,age);
        float hit=1-Mathf.SmoothStep(1,10,age);
        var spot=Clearing.Ground(e.At,.127f);
        var glow=foe?roseFire:lagoon;
        var shade=foe?garnet:coral;
        var rim=foe?roseFire:honey;
        switch(e.Spark)
        {
            case Spark.Heal:
                ProtectLight(spot,age,glow,false,low);
                break;
            case Spark.Shield:
                ProtectLight(spot,age,rim,true,low);
                break;
            case Spark.Daybreak:
                Magnolia(spot,.78f+k*1.71f,k,.1f+age*.026f,shade,fade,low);
                ink.Put(Nib.Organ,spot,spot+loft*(5-2*k),default,glassRight*2.7f,glow,fade);
                Shower(spot,age,2.77f,shade,low);
                break;
            case Spark.Conduct:
                if(age>14)return;
                for(int i=-1;i<=1;i+=2)
                {
                    var path=Axis(e.Direction);
                    var x=spot+loft*.24f;
                    var top=x+loft*(1.28f+1.91f*k);
                    var hue=e.Amount>0?rim:glow;
                    ink.Stroke(x-path,top,glassRight*i*.83f,.19f,hue,1-k);
                    if(!low)Glint(top,.93f,hue,1-k);
                }
                break;
            case Spark.Burst when e.Slot==Slot.R:
            {
                float radius=u.Build.C==4?3.12f:4.78f;
                var accent=foe?roseFire:u.Build.B==4?iris:u.Build.A==4?honey:lagoon;
                Window(spot,glassRight,Vector3.Back,radius*(.83f+.208f*k),age*.021f,accent,fade*.9f);
                for(int i=0;i<(low?3:6);i++)
                {
                    float tick=i*Tau/(low?3:6);
                    var foot=spot+Compass(tick)*radius*(.21f+.72f*k);
                    ink.Put(Nib.Organ,foot,foot+loft*(4.41f-hit*2.55f),default,glassRight*1.03f,accent,fade);
                    ink.Arc(spot,radius*(.54f+.44f*k),.16f,tick,.93f,.25f,accent,fade,Nib.Silk,3);
                }
                Glint(spot+loft*1.57f,3.55f,accent,.71f*hit);
                break;
            }
            case Spark.Anthem:
                Shower(spot,age,u.Build.C==4?3.51f:5.22f,shade,low,24);
                ink.Put(Nib.Organ,spot,spot+loft*8,default,glassRight*2.84f,rim,hit);
                if(!low)Magnolia(spot,1.05f+1.982f*k,k,age*.026f,e.Amount<0?iris:glow,fade*.77f,false);
                break;
            case Spark.RecallBell:
                var vector=Axis(e.Direction);
                var topLine=spot+loft*.84f;
                float fly=Mathf.SmoothStep(0,6,age);
                for(int i=-1;i<=1;i++)
                {
                    var bend=loft*(.18f+.13f*i);
                    var shift=vector.Cross(loft).Normalized()*(i*.519f);
                    ink.Stroke(topLine+shift,topLine+vector+shift,bend,.32f,e.Amount==2?rim:glow,
                        1-Mathf.SmoothStep(4,17,age),Nib.StringVibration);
                }
                Glint(topLine+vector*fly,1.24f,rim,fade);
                break;
            case Spark.PerfectReturn:
                int remaining=e.Amount-age;
                if(remaining<=0)return;
                for(int j=0;j<2;j++)
                    ink.Arc(spot+loft*.153f,.73f,.48f,age*.09f+PI*j,PI,.137f,rim,
                        Mathf.SmoothStep(0,7,remaining),Nib.String,5);
                break;
            case Spark.March:
                if(e.Amount==117){ProtectLight(spot,age,glow,false,low);break;}
                var delta=Axis(e.Direction);
                ink.Stroke(spot-delta,spot,loft*.81f,.42f,glow,fade);
                Shower(spot,age,1.49f,glow,low,8);break;
            case Spark.Refrain when e.Amount>0:
                Magnolia(spot,1+k*1.81f,k,age*.03f,shade,fade,low);break;
            case Spark.BreakVoice:
            case Spark.Harmony:
                for(int i=0;i<(low?2:6);i++)
                {
                    var cross=Compass(.88f+i*2.39996f);
                    var start=spot+loft*.72f;
                    ink.Stroke(start,start+cross*(.42f+.99f*k)+loft*(.33f+1.37f*Abs(Sin(i*3.73f))),
                               loft*.149f,.189f,shade,fade,Nib.Blade);
                }
                Glint(spot+loft*1.31f,1.38f,rim,hit);
                break;
        }
    }
}
