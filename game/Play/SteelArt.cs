using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;

internal sealed partial class SpellArt
{
    static readonly Color alloy=new("1edaff"),bronzeEdge=new("ffae32"),navySteel=new("1558bb"),
        kiln=new("ff6034"),cream=new("fff6c1"),bladeRed=new("ff384c");
    void SwordArc(Puppet model,Unit u,int now,bool foe,bool spare)
    {
        bool heavy=u.Action is {Slot:Slot.R,Step:ActionStep.Follow};
        bool plain=u.Action.Slot==Slot.Basic;
        var shade=foe?bladeRed:heavy?bronzeEdge:u.Empowered>now?alloy:sea;
        Vector3 lastGrip=default,lastTip=default;
        int previous=-1;
        float lastLight=0;
        int lastContact=-1;
        foreach(var knot in model.Trail)
        {
            float age=(now-knot.Born)/8f;
            float light=(1-Mathf.SmoothStep(.07f,spare?.49f:.87f,age))*
                (1-Mathf.SmoothStep(1,5,Abs(knot.Born-knot.Contact)))*(spare?.5f:plain?.71f:1);
            if(previous>=0 && knot.Born-previous<4 && lastContact==knot.Contact)
            {
                var old=lastTip-lastGrip;var ray=knot.Tip-knot.Grip;
                var glow=(lastLight+light)*.5f;
                var center=(old+ray)*.5f;
                var curve=center.Normalized()*Max(0,(old.Length()+ray.Length())*.5f-center.Length());
                var distance=knot.Tip.DistanceTo(lastTip);
                if(distance>.038f && glow>.006f)
                {
                    float extra=plain?.048f:heavy?.18f:.139f;
                    float reach=1+extra*glow;
                    Vector3 a=lastGrip+old*(1+extra*lastLight),b=knot.Grip+ray*(1+extra*light);
                    ink.Edge(lastGrip+old*(.8f-.58f*lastLight),a,knot.Grip+ray*(.8f-.58f*light),b,
                        curve*reach,shade,lastLight,light);
                    ink.Stroke(a,b,curve*reach,.05f+glow*.077f,foe?evening:cream,glow,Nib.String);
                    if(!spare && !plain)
                    {
                        ink.Stroke(a+old*.072f,b+ray*.072f,curve*reach,.106f,shade,.84f*glow,Nib.String);
                        if(glow>.3f)ink.Stroke(a+old*.15f,b+ray*.15f,curve,.063f,bronzeEdge,glow*.84f);
                    }
                }
            }
            lastContact=knot.Contact;
            lastLight=light;
            previous=knot.Born;
            lastGrip=knot.Grip;lastTip=knot.Tip;
        }
    }

    void Tether(Vector3 hand,Vector3 other,float time,bool taut,bool foe,bool spare)
    {
        float length=hand.DistanceTo(other);
        if(length<.21f)return;
        var axis=(other-hand).Normalized();
        var side=axis.Cross(loft).Normalized();
        Color tone=foe?kiln:bronzeEdge;
        Vector3 flex=taut?Vector3.Zero:
            Vector3.Down*Min(.5f,.031f*length*length)+side*(.14f*Sin(.116f*time));
        Vector3 At(float q)=>hand.Lerp(other,q)+flex*(q*(1-q)*4);
        ink.Stroke(hand,other,flex,spare?.11f:.156f,foe?bladeRed:navySteel,.83f,Nib.String);
        int pieces=Math.Clamp((int)(length/.238f),2,42);
        if(spare)pieces=Math.Min(8,pieces);
        for(int i=0;i<pieces;i++)
        {
            Vector3 a=At(i/(float)pieces),b=At((i+1f)/pieces);
            var tilt=(i%2==0?loft:side)*.081f;
            ink.Stroke(a,b,tilt,.077f,tone,1,Nib.String);
            if(!spare)ink.Stroke(a,b,-tilt,.067f,tone,1,Nib.String);
        }
        var front=At((time*.076f)%1);
        ink.Stroke(front-axis*.6f,front+axis*.46f,side*.091f,.214f,foe?evening:sea);
        for(int i=-1;i<=1;i+=2)
        {
            var barb=other-axis*.529f+side*(.246f*i);
            ink.Stroke(barb,other+axis*.213f,side*(.194f*i),.226f,tone,1,Nib.Blade);
        }
    }

    void ReturnBlade(Shot shot,int t,bool foe,bool spare)
    {
        var dir=Battle.Normal(shot.Velocity,V.UnitX);
        int age=t-shot.Start;
        var point=Clearing.Ground(shot.At,1.14f+.081f*Sin(age*.93f));
        var across=Axis(Battle.Side(dir));var forward=Axis(dir);
        var tint=foe?bladeRed:alloy;
        var tail=point-forward*Min(2.82f,(age+1)*.52f);
        float spin=age*.36f;
        ink.Stroke(tail,point,Vector3.Zero,.53f,tint,.86f);
        var y=across*Cos(spin)+loft*Sin(spin);
        var z=across*(-Sin(spin))+loft*Cos(spin);
        foreach(int sign in steelSides)
        {
            var wing=y*sign;
            var outer=point+wing*1.17f-forward*.45f;
            var end=point+forward*.47f;
            ink.Stroke(outer,end,wing*.158f+forward*.227f,.479f,tint,1,Nib.Blade);
            ink.Stroke(outer+wing*.04f,end,wing*.177f+forward*.27f,.119f,cream);
            if(spare)continue;
            ink.Stroke(outer,tail,z*(sign*.79f),.191f,bronzeEdge,.82f);
            ink.Stroke(point-forward*.19f,z*sign*.63f+point-forward*.63f,z*sign*.44f,.293f,tint,.94f,Nib.Blade);
        }
    }
    static readonly int[] steelSides=[-1,1];

    // The silhouette of each charge is a long, offset fragment from
    // the broken blade. The shadows converge into the grip before impact.
    void SplittingEdge(Unit u,Body body,int t,bool foe,bool spare)
    {
        var a=u.Action;
        int age=t-a.Start;
        var q=Math.Clamp(age/26f,0,1);
        var root=Clearing.Ground(u.At,.16f);
        var aim=Axis(a.Direction);
        var side=Axis(Battle.Side(a.Direction));
        float close=Mathf.SmoothStep(15,24,age);
        float lift=Mathf.SmoothStep(2,17,age);
        var hue=foe?kiln:alloy;
        if(age>=26)return;
        if(age<23)
        {
            for(int i=0;i<3;i++)
            {
                if((a.Charge&(1<<i))==0)continue;
                float angle=i*Tau/3+t*.038f;
                var spoke=side*Cos(angle)+aim*Sin(angle);
                var basePoint=root+spoke*(1.3f+lift*.69f)+loft*(.16f+.33f*lift);
                var tip=basePoint+loft*(1.9f+lift*.83f)+spoke*.38f;
                basePoint=basePoint.Lerp(body.Grip,close);
                tip=tip.Lerp(body.Tip,close);
                ink.Stroke(basePoint,tip,spoke*.196f,.4f,hue,1-close,Nib.Blade);
                ink.Stroke(basePoint,tip,spoke*.222f,.154f,bronzeEdge,1-close);
                if(spare)continue;
                ink.Stroke(root+spoke*2.6f-loft*.11f,tip,spoke*.4f,.12f,hue,.81f*(1-close));
                ink.Arc(root,2.1f+.82f*(1-lift),.14f,angle,1.56f,.154f,hue,(1-close)*.84f);
            }
        }
        // Wind streams up the flat, then rolls over the head.
        var axis=(body.Tip-body.Grip).Normalized();
        ink.Stroke(body.Grip,body.Tip+axis*(q*.56f),Vector3.Zero,.71f,bronzeEdge,.82f,Nib.Mist);
        if(spare)return;
        for(int i=0;i<9;i++)
        {
            float angle=i*1.713f+q*3.1f;
            float p=(i/9f+q*.91f)%1;
            var drift=side*Sin(angle)+aim*Cos(angle);
            var anchor=body.Tip.Lerp(root,p)+drift*(p*2.73f);
            var top=body.Tip.Lerp(root,p*.37f)+drift*(p*.21f);
            ink.Stroke(anchor,top,drift*.096f-Min(.63f,p)*aim,.072f+(1-p)*.107f,
                i%3==0?cream:hue,Mathf.SmoothStep(0,.27f,p)*.83f);
        }
    }

    void SplitRock(Flash f,int t,bool foe,bool spare)
    {
        int age=t-f.Tick;
        bool repeat=f.Amount==4;
        if(age<0 || age>(repeat?24:37))return;
        float length=f.Direction.Length();
        if(length<.1f)return;
        var front=Battle.Normal(f.Direction,V.UnitX);
        var dir=Axis(front);
        var side=Axis(Battle.Side(front));
        var origin=Clearing.Ground(f.At,.108f);
        var shade=foe?kiln:repeat?alloy:bronzeEdge;
        var edge=foe?bladeRed:repeat?bronzeEdge:sea;
        float fade=1-Mathf.SmoothStep(repeat?10:17,repeat?25:38,age);
        float shock=1-Mathf.SmoothStep(1,11,age);
        int pieces=spare?6:15;
        var point=origin;
        for(int i=0;i<pieces;i++)
        {
            var next=origin+dir*((i+1)*length/pieces)+side*(.274f*Sin(i*4.847f));
            var crack=side*(.109f*Sin(i*2.71f));
            ink.Put(Nib.Crack,point-dir*.13f,next+dir*.15f,crack,side*(.77f+.37f*shock),shade,fade);
            if(!spare && i%3!=0)
            {
                float offset=(i%2==0?1:-1)*(.78f+.45f*Sin(i*9.3f));
                ink.Put(Nib.Crack,point,next+side*offset,crack*2.38f,dir*.241f,edge,fade*.9f);
            }
            point=next;
        }
        if(shock>.01f)
        {
            ink.Put(Nib.Mist,origin,origin+dir*length,Vector3.Zero,side*3.93f,shade,shock*(spare?.27f:.77f));
            ink.Stroke(origin,origin+dir*length,loft*.098f,.747f,cream,shock);
        }
        for(int i=0;i<(spare?5:12);i++)
        {
            int m=age-i/3;
            if(m<0 || m>=21)continue;
            var sign=i%2==0?1:-1;
            var lateral=side*sign;
            var p=origin+dir*(.29f+(length-.63f)*i/(spare?5:12f))+lateral*(.48f+.18f*Cos(i));
            var alpha=1-Mathf.SmoothStep(5,21,m);
            float lift=.14f+Mathf.SmoothStep(-1,5,m);
            float h=(.98f+.48f*Cos(i*3.857f)+(repeat?.99f:.13f))*lift*alpha;
            if(!spare)
            {
                var off=p+lateral*m*.062f+dir*.48f;
                off.Y=Max(.04f,(.28f+.077f*Sin(i))*m-.0154f*m*m);
                Chip(off,i*m*.1f,sign*(1.3f+m*.31f),(.16f+.24f*Abs(Sin(i*1.713f)))*alpha);
            }
            var tip=p+(lateral*.59f+dir*.37f+loft)*h;
            ink.Stroke(p,tip,lateral*.08f,spare?.21f:.48f,shade,alpha*(spare?.52f:.93f),Nib.Blade);
            ink.Stroke(p,tip+loft*.082f,dir*.061f,.13f,edge,alpha);
            if(spare)continue;
            for(int j=0;j<2;j++)
            {
                var trail=(dir+j*lateral)*(m*.083f)+lateral*(.23f+.31f*j);
                var pos=p+trail+loft*(Max(.03f,(.41f-.11f*j)*m-.024f*m*m));
                ink.Stroke(pos,pos+trail*.27f+loft*(.22f-m*.021f),Vector3.Zero,.066f+.058f*j,shade,alpha);
            }
        }
    }

    void Steel(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;var user=game.Hero;
        bool low=game.Config.Reduced;
        bool busy=game.InMatch && game.View?.People.Arena?.Fort is {Small:false};
        foreach(var u in sim.Actors)
        {
            if(u.Kind!=Kind.Kael || !u.Alive || !game.Figures.TryGetValue(u.Id,out var model) ||
               !model.Parent.Visible || model.Body is not Body body || V.DistanceSquared(user.At,u.At)>27*27)continue;
            bool foe=sim.Enemies(user,u);
            bool spare=low || busy && u!=user;
            var tone=foe?kiln:alloy;
            var a=u.Action;
            SwordArc(model,u,now,foe,spare);
            SwordTechnique(u,body,now,foe,spare);
            if(a is {Slot:Slot.R,Step:ActionStep.Follow})SplittingEdge(u,body,now,foe,spare);
            else if(u.Empowered>now || u.ReturnEnd>now)
            {
                var ray=body.Tip-body.Grip;
                var active=u.ReturnEnd>now;
                var power=active?bronzeEdge:tone;
                float size=active?.63f:.29f;
                ink.Stroke(body.Grip+ray*.15f,body.Tip+ray*.119f,Vector3.Zero,size,power,.86f,Nib.Mist);
                if(!spare)
                {
                    var side=ray.Cross(new Vector3(0,.71f,.7f)).Normalized();
                    for(int i=0;i<3;i++)
                    {
                        if(!active && (u.Seals&(1<<i))==0)continue;
                        var bend=side*(.35f*Sin(now*.18f+i*2.08f));
                        var basePoint=body.Grip.Lerp(body.Tip,.19f+.15f*i);
                        ink.Stroke(basePoint,body.Tip+ray*.13f,bend,.095f,power,.94f);
                    }
                }
            }
            if(u.Catch>now || u.Parry>now)
            {
                float phase=Atan2(u.Face.Y,u.Face.X);
                var center=Clearing.Ground(u.At,.25f);
                float span=u.Build.B==4?2.19f:1.28f;
                ink.Arc(center,1.31f,1.24f,phase-span,span*2,.227f,bronzeEdge,.82f,Nib.Silk,6);
                if(!spare)ink.Arc(center+loft*.33f,1.22f,1.39f,phase-span,span*2,.122f,tone,.91f,Nib.String,8);
            }
            bool pulling=a is {Slot:Slot.E,Step:ActionStep.Follow,Landed:false};
            if(u.LinkEnd>now || pulling)
            {
                var dest=sim.Live(u.Link,out var target)?target.At:u.LinkAt;
                Tether(body.Hand,Clearing.Ground(dest,1.04f),now,pulling,foe,spare);
                if(pulling)
                {
                    var dir=Axis(a.Direction);
                    var side=Axis(Battle.Side(a.Direction));
                    foreach(int i in steelSides)
                    {
                        var tail=Clearing.Ground(V.Lerp(a.Origin,u.At,.27f),.36f)+side*i*.41f;
                        var front=Clearing.Ground(u.At,.64f)+side*i*.49f;
                        ink.Stroke(tail,front,side*(i*.27f)+loft*.42f,.34f,tone,.74f);
                        if(!spare)ink.Stroke(tail+side*i*.18f,front-dir*.19f,-loft*.17f,.16f,bronzeEdge,.83f);
                    }
                }
            }
        }
        Standards(game,busy,low);
        foreach(var shot in sim.Shots)
        {
            if(shot.Kind is not (ShotKind.Chain or ShotKind.Riposte) ||
               sim.At(shot.Owner) is not {} owner || V.DistanceSquared(shot.At,user.At)>25*25)continue;
            bool foe=sim.Enemies(user,owner);
            if(shot.Kind==ShotKind.Chain)
            {
                // The incoming hook is visible even if the thrower disappeared into cover.
                var start=game.Figures.TryGetValue(owner.Id,out var model) && model.Parent.Visible && model.Body is {} body
                    ?body.Hand:Clearing.Ground(shot.At-shot.Velocity*Min(6,now-shot.Start+1),1.17f);
                Tether(start,Clearing.Ground(shot.At,1.17f),now,true,foe,low||busy);
            }
            else ReturnBlade(shot,now,foe,low||busy);
        }
        foreach(var e in game.Feedback)
        {
            if(sim.At(e.Actor) is not {Kind:Kind.Kael} u || V.DistanceSquared(e.At,user.At)>25*25)continue;
            bool foe=sim.Enemies(user,u);bool spare=low || busy && user!=u;
            if(e.Spark==Spark.Verdict){SplitRock(e,now,foe,spare);continue;}
            if(spare && u!=user && e.Target!=user.Id)continue;
            int age=now-e.Tick;
            if(age<0 || age>15)continue;
            float fade=1-Mathf.SmoothStep(3,16,age);
            var col=foe?kiln:alloy;
            if(e.Spark==Spark.Capture)
            {
                var axis=Axis(e.Direction);var lateral=Axis(Battle.Side(e.Direction));
                var at=Clearing.Ground(e.At,1.29f)+axis*.93f;
                for(int i=0;i<(spare?4:11);i++)
                {
                    float q=i*2.391f;
                    var ray=lateral*Cos(q)+loft*Sin(q)+axis*(.5f+.31f*Sin(i));
                    float r=age*.113f;
                    ink.Stroke(at+ray*r,at+ray*(r+.67f*fade),loft*.072f,.111f,bronzeEdge,fade);
                }
            }
            if(e.Spark is Spark.Rush or Spark.Crossstep)
            {
                var origin=Clearing.Ground(e.At,.154f);var off=Axis(Battle.Side(e.Direction));
                var end=origin+Axis(e.Direction)*Min(age*.238f,2.1f);
                foreach(int i in steelSides)ink.Stroke(origin+off*.21f*i,end+off*.49f*i,
                    (loft+off*i)*.29f,.19f,col,fade*.86f);
            }
        }
    }
}
