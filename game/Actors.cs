using Godot;
using System;
using static System.MathF;
using static Catallaxy.Geometry;
using static Catallaxy.Clearing;
using V = System.Numerics.Vector2;

namespace Catallaxy;

// A rigid armour rig. Pivots remain in character space, with two-link IK to
// keep the palms on the weapon and the feet on their alternating ground targets.
internal sealed class Champion : ICombatant
{
    static readonly Vector3 O=Vector3.Zero, U=Vector3.Up, X=Vector3.Right, Z=Vector3.Back;
    readonly Color iron=new("202338"), black=new("100f20"), gold=new("df9d43"),
        edge=new("ffe6a0"), steel=new("9faac1"), pearl=new("fff3dc");
    readonly Color enamel, cloth, light, rune;
    readonly bool rival;
    readonly Node3D root=new(), torso,head,weapon,shards,hem,halo;
    readonly Node3D[] hip=new Node3D[2],shin=new Node3D[2],boot=new Node3D[2],
        arm=new Node3D[2],cuff=new Node3D[2],shoulder=new Node3D[2],fist=new Node3D[2];
    readonly Node3D[,] cape=new Node3D[5,5];
    readonly Node3D[] links=new Node3D[10];
    readonly Node3D shadow=new();
    readonly StandardMaterial3D armour;
    Geometry g=new();
    V previous;
    float cycle,run,yaw,fall;
    Vector3 stepDir=Z;
    Basis lastGrip=Basis.Identity;
    Vector3 lastHand;
    float lastTwist,lastLean;
    public Vector3 Grip=>weapon.GlobalPosition;
    public Vector3 Edge=>weapon.ToGlobal(U*(rival?2.16f:shards.Visible?2.76f:1.9f));
    public Vector3 Hand=>fist[1].GlobalPosition;

    Node3D Finish(Node3D? parent=null,bool lit=true)
    {
        var node=g.Build(parent??root,lit);
        if(lit)node.MaterialOverride=armour;
        g=new();
        return node;
    }
    void Band(float y,float height,float r,float r2,Color c)=>g.Pole(U*y,U*(y+height),r,r2,c,10);
    // Bevelled ridges catch light along both sides of the blades, flanges and plumes.
    void Fang(Vector3 a,Vector3 tip,Vector3 width,Vector3 depth,Color c,Color rim)
    {
        var l=a-width;
        var r=a+width;
        foreach(int sign in new[]{-1,1})
        {
            var h=a+depth*sign;
            g.Tri(l,h,tip,c,depth*sign-width);
            g.Tri(h,r,tip,rim,depth*sign+width);
            g.Tri(l,r,h,c,a-tip);
        }
    }

    public Champion(Node3D world,bool rival)
    {
        this.rival=rival;
        enamel=new(rival?"49355e":"243e60");
        cloth=new(rival?"70266f":"981e30");
        light=new(rival?"dd58ca":"f33d27");
        rune=new(rival?"ff7bde":"51ecff");
        armour=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
            Roughness=.53f,Metallic=.16f,EmissionEnabled=true};
        world.AddChild(root);world.AddChild(shadow);
        if(rival)root.Scale=P(.9f,1.04f,.9f);
        Pixels.Shadow(shadow,Pixels.Shade(),O,1.08f);
        Band(-.18f,.31f,.29f,.22f,iron);
        Band(-.03f,.11f,.27f,.26f,gold);
        Band(.03f,.52f,.22f,.415f,enamel);
        Band(.54f,.12f,.4f,.24f,iron);
        for(int i=0;i<3;i++)
        {
            float y=.17f+i*.136f,r=.26f+i*.048f;
            Band(y,.128f,r,r+.055f,i==2?(rival?steel:enamel):iron);
            Band(y,.025f,r+.01f,r+.02f,gold);
        }
        foreach(int s in new[]{-1,1})
        {
            g.Pole(P(0,.27f,.34f),P(s*.37f,.55f,.15f),.055f,.025f,gold);
            Fang(P(s*.245f,.04f,0),P(s*.41f,-.41f,-.05f),Z*.2f,X*.085f,enamel,gold);
        }
        g.Ball(P(0,.5f,.415f),P(.077f,.14f,.048f),rune,6,4);
        g.Ball(U*.654f,P(.335f,.14f,.31f),cloth);
        Band(.65f,.067f,.32f,.286f,light);
        torso=Finish();

        g.Ball(O,P(.26f,.322f,.254f),iron,12,8);
        g.Ball(P(0,.083f,-.03f),P(.281f,.263f,.268f),rival?pearl:steel,12,7);
        Fang(P(0,.111f,.251f),P(0,-.294f,.19f),X*.187f,Z*.074f,black,enamel);
        foreach(int s in new[]{-1,1})
        {
            g.Pole(P(.028f*s,.015f,.329f),P(.19f*s,.063f,.266f),.024f,.033f,rune);
            g.Pole(P(0,.067f,.316f),P(.26f*s,.15f,.158f),.036f,.041f,gold);
            Fang(P(s*.22f,.054f,.123f),P(s*.18f,-.275f,.195f),Z*.15f,X*.063f,gold,steel);
            for(int j=0;j<3;j++)
            {
                float y=.08f*j;
                Fang(P(.222f*s,y,0),P(s*(.39f+.045f*j),y+.19f+(rival?.37f:.05f),-.29f-.063f*j),
                    U*.094f,X*.066f,j==2?gold:enamel,j==2?edge:steel);
            }
        }
        for(int j=-3;j<=3;j++)
        {
            float v=Abs(j)*.04f;
            Fang(P(j*.058f,.245f-v,0),P(j*.11f,.32f-v*1.6f,-.62f+v),X*.074f,U*.111f,
                rival?cloth:steel,rival?light:pearl);
        }
        Fang(P(0,.228f,.232f),P(0,.012f,.352f),X*.089f,Z*.04f,gold,edge);
        if(rival)
        {
            for(int j=-1;j<=1;j++)
            {
                var tie=P(j*.073f,.175f,-.21f);
                var arc=P(j*.11f,.44f,-.52f);
                g.Pole(tie,arc,.073f,.145f,cloth);
                Fang(arc,P(j*.24f,-.14f,-1.07f),X*.16f,U*.135f,cloth,light);
            }
            g.Ball(P(0,.29f,-.32f),Vector3.One*.153f,gold);
        }
        head=Finish();
        g.Ring(.46f,.502f,gold,-2.36f,2.36f);
        for(int i=-4;i<=4;i++)g.Ring(.51f,.57f,rune,i*.51f-.054f,i*.51f+.054f,4);
        halo=Finish(null,false);

        for(int j=0;j<2;j++)
        {
            var s=j*2-1;
            Band(0,.58f,.144f,.112f,iron);
            Band(.19f,.065f,.15f,.143f,enamel);
            hip[j]=Finish();
            Band(0,.52f,.125f,.099f,enamel);
            Band(0,.06f,.15f,.14f,gold);
            Band(.31f,.15f,.111f,.117f,iron);
            g.Ball(O,P(.148f,.145f,.16f),steel);
            shin[j]=Finish();
            g.Ball(P(0,-.073f,.072f),P(.14f,.109f,.25f),black);
            g.Ball(P(0,-.045f,.17f),P(.145f,.096f,.16f),enamel);
            g.Pole(P(-.127f,-.018f,.216f),P(.127f,-.018f,.216f),.02f,.02f,gold);
            boot[j]=Finish();

            Band(0,.438f,.127f,.103f,iron);
            arm[j]=Finish();
            Band(0,.41f,.112f,.087f,black);
            Band(.064f,.26f,.157f,.122f,j==1?gold:enamel);
            Band(.31f,.067f,.136f,.12f,gold);
            for(int n=0;n<3;n++)Band(.07f+.07f*n,.032f,.159f-n*.009f,.159f-n*.009f,j==1?rune:steel);
            cuff[j]=Finish();
            g.Ball(O,P(.127f,.128f,.15f),iron);
            fist[j]=Finish();
            float size=rival?.19f:j==1?.33f:.25f;
            g.Ball(O,P(size,.22f,size),enamel,10,5);
            Band(-.063f,.055f,size+.01f,size+.024f,gold);
            Band(0,.179f,size+.016f,size*.53f,rival?pearl:steel);
            for(int n=0;n<3;n++)
                Fang(P(s*.12f,.07f,.13f-n*.12f),P(s*size*1.54f,.13f+n*.094f,-.07f-n*.124f),
                    Z*.113f,U*.116f,n==1?gold:enamel,n==1?edge:steel);
            shoulder[j]=Finish();
        }
        // Five overlapping strips are hinged independently down the torn edge.
        for(int j=0;j<5;j++)
        for(int k=0;k<5;k++)
        {
            float width=.109f+.021f*k,length=k==4?.12f+(j*7%5)*.064f:.31f;
            var a=-X*width;var b=X*width;var c=X*(width+.025f)+U*length;var d=-X*(width+.025f)+U*length;
            var col=Tint(cloth,.85f+.2f*(j%2));
            foreach(int s in new[]{-1,1})
            {
                g.Quad(a,b,c,d,col,s*Z);
                if(j==0 || j==4 || j==2)
                    g.Quad(a+Z*.009f*s,a+X*.028f+Z*.009f*s,d+X*.028f+Z*.009f*s,d+Z*.009f*s,
                        j==2?gold:light,s*Z);
            }
            cape[j,k]=Finish();
        }
        Band(rival?-1.31f:-.51f,rival?2.49f:.91f,.044f,.047f,iron);
        Band(rival?-1.4f:-.57f,.12f,.08f,.062f,gold);
        if(rival)
        {
            for(int j=-3;j<4;j++)Band(j*.32f,.046f,.059f,.061f,gold);
            Fang(U*1.08f,P(.26f,2.41f,0),X*.19f,Z*.061f,steel,pearl);
            Fang(U*1.13f,P(-.31f,1.71f,0),X*.109f,Z*.08f,gold,rune);
            Fang(U*-1.38f,P(-.18f,-1.98f,0),X*.12f,Z*.055f,pearl,rune);
            g.Pole(P(.05f,1.09f,.065f),P(.16f,1.86f,.04f),.033f,.017f,rune);
        }
        else
        {
            Band(.29f,.115f,.153f,.24f,gold);
            foreach(int s in new[]{-1,1})
            {
                Fang(U*.31f,P(s*.48f,.64f,0),U*.122f,Z*.104f,gold,edge);
                g.Pole(P(s*.248f,.414f,0),P(s*.178f,1.59f,0),.033f,.025f,pearl);
            }
            g.Pole(U*.41f,U*1.57f,.243f,.185f,enamel,4);
            Fang(U*1.49f,P(-.165f,1.96f,0),X*.18f,Z*.186f,steel,iron);
            Fang(U*1.45f,P(.147f,1.75f,0),X*.187f,Z*.132f,pearl,steel);
            foreach(int s in new[]{-1,1})
                g.Pole(P(0,.51f,s*.246f),P(0,1.52f,s*.19f),.052f,.024f,rune);
            g.Ball(U*.42f,P(.125f,.18f,.256f),rune,8,4);
        }
        weapon=Finish();
        Fang(U*1.77f,U*2.85f,X*.187f,Z*.134f,rune,pearl);
        for(int j=-1;j<=1;j+=2)Fang(P(j*.18f,1.68f,0),P(j*.29f,2.4f,0),X*.065f,Z*.056f,gold,rune);
        shards=Finish(weapon,false);
        g.Ring(.86f,.9f,rune);
        for(int j=0;j<12;j++)g.Ring(.91f,1.05f,gold,j*Tau/12,j*Tau/12+.087f,3);
        hem=Finish(null,false);
        for(int j=0;j<links.Length;j++)
        {
            g.Ring(.063f,.093f,j%2==0?gold:rune,0,Tau,12);
            links[j]=Finish(null,false);
        }
    }

    static void Span(Node3D node,Vector3 a,Vector3 b,float length)
    {
        var v=b-a;
        node.Transform=new Transform3D(new Basis(new Quaternion(U,v.Normalized())).ScaledLocal(P(1,v.Length()/length,1)),a);
    }
    static void Limb(Node3D upper,Node3D lower,Vector3 from,Vector3 to,Vector3 bend,float a,float b)
    {
        Vector3 dir=(to-from).Normalized();
        float length=Math.Clamp(from.DistanceTo(to),Abs(a-b)+.02f,a+b-.001f);
        float offset=(a*a+length*length-b*b)/(2*length);
        var mid=from+dir*offset+bend.Slide(dir).Normalized()*Sqrt(Max(0,a*a-offset*offset));
        Span(upper,from,mid,a);
        Span(lower,mid,to,b);
    }

    static float Ramp(float a,float b,float t)=>Mathf.SmoothStep(a,b,t);
    internal V Inertia;
    public void Pose(Fighter f,float time,bool empowered,bool linked,bool reset)
    {
        var action=f.Action;
        int frame=f.Frame;
        float phase=f.Phase;
        float desired=Atan2(f.Face.X,f.Face.Y);
        if(reset){previous=f.Position;cycle=run=fall=0;yaw=desired;}
        if(action==Act.Down)fall=Min(1,fall+.043f);
        float travel=V.Distance(previous,f.Position);
        if(travel>.001f)
            stepDir=Ground(f.Position-previous).Normalized().Rotated(U,-yaw);
        previous=f.Position;
        run=Mathf.Lerp(run,action==Act.Idle?Min(1,travel*12):0,.32f);
        cycle+=travel*2.85f;
        yaw=Mathf.LerpAngle(yaw,desired,action==Act.Idle?.32f:.56f);
        var stride=Sin(cycle)*run;
        bool lunging=action is Act.Pull or Act.Dash or Act.Step;
        var dash=lunging?Sin(phase*PI):0;
        bool striking=f.Motion.Damage>0;
        float impact=f.Motion.Impact;
        float wind=striking?Ramp(0,Max(3,impact-4),frame):0;
        float snap=striking?Ramp(impact-5,impact+4,frame):0;
        float recover=striking?Ramp(impact+4,f.Motion.Duration,frame):0;
        float load=wind*(1-snap)*(1-recover);
        float follow=snap*(1-recover);
        float guard=action==Act.Parry?Ramp(0,4,frame)*(1-Ramp(15,30,frame)):0;
        float awaken=action==Act.Awaken?Sin(phase*PI):0;
        float aim=action==Act.Hook?Sin(phase*PI):0;
        float stun=action==Act.Stun?Sin(phase*PI):0;
        float leap=action==Act.Smash?Sin(PI*Math.Clamp((frame-impact+20)/20f,0,1)):0;
        float feint=action==Act.Feint?Sin(phase*PI):0;
        float sign=action==Act.Reverse?-1:1;
        float twist=.22f+.18f*stride+sign*(-.86f*load+.92f*follow)-.74f*guard-.63f*feint;
        float lean=.13f+.27f*run+.68f*dash+.38f*follow-.35f*stun-.19f*awaken-.027f*f.Flash;
        float breathe=.025f*Sin(time*3.3f);
        float height=1.105f+breathe+Abs(stride)*.093f-.19f*load-.09f*follow-.29f*dash-.16f*guard-.22f*feint;
        // Blend out of a cancelled pose without softening the contact frame.
        float blend=reset || frame>=4 || striking && frame>1 ? 1f:.46f;
        twist=lastTwist=Mathf.Lerp(lastTwist,twist,blend);
        lean=lastLean=Mathf.Lerp(lastLean,lean,blend);
        var pelvis=U*height;
        root.Position=Ground(f.Position,f.Height+leap*1.45f+.14f*dash+.33f*fall);
        root.Rotation=P(0,yaw,fall*1.49f);
        shadow.Position=Ground(f.Position);
        var basis=Basis.FromEuler(P(lean,twist,dash*.27f));
        if(Inertia!=default)
        {
            var axis=root.Basis.Inverse()*U.Cross(new Vector3(Inertia.X,0,Inertia.Y));
            basis=new Basis(axis.Normalized(),Inertia.Length())*basis;
        }
        torso.Transform=new(basis,pelvis);
        head.Position=pelvis+basis*U*.973f;
        head.Rotation=P(-.18f+lean*.57f,twist*.34f,.09f*stride);
        halo.Visible=rival;
        halo.Position=head.Position-Z*.27f+U*.11f;
        halo.Rotation=P(1.13f,0,0);
        hem.Visible=empowered;
        hem.Position=U*.04f;
        hem.Rotation=U*time*2;
        shards.Visible=empowered;
        shards.Position=U*(.05f+.035f*Sin(time*9));
        armour.Emission=new Color(rival?"ff7297":"77deff")*(f.Flash*.065f+(empowered?.13f:0));

        float angle=-.78f-.73f*run+.19f*stride;
        float elevation=rival?.42f:-.27f;
        if(striking)
        {
            angle=Mathf.Lerp(angle,sign*(-1.88f+snap*3.44f),wind*(1-recover));
            elevation=Mathf.Lerp(elevation,.28f-.48f*snap,wind*(1-recover));
            if(action is Act.Lift or Act.Smash)
            {
                float up=action==Act.Lift?snap:1-snap;
                angle=Mathf.Lerp(angle,-.43f+.7f*snap,wind*(1-recover));
                elevation=Mathf.Lerp(elevation,-.4f+1.82f*up,wind*(1-recover));
            }
            if(action==Act.Thrust)
            {
                angle=Mathf.Lerp(angle,-.15f*(1-snap),wind*(1-recover));
                elevation=Mathf.Lerp(elevation,.11f-.21f*snap,wind*(1-recover));
            }
        }
        angle=Mathf.Lerp(angle,1.26f,guard)-dash*.95f;
        elevation=Mathf.Lerp(elevation,.83f,guard)+1.62f*awaken+.53f*feint;
        var blade=P(Sin(angle)*Cos(elevation),Sin(elevation),Cos(angle)*Cos(elevation));
        var hand=pelvis+P(-.52f+.28f*follow,.22f+.11f*stride,.49f-.37f*run)+blade*.23f;
        hand+=U*(guard*.11f+awaken*.71f+leap*.34f)+Z*(.37f*follow-.32f*load);
        hand=hand.Lerp(pelvis+P(-.49f,.41f,.59f),guard);
        var wide=P(Cos(angle),0,-Sin(angle));
        var socketA=pelvis+basis*P(-.386f,.54f,0);
        hand=socketA+(hand-socketA).LimitLength(.848f);
        var gripBasis=new Basis(wide,blade,wide.Cross(blade)).Rotated(blade,1.02f+load*.36f-follow*.49f);
        gripBasis=lastGrip=lastGrip.Slerp(gripBasis,blend).Orthonormalized();
        hand=lastHand=lastHand.Lerp(hand,blend);
        blade=gripBasis.Y;
        weapon.Transform=new(gripBasis,hand);
        for(int j=0;j<2;j++)
        {
            int s=j*2-1;
            Vector3 foot=P(s*(.24f+.115f*load),.185f+run*.33f*Max(0,s*Cos(cycle)),s*(.14f-.54f*follow))+stepDir*(s*stride*.48f);
            foot+=P(s*.12f,.35f,-.37f)*(leap+stun)+P(0,j*.22f,s*.57f)*dash;
            boot[j].Position=foot;
            boot[j].Rotation=P(run*.5f*Max(0,-stride*s),s*.17f,0);
            Limb(hip[j],shin[j],pelvis+X*s*.17f,foot,P(s*.32f,0,1),.58f,.52f);
            var socket=pelvis+basis*P(.386f*s,.54f,0);
            shoulder[j].Position=socket;
            shoulder[j].Rotation=P(-load*.21f,twist*.62f,s*(.12f+.21f*load));
            var palm=j==0?hand:pelvis+P(.59f,.24f-.16f*stride,.4f-.43f*stride)+P(-.32f,.35f,.48f)*aim;
            if(j==1 && (rival || striking))palm=palm.Lerp(hand-blade*.31f,rival?.94f:wind*(1-recover));
            palm=socket+(palm-socket).LimitLength(.851f);
            fist[j].Position=palm;
            Limb(arm[j],cuff[j],socket,palm,P(s*.79f,-1,-.77f),.438f,.41f);
        }
        for(int j=0;j<5;j++)
        {
            var point=pelvis+basis*P((j-2)*.148f,.64f,-.265f);
            if(rival)point=pelvis+basis*P((j-2)*.115f,.04f,-.157f);
            for(int k=0;k<5;k++)
            {
                cape[j,k].Visible=!rival || (k<3 && j!=2);
                float wave=Sin(time*6-k*.76f+j*.52f);
                float trail=(rival?.54f:.28f)+.47f*run+.82f*dash+.44f*follow+.12f*k+.13f*wave;
                var dir=P((j-2)*.11f+.18f*wave-.31f*twist,-Cos(trail),-Sin(trail)).Normalized();
                var across=dir.Cross(-Z).LengthSquared()>.003f?X.Slide(dir).Normalized():X;
                cape[j,k].Transform=new(new Basis(across,dir,across.Cross(dir)),point);
                point+=dir*.305f;
            }
        }
        var anchor=fist[1].Position;
        for(int j=0;j<links.Length;j++)
        {
            var a=j*.33f+time*2;
            links[j].Visible=!rival && !linked;
            links[j].Position=anchor+P(.16f*Cos(a),-.065f*j,.17f*Sin(a)-.059f*j*run);
            links[j].Rotation=P(PI/2,a+j*PI/2,0);
        }
    }
}
