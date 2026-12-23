using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Cache one parsed GLB per kit in a scene. Duplicates share meshes and animation
// resources. The player, skeleton, pose and impact material remain per-instance.
internal sealed class RigBank : IDisposable
{
    readonly Dictionary<Kind,Node3D> templates=[];
    readonly Dictionary<Kind,Stride> strides=[];
    readonly Shader enamel=new(){Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://kael.gdshader"))};
    readonly Shader moonlit=new(){Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://night.gdshader"))};
    readonly Shader outline=new(){Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://outline.gdshader"))};
    readonly ImageTexture shade=Pixels.Shade();

    internal Shader Skin=>enamel;
    internal Texture2D Contact=>shade;
    internal Node3D Prepare(Kind kind)
    {
        if(!templates.TryGetValue(kind,out var model))
        {
            using var doc=new GltfDocument();
            using var state=new GltfState();
            var err=doc.AppendFromFile($"res://models/{kind}.glb",state);
            if(err!=Error.Ok)throw new System.IO.IOException($"{kind}.glb: {err}");
            model=(Node3D)doc.GenerateScene(state,60,false,false);
            templates.Add(kind,model);
        }
        return model;
    }
    public Body Create(Node3D world,Kind kind)
    {
        var copy=(Node3D)Prepare(kind).Duplicate(0);
        world.AddChild(copy);
        var shadow=new Node3D();world.AddChild(shadow);
        Pixels.Shadow(shadow,shade,Vector3.Zero,1.1f);
        var body=new Body(copy,shadow,Catalog.Sheeted(kind)?moonlit:enamel,kind,strides);
        if(Catalog.Sheeted(kind))body.Ink(outline);
        return body;
    }
    public void Dispose()
    {
        foreach(var node in templates.Values)node.Free();
        templates.Clear();
        enamel.Dispose();moonlit.Dispose();outline.Dispose();
    }
}

internal sealed partial class Body
{
    readonly Skeleton3D rig;
    readonly AnimationPlayer player;
    readonly ShaderMaterial finish=new();
    // Set as soon as a landscape with a sun exists.
    internal static bool OutOfDoors;
    readonly Transform3D[] previousPose;
    ShaderMaterial? contour;
    readonly Node3D model,shadow;
    readonly MeshInstance3D? shard,chain;
    readonly Kind kind;
    readonly int hand,weapon;
    readonly int[] carillon=[];
    readonly int spareHand;
    internal int held=2;
    int transition,transitionTime,oldFrame=-1,stopAt=-1000,brokenAt=-1000;
    string stopped="BrakeL";
    public void Interrupt(int t)=>brokenAt=t;
    float direction,gait;
    string clip="";
    V oldPosition;
    Transform3D Tool=>rig.GlobalTransform*rig.GetBoneGlobalPose(weapon);
    internal Vector3 RootPosition=>model.GlobalPosition;
    public Vector3 Grip=>Tool.Origin;
    internal Vector3 Chime(int index)=>rig.ToGlobal(rig.GetBoneGlobalPose(carillon[index]).Origin);
    internal Transform3D Baton(int side)=>rig.GlobalTransform*rig.GetBoneGlobalPose(carillon[side+4]);
    internal Vector3 BatonTip(int side)
    {
        Transform3D stem=Baton(side);
        return stem.Origin+stem.Basis.Y*.665f;
    }
    public Vector3 Quartz=>Grip+Tool.Basis.Y*1.146f;
    public Vector3 Heel=>Grip-Tool.Basis.Y*1.105f;
    public Vector3 Tip=>Grip+Tool.Basis.Y*(kind==Kind.Kael?(shard!.Visible?2.75f:1.99f):kind==Kind.Orren?2.07f:kind==Kind.Nyra?1.3f:kind==Kind.Thessa?1.4f:kind==Kind.Tamo?.59f:1.57f);
    public Vector3 Hand=>rig.ToGlobal(rig.GetBoneGlobalPose(hand).Origin);
    public string Clip=>clip;
    internal double ClipTime=>player.CurrentAnimationPosition*60;
    public Body(Node3D node,Node3D shadow,Shader shader,Kind kind,Dictionary<Kind,Stride> strides)
    {
        model=node;this.kind=kind;this.shadow=shadow;
        rig=(Skeleton3D)model.FindChildren("*","Skeleton3D",true,false)[0];
        player=(AnimationPlayer)model.FindChildren("*","AnimationPlayer",true,false)[0];
        player.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        if(!strides.TryGetValue(kind,out var steps))strides[kind]=steps=new Stride(rig,player);
        stride=steps;rigToModel=node.GlobalTransform.AffineInverse()*rig.GlobalTransform;
        bool kael=kind==Kind.Kael;
        previousPose=new Transform3D[rig.GetBoneCount()];
        spareHand=rig.FindBone("WeaponL");
        weapon=rig.FindBone(kael?"Fang":kind==Kind.Liora?"WeaponL":"WeaponR");
        hand=rig.FindBone("HandL");
        if(weapon<0 || hand<0)throw new InvalidOperationException($"Missing hand sockets for {kind}");
        MeshInstance3D Part(string name)=>(MeshInstance3D)model.FindChild(name,true,false);
        var body=Part(kael?"Knight":"Traveller");
        var paint=(StandardMaterial3D)body.GetActiveMaterial(0);
        finish.Shader=shader;
        finish.SetShaderParameter("atlas",paint.AlbedoTexture);
        finish.SetShaderParameter("sunlit",OutOfDoors?1f:0f);
        body.MaterialOverride=finish;
        if(kind==Kind.Liora)Fletch();
        if(kind==Kind.Sera)
        {
            carillon=[rig.FindBone("ChimeR0"),rig.FindBone("ChimeR1"),rig.FindBone("ChimeL0"),
                rig.FindBone("ChimeL1"),rig.FindBone("WeaponR"),rig.FindBone("WeaponL")];
            foreach(int id in carillon)
                if(id<0)throw new InvalidOperationException("Missing bell or baton");
        }
        if(kael)
        {
            shard=Part("Restored");chain=Part("Shackle");
            shard.MaterialOverride=chain.MaterialOverride=finish;
        }
        string[] gestures=Catalog.Sheeted(kind)?Techniques(kind):["Art0","Art1","Art2","Art3","Art4","Art5"];
        foreach(string name in (string[])["Idle","Run","Hurt","Fall","Sit","Song","Wave","Point","Pose","Dash","Reverse",
            "BrakeL","BrakeR","Break","Flinch","Work0","Work1","Work2",..gestures])
            if(!player.HasAnimation(name))throw new InvalidOperationException($"Missing {name} for {kind}");
    }
    static string[] Techniques(Kind kind)=>kind==Kind.Nyra?
        [..nightClips,"Critical","Pounce","Recall","Swap","Zip","Fetch","Sling","Midair","Riposte"]:
        [..spellClips,"Lance","Jet","Gird","Sunder","Drink","Discharge","HoldEmber","HoldFlood","HoldRock","HoldOrbs","HoldWall","HoldBlaze"];
    internal void Ink(Shader hull)
    {
        contour=new ShaderMaterial{Shader=hull};
        finish.NextPass=contour;
    }
    // Nyra and Thessa name every clip after its art. These are the keys at
    // which each strike lands, see CONTACT in art/heroes/moves.py, elements.py.
    static int Contact(string clip)=>clip switch
    {
        "Basic" or "Reverse" or "Cut" or "Arc" or "Hook" or "Steal"=>6,"Critical" or "Pounce" or "Dark"=>8,"Shade" or "Mirror"=>7,"Zip"=>9,
        "Fetch" or "Sling"=>12,"Recall" or "Venom"=>3,"Swap"=>2,"Rift"=>34,"Dance"=>4,_=>0
    };
    static int Release(string clip)=>clip switch
    {
        "Basic" or "Reverse" or "Spring" or "Gale" or "Drink"=>6,"Lance" or "Jet" or "Gird" or "Ember" or "Flood" or "Rock" or "Orbs" or "Bulwark" or "Blaze" or "Bolt" or "Vortex"=>8,"Shell" or "Sunder"=>5,"Concord"=>18,_=>0
    };
    static bool Thrown(Unit u,int t)=>Battle.Flying(u) && u.LastCast is >=Slot.Q and <=Slot.S && u.LastCast!=u.Action.Slot && t-u.Contact is >=0 and <12;
    // Both sheets count their arts from zero, so the class decides the name.
    static readonly string[] nightClips=["Cut","Shade","Hook","Rift","Dance","Veil","Dark","Parry","Steal","Venom"],
        spellClips=["Ember","Flood","Rock","Concord","Orbs","Gale","Spring","Bulwark","Blaze","Bolt","Vortex","Shell"];
    static string Clipped(Kind kind,Art art)
    {
        var names=kind==Kind.Nyra?nightClips:spellClips;
        return (int)art<names.Length?names[(int)art]:"Idle";
    }
    static string Moonstep(Unit u,ActionState a,int t)
    {
        if(a.Slot==Slot.Basic)return a.Step switch {ActionStep.Lunge=>"Pounce",ActionStep.Third=>"Critical",ActionStep.Second=>"Reverse",_=>"Basic"};
        if(Thrown(u,t))return "Midair";
        var art=Battle.Casting(u);
        bool held=a.Charge>=Battle.TapTime;
        return (art,a.Step) switch
        {
            (Art.Cut,ActionStep.Follow)=>"Recall",(Art.Shade,ActionStep.Follow)=>"Swap",
            (Art.Cut,_) when held=>"Arc",(Art.Shade,_) when held=>"Mirror",(Art.Parry,ActionStep.Counter)=>"Riposte",
            (Art.Hook,ActionStep.Swat)=>"Zip",(Art.Hook,ActionStep.Lunge)=>"Fetch",(Art.Hook,ActionStep.Retreat)=>"Sling",
            _=>Clipped(Kind.Nyra,art)
        };
    }
    // Stretch the lead to the real wind-up. The blade lands on the tick at
    // every level of dexterity.
    double Paced(ActionState a,int ticks)
    {
        double length=player.CurrentAnimationLength*60;
        int contact=kind==Kind.Thessa?Release(clip):Contact(clip),lead=Math.Max(1,a.Impact-a.Start);
        if(contact==0 || a.Impact<=a.Start)return length*Math.Clamp(ticks/(double)Math.Max(1,a.Duration),0,1);
        // A held spell has already wound up. Its release starts from there.
        double from=a.Slot==Slot.Basic || (a.Charge&127)==0?0:kind==Kind.Thessa?5:a.Charge>=Battle.TapTime?3:0;
        if(ticks<=lead)return from+ticks*(contact-from)/lead;
        double rate=Math.Clamp((length-contact)/Math.Max(1,a.Duration-lead),.8,1.7);
        return contact+(ticks-lead)*rate;
    }
    static string Spellstep(Unit u,ActionState a)
    {
        if(a.Slot==Slot.Basic)return (u.Swing&1)==0?"Basic":"Reverse";
        var art=Battle.Casting(u);
        bool held=(a.Charge&127)>0;
        return art switch
        {
            Art.Ember when held=>"Lance",Art.Flood when held=>"Jet",
            Art.Rock when a.Step==ActionStep.Follow=>"Sunder",Art.Rock when held=>"Gird",
            Art.Orbs when a.Target==u.Id=>"Drink",_=>Clipped(Kind.Thessa,art)
        };
    }
    static string Gathered(Kind kind,Art art)=>kind==Kind.Nyra?art==Art.Cut?"HoldCut":"HoldShade":art switch
    {
        Art.Ember=>"HoldEmber",Art.Flood=>"HoldFlood",Art.Rock=>"HoldRock",Art.Orbs=>"HoldOrbs",Art.Bulwark=>"HoldWall",_=>"HoldBlaze"
    };
    // Up to full power along the clip, then its last part over and over.
    static double Held(Unit u,int t)
    {
        int age=t-u.DrawFrom,full=u.Kind==Kind.Nyra?24:Battle.FullAt(u);
        return age<full?age*48.0/full:48+(age-full)%72;
    }
    // The second press of the lightning costs no action, only a gesture.
    int snapped=-1000;
    // A charged pool strikes later. She moved when the key went down.
    public void Snap(int t,bool late=false){if(!late || t-snapped!=Battle.ShockDelay)snapped=t;}
    string Select(Unit u,int t,bool moving,string gesture)
    {
        if(u.Hp<=0)return "Fall";
        if(u.Stunned>t)return t>=brokenAt && t-brokenAt<75?"Break":"Hurt";
        var a=u.Action;
        if(kind==Kind.Liora)
        {
            if(u.DrawFrom>0)return "Draw";
            if(a is {Slot:Slot.E,Step:ActionStep.Airshot})return "Q";
        }
        if(Catalog.Sheeted(kind) && a.Ready)
        {
            if(u.Holding!=Slot.None && t>=u.DrawFrom && Battle.Skilled(u,u.Holding) is var wish && wish!=Art.None)return Gathered(kind,wish);
            if(t-snapped is >=0 and <18)return "Discharge";
        }
        if(a.Ready)
        {
            if(kind==Kind.Kael && u.Guard>t)return "Art3";
            if(moving)return "Run";
            if(gesture.Length>0)return gesture;
            if(t>=u.LastHit && t-u.LastHit<13)return "Flinch";
            if(clip=="Run")
            {
                stopped=gait is >=.43f and <.93f?"BrakeL":"BrakeR";
                stopAt=t;
            }
            return t-stopAt is >=0 and <14 && (clip=="Run" || clip==stopped)?stopped:"Idle";
        }
        if(a.Slot==Slot.Dodge)return "Dash";
        if(kind==Kind.Nyra)return Moonstep(u,a,t);
        if(kind==Kind.Thessa)return Spellstep(u,a);
        if(kind==Kind.Kael)
        {
            if(a.Slot==Slot.Basic)return a.Step==ActionStep.Second?"Rake":"Nick";
            if(a is {Slot:Slot.Q,Step:ActionStep.First,Charge:100})return "Rush";
            if(a.Step==ActionStep.Follow)
            {
                if(a.Slot==Slot.R)return "Verdict";
                if(a.Slot==Slot.W || u.Build.Technique(a.Slot)==1)return "Reply";
                if(u.Build.Technique(a.Slot)==2)return "Return";
            }
        }
        if(a.Slot==Slot.Basic && a.Step==ActionStep.Second)return "Reverse";
        if(a.Slot is Slot.D or Slot.F)return "Art"+u.Build.Technique(a.Slot);
        if(kind==Kind.Kael)return a.Slot switch {
            Slot.Q=>a.Step switch {ActionStep.Second=>"Reverse",ActionStep.Third=>"Lift",ActionStep.Follow=>"Thrust",_=>"Cut"},
            Slot.W=>a.Step==ActionStep.Counter?"Counter":"Parry",
            Slot.E=>a.Step==ActionStep.Follow?"Reel":"Hook",
            Slot.R=>"Awaken",
            _=>"Idle"
        };
        if(kind==Kind.Iven)
        {
            if(a.Slot==Slot.Q && a.Step==ActionStep.Follow)return "Echo";
            if(a.Slot==Slot.E && a.Step==ActionStep.Follow)return "Rewind";
            if(a.Slot==Slot.R)
            {
                if(a.Step==ActionStep.Follow)return "Collapse";
                if(u.Build.B==4)return "Tide";
                if(u.Build.C==4)return "Shelter";
            }
        }
        if(kind==Kind.Sera)
        {
            if(a.Slot==Slot.E && a.Step==ActionStep.Follow)return "Recall";
            if(a.Slot==Slot.R)return u.Build switch { {A:4}=>"Dawn",{B:4}=>"Silence",{C:4}=>"Pilgrim",_=>"R" };
        }
        if(kind==Kind.Fenna && a.Slot==Slot.R && (u.Build.B==4 || u.Build.C==4))return "Watch";
        return a.Slot switch {
            Slot.Basic=>"Basic",Slot.Q=>"Q",Slot.W=>"W",Slot.E=>"E",Slot.R=>"R",
            _=>"Idle"
        };
    }

    public void Phantom()
    {
        finish.NextPass=null;
        finish.Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_prepass_alpha;
            uniform float charge;
            uniform float impact;
            uniform float focus = 1.0;
            void fragment(){
                float edge = pow(1.0 - abs(dot(normalize(NORMAL), VIEW)), 2.2);
                float ceiling = smoothstep(-1.0,1.0,NORMAL.y);
                vec3 core = mix(vec3(.006,.008,.02), vec3(.045,.06,.13),ceiling);
                ALBEDO=mix(core,vec3(.55,.74,1.),edge);
                ALPHA=clamp(.74*focus + edge*.25,.0,.98);
            }
            """};
    }
    int colors;
    public void Emblem(int value)
    {
        if(value==colors)return;
        colors=value;finish.SetShaderParameter("crest",value);contour?.SetShaderParameter("crest",value);
    }
    public void Intensity(float amount)=>finish.SetShaderParameter("focus",amount);
    public void Pose(Unit u,int t,bool linked=false,string gesture="",int gestureTick=0,
        float elevation=0,bool fast=false,bool teleport=false)
    {
        bool reset=clip=="" || teleport;
        var heading=Atan2(u.Face.X,u.Face.Y);
        if(reset){oldPosition=u.At;gait=0;stopAt=-1000;clip="";if(t<brokenAt)brokenAt=-1000;}
        V groundStep=u.At-oldPosition;
        float travel=groundStep.Length();
        oldPosition=u.At;
        var next=Select(u,t,travel>.001f,gesture);
        var a=u.Action;
        var ticks=Math.Clamp(Accent(u,t)-a.Start,0,a.Duration);
        bool draw=next is "Draw" or "Discharge" || next.StartsWith("Hold",StringComparison.Ordinal);
        bool airborne=kind==Kind.Liora && a.Slot==Slot.E && next is "Draw" or "Q";
        if(airborne && !draw && (airRelease<a.Start || airRelease>t))airRelease=t;
        bool writing=kind is Kind.Iven or Kind.Sera && a.Slot is Slot.Q or Slot.W;
        bool mobileSong=kind==Kind.Sera && a.Slot==Slot.R && u.Build.C==4;
        bool recovery=(a.Landed || writing || mobileSong) && a.Direction!=default && (Battle.FreeFeet(u,t) || mobileSong);
        if(recovery && !draw)heading=Atan2(a.Direction.X,a.Direction.Y);
        if(writing && a.Step!=ActionStep.Follow && V.DistanceSquared(a.Origin,a.Goal)>1)
        {
            var target=a.Goal-u.At;
            heading=Atan2(target.X,target.Y);
        }
        // Cover a full reversal before an aimed hit, but don't spin through
        // the entire arc in the first drawn pose.
        float turn=Mathf.AngleDifference(direction,heading);
        float rate=draw?.84f:a.Ready?.48f:a.Impact-t>=3?.91f:1.16f;
        direction=reset || airborne && !draw || !a.Ready && t==a.Impact?heading:
            direction+Math.Clamp(turn*(a.Ready && !draw?.45f:.84f),-rate,rate);
        float fall=u.Hp<=0?Mathf.SmoothStep(3,34,t-u.LostAt):0;
        float flash=Math.Clamp(1-(t-u.LastHit)/9f,0,1);
        bool railing=gesture=="Sit" && Abs(u.At.X-Province.River(u.At.Y))<2.89f &&
            (Abs(Abs(u.At.Y)-1.66f)<.34f || Abs(Abs(u.At.Y-10)-1.3f)<.25f);
        model.Position=Clearing.Ground(u.At,elevation+.28f*fall+(railing?.68f:0));
        model.Rotation=new Vector3(-flash*.068f,direction,fall*1.52f);
        shadow.Position=Clearing.Ground(u.At,.048f);
        if(chain!=null)chain.Visible=!linked && next is not ("Verdict" or "Reel" or "Hook" or "Return");
        finish.SetShaderParameter("charge",u.Empowered>t || Battle.Casting(u) is Art.Rift or Art.Concord || a.Slot==Slot.R && !Catalog.Sheeted(kind)?1f:0f);
        finish.SetShaderParameter("impact",flash*.55f);
        if(kind==Kind.Nyra)
        {
            int edge=u.Build.Rank(Art.Edge);
            float ghost=u.Invisible<=t?0:u.Revealed>t?.35f:1;
            finish.SetShaderParameter("ghost",ghost);
            finish.NextPass=ghost>.5f?null:contour;
            finish.SetShaderParameter("honed",edge>=10?2f:edge>=5?1f:0f);
            finish.SetShaderParameter("moon",u.Ambush>t?1f:Math.Clamp((u.CritMeter+u.Traits.Crit)/100,0,1));
            contour?.SetShaderParameter("impact",flash);
        }
        if(kind==Kind.Thessa)
        {
            // The silhouette glows in the element she holds.
            Color hue=u.Frozen>t?new(.75f,.95f,1f):!a.Ready && a.Slot!=Slot.Dodge?SpellArt.Hold(u,a):new(.3f,.44f,.62f);
            finish.SetShaderParameter("rim",new Vector3(hue.R,hue.G,hue.B));
            finish.SetShaderParameter("moon",Math.Clamp((u.CritMeter+u.Traits.Crit)/100,0,1));
            contour?.SetShaderParameter("impact",flash);
        }
        if(next!=clip || reset || !a.Ready && a.Start!=oldFrame)
        {
            for(int i=0;i<previousPose.Length;i++)previousPose[i]=rig.GetBonePose(i);
            transitionTime=next=="Song" || next=="Idle" && clip=="Song"?12:
                next is "Run" or "Idle"?6:next is "Flinch" or "Break"?2:3;
            transition=reset || fast || airborne?0:transitionTime;
            clip=next;player.Play(clip);
        }
        oldFrame=a.Start;
        if(clip=="Run")gait=(gait+travel/2.32f)%1;
        double frame=clip switch {
            "Run"=>gait*24,"Idle"=>(t+17*u.Id)%150,
            "BrakeL" or "BrakeR"=>Math.Clamp(t-stopAt,0,14),
            "Flinch"=>Math.Clamp(t-u.LastHit,0,13),
            "Break"=>t-brokenAt<9?t-brokenAt:Math.Clamp(17+t-u.Stunned,9,16),
            "Hurt"=>Math.Clamp(17+t-u.Stunned,4,16), "Fall"=>Math.Clamp(t-u.LostAt,0,42),
            "Song"=>gestureTick%Realm.Bar,
            "Sit" or "Wave" or "Pose" or "Point"=>gestureTick,
            "Art3" when kind==Kind.Kael && u.Guard>t=>Math.Min(6,a.Ready?6:ticks),
            "Reply" or "Return"=>ticks,
            "Dash"=>14*a.Fraction(t),
            "Draw"=>Math.Clamp(u.Gauge*.42,0,42),
            "Discharge"=>t-snapped,
            _ when Catalog.Sheeted(kind) && a.Ready && draw=>Held(u,t),
            "Q" when airborne=>6+Math.Clamp(t-airRelease,0,18),
            "Q" when kind==Kind.Liora && a.Charge>=75 && a.Duration==24 && ticks<6=>3.0+ticks*.42,
            "Q" when kind==Kind.Liora && a.Duration==15=>ticks<=5?ticks*6/5f:6+(ticks-5)*18/10f,
            "R" when kind==Kind.Liora && a.Duration==90=>ticks<=69?ticks*51/69f:51+(ticks-69)*23/21f,
            "R" when kind==Kind.Orren && u.Build.B==4=>ticks<=32?ticks*25/32f:25+(ticks-32)*23/16f,
            "R" when kind==Kind.Tamo && a.Duration==58=>ticks<=39?ticks*27/39f:27+(ticks-39)*20/19f,
            "Work0" or "Work1" or "Work2"=>Math.Clamp(gestureTick,0,60),
            "Midair"=>Math.Clamp(t-u.Contact,0,20),
            _ when Catalog.Sheeted(kind) && !a.Ready=>Paced(a,ticks),
            _ when a.Slot is Slot.D or Slot.F=>player.CurrentAnimationLength*60*a.Fraction(t),
            _=>ticks
        };
        player.Seek(Math.Min(frame/60,player.CurrentAnimationLength),true);
        if(transition>0)
        {
            float weight=Mathf.SmoothStep(0,1,1-(--transition)/(float)transitionTime);
            for(int i=0;i<previousPose.Length;i++)
                rig.SetBonePose(i,previousPose[i].InterpolateWith(rig.GetBonePose(i),weight));
        }
        if(kind==Kind.Nyra)
        {
            // A thrown blade is really gone from her hand until it returns.
            int far=spareHand;
            if(far>=0)rig.SetBonePoseScale(far,Vector3.One*(held<2?.001f:1));
            rig.SetBonePoseScale(weapon,Vector3.One*(held<1?.001f:1));
        }
        if(airborne)
        {
            var gap=Mathf.AngleDifference(direction,Atan2(a.Direction.X,a.Direction.Y));
            float twist=Math.Clamp(gap,-1.02f,1.02f)*Sin(PI*a.Fraction(t));
            var yaw=new Transform3D(new Basis(Vector3.Up,twist),Vector3.Zero);
            stride.Leap(rig,t-a.Start,rigToModel.AffineInverse()*yaw*rigToModel);
            load=0;walkingCast=false;
        }
        else Footing(groundStep,travel,draw || recovery,next=="Run",t,reset);
        if(kind==Kind.Kael)Assemble(u,t);
        if(kind==Kind.Liora)ArrowPose(u,t);
    }
}

internal sealed partial class Puppet
{
    public readonly Node3D Parent=new();
    public readonly Kind Kind;
    public readonly Body? Body;
    readonly Champion? trainer;
    readonly Critter? creature;
    public float Fold=>creature?.Fold??0;
    internal Vector3 Bill=>creature!.BeakPoint;
    internal Vector3 Lure=>creature!.LurePoint;
    readonly Fighter pose=new(default,V.UnitX,1000);
    public readonly Queue<(Vector3 Grip,Vector3 Tip,int Born,int Contact)> Trail=[];
    internal readonly record struct Duet(Vector3 Right,Vector3 R,Vector3 Left,Vector3 L,int Tick);
    internal readonly Queue<Duet> Staves=[];
    int last=-1,launched,lift;
    bool carried;
    // How far the name plate has to follow the figure up.
    internal float Risen(int t)=>carried && t-launched<lift?SpellArt.Crest(t-launched):0;

    public Puppet(Node3D world,RigBank bank,Kind kind)
    {
        world.AddChild(Parent);
        Kind=kind;
        if(Catalog.Playable(kind))Body=bank.Create(Parent,kind);
        else if(kind is Kind.Lynx or Kind.Turret || Species.All.ContainsKey(kind))creature=new Critter(Parent,kind);
        else trainer=new Champion(Parent,true);
    }
    // Up in eight ticks, a held breath in front of the moon, down in six.
    static float Skyward(int t)
    {
        float up=Math.Clamp(t/(float)Battle.LeapRise,0,1),down=Math.Clamp((t-Battle.LeapTime+6)/6f,0,1);
        return 4.6f*(1-(1-up)*(1-up))*(1-down*down)+.25f*Sin(PI*Math.Clamp((t-Battle.LeapRise)/18f,0,1));
    }
    public void Launch(int now,int duration,bool onWater=false){launched=now;lift=duration;carried=onWater;}
    public void Update(Unit u,int t,bool link,string gesture="",int gestureTick=0,bool distant=false)
    {
        float leap=Kind==Kind.Nyra && Battle.Casting(u)==Art.Rift && !u.Action.Landed?Skyward(t-u.Action.Start):
            Kind==Kind.Nyra && u.Action is {Step:ActionStep.Retreat,Landed:false} over && Battle.Flying(u)?1.1f*Sin(PI*Math.Clamp((t-over.Start)/(float)Math.Max(1,over.Impact-over.Start),0,1)):0;
        float height=leap>0?leap:lift>0 && t-launched<lift?carried?Risen(t):1.27f*Sin(PI*(t-launched)/lift):0;
        bool reset=last<0 || t<last || t-last>14;
        var a=u.Action;
        var recoil=Impulse(u,t);
        if(Body!=null)
        {
            Body.Pose(u,t,link,gesture,gestureTick,height,distant,reset);
            Body.TakeWeight(recoil);
            if(reset){Trail.Clear();Staves.Clear();}
            if(Kind==Kind.Sera)
            {
                if(t!=last && !distant && !a.Ready && a.Slot!=Slot.Dodge)
                    Staves.Enqueue(new(Body.Baton(0).Origin,Body.BatonTip(0),Body.Baton(1).Origin,Body.BatonTip(1),t));
                while(Staves.Count>0 && t-Staves.Peek().Tick>6)Staves.Dequeue();
            }
            if(t!=last && !distant && a.Slot!=Slot.None && Abs(t-a.Impact)<=5 &&
                (Kind==Kind.Kael && Body.Clip is "Nick" or "Rake" or "Rush" or "Reply" or "Verdict" or "Cut" or "Reverse" or "Lift" or "Counter" or "Thrust" or "Art4" ||
                Kind==Kind.Iven && a.Slot is Slot.Basic or Slot.Q or Slot.W or Slot.E or Slot.R or Slot.D or Slot.F ||
                Kind==Kind.Nyra && a.Slot!=Slot.Dodge ||
                Kind is Kind.Orren or Kind.Fenna && a.Slot is Slot.Basic or Slot.Q))
                Trail.Enqueue(Kind==Kind.Iven && a.Slot==Slot.Q && a.Step==ActionStep.Follow?
                    (Body.Grip,Body.Hand,t,a.Impact):(Body.Grip,Kind==Kind.Iven?Body.Quartz:Body.Tip,t,a.Impact));
            while(Trail.Count>0 && t-Trail.Peek().Born>7)Trail.Dequeue();
        }
        else if(creature!=null){creature.Pose(u,t,height,reset);creature.TakeWeight(recoil);}
        else
        {
            pose.Position=u.At;pose.Face=u.Face;pose.Health=u.Hp;
            pose.Action=!u.Alive?Act.Down:u.Stunned>t?Act.Stun:a.Ready?Act.Idle:Act.Thrust;
            pose.Frame=a.Ready?0:t-a.Start;pose.Flash=Math.Clamp(9+u.LastHit-t,0,9);
            pose.Motion=a.Ready?default:new(a.Impact-a.Start,a.Duration,6.9f,.85f,86);
            trainer!.Inertia=recoil;
            trainer.Pose(pose,t/60f,false,false,reset);
            Parent.Position=Vector3.Up*height;
        }
        last=t;
    }
}
