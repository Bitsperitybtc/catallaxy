using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;

internal sealed partial class SpellArt
{
    void SwordTechnique(Unit u,Body body,int t,bool foe,bool spare)
    {
        var a=u.Action;
        int age=t-a.Start,after=t-a.Impact;
        var front=Axis(a.Direction);
        var side=Axis(Battle.Side(a.Direction));
        var col=foe?bladeRed:alloy;
        var rim=foe?kiln:bronzeEdge;
        var root=Clearing.Ground(u.At,.182f);
        if(u.Guard>t)
        {
            // Four sabatons dig in. An open top leaves the fighter's outline clear.
            float rise=Mathf.SmoothStep(-1,6,Battle.StanceDuration(u)+t-u.Guard)*
                Mathf.SmoothStep(0,7,u.Guard-t);
            for(int i=0;i<4;i++)
            {
                float q=Tau*i*.25f+.53f;
                Vector3 spoke=new(Cos(q),0,Sin(q));
                var arc=spoke.Cross(loft);
                var heel=root+spoke*(1.34f-.32f*rise);
                var tip=heel+(loft*(1.39f+.1f*Sin(t*.19f))+spoke*.23f)*rise;
                ink.Stroke(heel,tip,spoke*.073f,.67f,foe?kiln:navySteel,rise,Nib.Blade);
                ink.Stroke(heel,tip+loft*.06f,spoke*.077f,.12f,rim,rise);
                if(spare)continue;
                ink.Arc(root,1.14f,.22f,q,1.45f,.13f,col,rise,Nib.String,3);
                foreach(int dir in steelSides)
                    ink.Stroke(heel+arc*(.38f*dir),tip-loft*.34f,arc*(.08f*dir),.19f,rim,rise,Nib.Blade);
            }
        }
        if(a.Ready)return;
        if(a is {Slot:Slot.Q,Step:ActionStep.Follow} && after is >=-5 and <=13)
        {
            var point=root+loft*1.07f;
            float peak=Mathf.SmoothStep(-5,0,after);
            float reach=(4.5f+(u.Empowered>t?.77f:0))*peak;
            var end=point+front*reach;
            float pulse=1-Mathf.SmoothStep(0,12,after);
            var basePoint=point+front*(reach*(1-pulse)*.82f);
            ink.Stroke(basePoint,end,Vector3.Zero,.53f,col,pulse);
            ink.Stroke(point,end,Vector3.Zero,.143f,cream,pulse);
            var tip=end-front*.19f;
            foreach(int i in steelSides)
            {
                var off=(side*Cos(age*.41f)+loft*Sin(age*.41f))*i;
                ink.Stroke(basePoint+off*.41f,tip,off*.57f,.298f,rim,pulse,Nib.Blade);
                if(!spare)ink.Stroke(basePoint+off*.53f,tip,off*.61f,.161f,col,pulse);
            }
            return;
        }
        if(a.Slot is not (Slot.D or Slot.F))return;
        int k=u.Build.Technique(a.Slot);
        if(k==0 || k==2 && a.Step==ActionStep.Follow)
        {
            var start=Clearing.Ground(a.Origin,.21f);
            float alpha=1-Mathf.SmoothStep(1,10,after);
            foreach(int dir in steelSides)
            {
                var wing=side*dir;
                var tail=start+wing*.81f;
                var edge=root+wing*.59f+loft*.92f;
                var point=root+front*1.29f+loft*.74f;
                ink.Stroke(tail,edge,wing*.39f,.39f,k==0?col:rim,alpha);
                ink.Stroke(edge-wing*.18f,point,wing*.34f,.78f,rim,alpha,Nib.Blade);
                if(spare)continue;
                ink.Stroke(tail+loft*.63f,edge+loft*.52f,wing*.14f,.21f,col,alpha);
                ink.Stroke(edge+loft*.19f,point,wing*.39f,.12f,cream,alpha);
            }
        }
        if(k==4 && after is >=-6 and <10)
        {
            float n=Mathf.SmoothStep(-7,0,after)*(1-Mathf.SmoothStep(0,10,after));
            var wrist=body.Hand;
            var end=Clearing.Ground(a.Origin,1.16f)+front*(5.3f*n);
            var bend=side*(.81f*(1-n));
            ink.Stroke(wrist,end,bend,.28f,rim,n,Nib.String);
            ink.Stroke(wrist+loft*.142f,end,bend+loft*.35f,.17f,col,n);
            foreach(int dir in steelSides)
            {
                var wing=side*dir;
                var hook=end-front*.94f+wing*.46f;
                ink.Stroke(end,hook,wing*.48f,.59f,col,n,Nib.Blade);
                ink.Stroke(end,hook,wing*.59f,.144f,rim,n);
            }
        }
        if(k==5 && after<=0)
        {
            var aim=Clearing.Ground(a.Goal,.16f);
            ink.Stroke(body.Hand,aim,loft*1.87f,.169f,rim,Mathf.SmoothStep(-1,9,age),Nib.String);
        }
    }

    void Standards(Playfield game,bool busy,bool low)
    {
        var sim=game.Sim;int now=sim.Now;
        foreach(var f in sim.Fields)
        {
            if(f.End<=now || f.Kind is not (FieldKind.Standard or FieldKind.Snare) ||
               V.DistanceSquared(f.A,game.Hero.At)>24*24 || sim.At(f.Owner) is not {} owner)continue;
            var center=Clearing.Ground(f.A,.092f);
            bool spare=low || busy && owner!=game.Hero;
            bool danger=sim.Enemies(game.Hero,owner);
            var shade=danger?bladeRed:alloy;
            var hem=danger?kiln:bronzeEdge;
            int age=now-f.Born;
            float alpha=Mathf.SmoothStep(-1,7,age)*Mathf.SmoothStep(0,12,f.End-now);
            if(f.Kind==FieldKind.Standard)
            {
                float wave=age*.112f;
                var top=center+loft*(2.59f-.48f*(1-alpha));
                var anchor=top-loft*.75f;
                var tip=anchor+Vector3.Right*(1.54f+.19f*Cos(wave*.692f))+
                    Vector3.Forward*.25f+loft*(.142f*Sin(wave)-.13f);
                ink.Stroke(center,top,Vector3.Zero,.194f,hem,alpha,Nib.String);
                ink.Stroke(top-loft*.44f,top+loft*.24f,Vector3.Zero,.39f,shade,alpha,Nib.Blade);
                ink.Put(Nib.Banner,anchor,tip,loft*(.18f*Cos(wave))+
                    Vector3.Back*(.11f*Sin(wave)),loft*.966f,danger?kiln:navySteel,alpha);
                if(spare)continue;
                for(int i=0;i<3;i++)
                {
                    float q=Tau*i/3+wave*.23f;
                    var spoke=new Vector3(Cos(q),0,Sin(q));
                    ink.Stroke(center+spoke*.48f,center+loft*.81f,spoke*.17f,.219f,hem,alpha,Nib.Blade);
                    ink.Arc(center,.63f,.09f,q,1.6f,.122f,shade,alpha);
                }
            }
            else
            {
                // Inward facing teeth make the dangerous boundary legible.
                int count=spare?4:8;
                for(int i=0;i<count;i++)
                {
                    float angle=Tau*i/count;
                    Vector3 axis=new(Cos(angle),0,Sin(angle));
                    var at=center+axis*f.Radius;
                    var end=at+loft*(.59f+.11f*Sin(age*.17f+i*1.34f))-.15f*axis;
                    ink.Stroke(at-loft*.173f,end,axis*.118f,.34f,hem,alpha,Nib.Blade);
                    if(!spare)ink.Arc(center,f.Radius,.294f,angle,Tau/count,.071f,shade,alpha,Nib.String,3);
                }
            }
        }
    }
}
