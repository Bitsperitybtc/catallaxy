using Godot;
using System;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy;

// Both models see identical combat frames. The movement of the two parents
// cancels the run's forward displacement so the camera stays on the feet.
public partial class Atelier: Node3D
{
    readonly Node3D left=new(),right=new();
    readonly Fighter pose=new(default,V.UnitY,560);
    readonly Camera3D lens=new(){Projection=Camera3D.ProjectionType.Orthogonal,Size=4.56f};
    const int Duration=684;
    ICombatant oldModel=null!,newModel=null!;
    readonly Caption caption=new();
    int tick;
    bool paused,verify;
    int contacts;
    string? captures;

    public override void _Ready()
    {
        var args=OS.GetCmdlineUserArgs();
        verify=Array.IndexOf(args,"--verify-kael")>=0;
        int at=Array.IndexOf(args,"--stills");
        if(at>=0){captures=args[at+1];RenderingServer.FramePostDraw+=Still;}
        AddChild(lens);
        lens.Position=new(0,6.09f,16);
        lens.LookAt(new(0,1.34f,0));
        AddChild(new WorldEnvironment{Environment=new Godot.Environment{
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new("091421"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("b5c8ef"),AmbientLightEnergy=.47f}});
        AddChild(new DirectionalLight3D{RotationDegrees=new(-48,-34,0),LightEnergy=.51f,LightColor=new("fff0d3")});
        var backdrop=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled;
            void fragment(){
                vec2 p = UV - 0.5;
                p.x *= 1.7778;
                float r = length(vec2(abs(p.x)-.44,p.y));
                ALBEDO=mix(vec3(.032,.056,.099),vec3(.152,.255,.327),exp(-r*r*11.));
                ALBEDO+=0.012*fract(sin(dot(floor(FRAGCOORD.xy),vec2(12.9898,78.233)))*43758.);
            }
            """}};
        lens.AddChild(new MeshInstance3D{Position=new(0,0,-29),Mesh=new QuadMesh{Size=new(10.667f,6f)},MaterialOverride=backdrop});
        foreach(int sign in new[]{-1,1})
        {
            var g=new Geometry();
            g.Pole(new(0,-.153f,0),Vector3.Zero,1.36f,1.495f,new Color("192839"),112);
            g.Pole(new(0,-.164f,0),new(0,-.15f,0),1.37f,1.36f,new Color("a58357"),112);
            g.Build(this,false).Position=new(sign*2.08f,0,0);
            g=new Geometry();
            g.Ring(1.47f,1.49f,new Color("cfb581"),0,Tau,112);
            g.Ring(1.32f,1.329f,new Color("776249"),0,Tau,112);
            for(int j=0;j<48;j++)
                g.Ring(j%4==0?1.31f:1.393f,1.444f,new Color("907a54"),j*Tau/48,j*Tau/48+.012f,2);
            g.Build(this,false).Position=new(sign*2.08f,.003f,0);
        }
        AddChild(left);AddChild(right);
        oldModel=new Champion(left,false);
        newModel=new Kael(right);
        var ui=new CanvasLayer();
        AddChild(ui);ui.AddChild(caption);
        Snap();
    }
    void Still()
    {
        if(tick is not (8 or 120 or 276 or 386 or 446))return;
        if(GetViewport().GetTexture().GetImage().SavePng($"{captures}/pose-{tick}.png")!=Error.Ok)
            GetTree().Quit(1);
        else if(tick==446)GetTree().Quit();
    }
    public override void _ExitTree()
    {
        if(captures!=null)RenderingServer.FramePostDraw-=Still;
    }
    public override void _UnhandledInput(InputEvent evt)
    {
        if(evt is not InputEventKey{Pressed:true,Echo:false} k)return;
        if(k.Keycode==Key.Space)paused=!paused;
        if(k.Keycode==Key.Right){paused=true;Snap();}
        if(k.Keycode==Key.Escape)GetTree().Quit();
    }
    public override void _PhysicsProcess(double delta){if(!paused)Snap();}

    void Verify(int t)
    {
        if(!newModel.Grip.IsFinite() || !newModel.Edge.IsFinite() || !newModel.Hand.IsFinite())
            throw new InvalidOperationException($"Invalid Kael pose at {t}");
        if(pose.Motion.Damage>0 && pose.Frame==pose.Motion.Impact)
        {
            var axis=(newModel.Edge-newModel.Grip).Normalized();
            float forward=axis.Dot(Clearing.Ground(pose.Face));
            GD.Print($"{pose.Action} frame {pose.Frame} forward {forward:0.00}");
            if(forward<.8f)throw new InvalidOperationException($"Blade misaligned at {t}");
            contacts++;
        }
        if(t!=Duration-1)return;
        if(contacts!=7)throw new InvalidOperationException($"Missing Kael contact samples ({contacts})");
        GD.Print("KAEL_MOTION_OK");
        GetTree().Quit();
    }

    void Snap()
    {
        int t=tick;
        float heading=.26f+Tau*Mathf.SmoothStep(36,213,t)+.92f*Mathf.SmoothStep(220,262,t)
            -.52f*Mathf.SmoothStep(322,356,t)-.4f*Mathf.SmoothStep(601,676,t);
        pose.Face=new V(Sin(heading),Cos(heading));
        bool running=t>=238 && t<334;
        if(t==0)pose.Position=default;
        if(running)pose.Position+=pose.Face*.098f;
        pose.Idle();
        caption.Action=t<238?"Stand":t<334?"Lauf":"Bereitschaft";
        void Clip(int start,Act a,Motion motion,string label,int speed=1)
        {
            if(t<start || t>=start+motion.Duration*speed)return;
            pose.Begin(a,motion,pose.Face,pose.Position);
            pose.Frame=(t-start)/speed;
            caption.Action=label;
        }
        Clip(351,Act.Cut,new(10,26,3.15f,1.31f,61),"Spalthieb  /  50 %",2);
        Clip(413,Act.Reverse,new(9,24,3.3f,1.55f,68),"Rückschwung  /  50 %",2);
        Clip(465,Act.Lift,new(17,36,3.42f,1,92),"Aufwärtshieb  /  50 %",2);
        Clip(547,Act.Parry,new(0,30),"Parade");
        Clip(564,Act.Counter,new(9,26,3.95f,1.6f,102),"Konter");
        Clip(601,Act.Awaken,new(0,18),"Eidbruch");
        if(t>618)caption.Action="Eidbruch";
        lens.Size=4.56f+1.19f*Mathf.SmoothStep(36,80,t)-.47f*Mathf.SmoothStep(195,225,t)
            +.54f*Mathf.SmoothStep(321,351,t)-.29f*Mathf.SmoothStep(583,609,t);
        left.Position=-Clearing.Ground(pose.Position)+Vector3.Left*2.08f;
        right.Position=-Clearing.Ground(pose.Position)+Vector3.Right*2.08f;
        foreach(var c in new[]{oldModel,newModel})c.Pose(pose,t/60f,t>=601,false,t==0);
        if(verify)Verify(t);
        caption.QueueRedraw();
        tick=(tick+1)%Duration;
    }
}

public partial class Caption: Control
{
    internal string Action="";
    readonly SystemFont font=new(){FontNames=["Lato","DejaVu Sans"],FontWeight=700};
    public override void _Draw()
    {
        Color gold=new("dfc190"),white=new("e8ede8"),faded=new("829eab");
        void Text(string s,float x,float y,int size,Color c)=>DrawString(font,new Vector2(x-230,y),s,HorizontalAlignment.Center,460,size,c);
        Text("K  A  E  L     /     C  A  T  A  L  L  A  X  Y",720,47,19,gold);
        Text("V1",356,103,23,faded);Text("V2",1084,103,23,white);
        Text(Action,720,765,20,white);
        foreach(int s in new[]{-1,1})
        {
            DrawLine(new(720+s*210,40),new(720+s*425,40),new Color("756556"),1,true);
            DrawLine(new(720+s*155,758),new(720+s*407,758),new Color("756556"),1,true);
        }
    }
}
