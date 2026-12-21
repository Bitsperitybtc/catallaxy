using Godot;
using System;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal static class Options
{
    // Opening the Godot project and running the launcher share a single
    // entry. Keep it across scene changes, including returns to selection.
    static string[] start=Entry(OS.GetCmdlineUserArgs());
    static string[] args=start;
    static string[] Entry(string[] supplied)
    {
        foreach(var mode in supplied)
            if(mode is "--menu" or "--train" or "--solo" or "--join" or "--gallery" or "--study" or "--country" or
                "--compare" or "--legacy" or "--demo" or "--film" or "--capture" or "--v1")return supplied;
        return ["--menu",..supplied];
    }
    public static void Scene(params string[] flags)=>args=[..flags,..start];
    public static void MenuScene(string[] flags)
    {
        if(Array.IndexOf(start,"--menu")<0)
        {
            // A standalone practice can also enter the lesson board. Do not
            // keep forcing its original exercise after leaving the room.
            start=["--menu",..Array.FindAll(start,x=>x is not ("--train" or "--guard" or "--chain" or
                "--footwork" or "--master" or "--spar" or "--hunt"))];
        }
        Scene(flags);
    }
    public static bool Has(string key)=>Array.IndexOf(args,key)>=0;
    public static string Value(string key,string fallback="")
    {
        int i=Array.IndexOf(args,key);
        return i>=0 && i+1<args.Length?args[i+1]:fallback;
    }
    public static int Number(string key,int other=0)=>int.TryParse(Value(key),out var n)?n:other;
    public static Kind Hero=>Enum.TryParse<Kind>(Value("--hero"),true,out var k) && Catalog.Playable(k)?k:Kind.Kael;
}

internal partial class Gallery : Node3D
{
    readonly RigBank bank=new();
    readonly Camera3D lens=new(){Projection=Camera3D.ProjectionType.Orthogonal,Size=4.9f};
    readonly string folder=Options.Value("--portraits");
    Puppet? actor;
    Unit hero=null!;
    Label title=null!,caption=null!;
    int tick,action;
    Kind current=Options.Value("--figure") switch {"Lynx"=>Kind.Lynx,"Turret"=>Kind.Turret,_=>Options.Hero};
    readonly bool angles=Options.Has("--angles");
    bool paused;
    float heading=-.47f;
    public override void _Ready()
    {
        AddChild(lens);
        if(Options.Value("--wave-dir") is {Length:>0} folderPath)
        {
            SetPhysicsProcess(false);
            Sound.ExportCues(folderPath);
            Song.ExportCanon(folderPath);
            GetTree().Quit();
            return;
        }
        if(Options.Has("--motions"))
        {
            SetPhysicsProcess(false);
            try
            {
                for(int i=0;i<Catalog.Available;i++)
                    bank.Create(this,(Kind)i).SampleMotions();
                GD.Print($"MOTIONS_OK count={Catalog.Available}");
                GetTree().Quit();
            }
            catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
            return;
        }
        lens.Position=new(0,5.1f,16);
        lens.LookAt(new(0,1.42f,0));
        AddChild(new WorldEnvironment{Environment=new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new("172a36"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("cbd8ff"), AmbientLightEnergy=.54f}});
        AddChild(new DirectionalLight3D{RotationDegrees=new(-48,-34,0),LightEnergy=.54f,LightColor=new("fff0d3")});
        var backdrop=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled;
            void fragment(){
                vec2 p=(UV-.5)*vec2(1.7778,1.);
                float r=length(p);
                vec3 blue=mix(vec3(.006,.013,.028),vec3(.039,.145,.2),exp(-r*r*5.));
                blue+=.0018*fract(sin(dot(floor(FRAGCOORD.xy),vec2(12.9898,78.233)))*43758.);
                ALBEDO=blue;
            }
        """}};
        lens.AddChild(new MeshInstance3D{Mesh=new QuadMesh{Size=new Vector2(15.36f,8.64f)},Position=new(0,0,-32), MaterialOverride=backdrop});
        var g=new Geometry();
        g.Pole(new(0,-.19f,0),default,1.75f,1.8f,new("14263c"),96);
        g.Pole(new(0,-.095f,0),new(0,-.071f,0),1.785f,1.799f,new("b08042"),96);
        g.Ring(1.68f,1.702f,new("e4b458"),0,Tau,96);
        g.Ring(1.46f,1.475f,new("9e7034"),0,Tau,96);
        for(int i=0;i<64;i++)
            g.Ring(i%4==0?1.29f:1.55f,1.635f,new("dea653"),Tau*i/64,Tau*i/64+.012f,2);
        g.Build(this,false);
        var ui=new CanvasLayer();
        AddChild(ui);
        title=new Label{Position=new(72,73)};
        title.AddThemeFontOverride("font",new SystemFont{FontNames=["DejaVu Serif"],FontWeight=700});
        title.AddThemeFontSizeOverride("font_size",46);
        title.AddThemeColorOverride("font_color",new Color("ffedc8"));
        caption=new Label{Position=new(75,144)};
        caption.AddThemeFontSizeOverride("font_size",21);
        ui.AddChild(title);ui.AddChild(caption);
        if(angles){title.Visible=false;caption.Visible=false;}
        if(folder=="")
        {
            var help=new Label{Position=new(63,735),Text="←  →   Figur      ·      A / D   drehen      ·      Q W E R   Zauber      ·      Leertaste   Pause"};
            help.AddThemeFontSizeOverride("font_size",19);
            ui.AddChild(help);
        }
        else RenderingServer.FramePostDraw+=Capture;
        Select(current);
    }

    void Select(Kind kind)
    {
        actor?.Parent.QueueFree();
        current=kind;action=tick=0;
        actor=new(this,bank,current);
        hero=new Unit(0,current,1,default,Loadout.Template(0));
        if(!hero.Player)
        {
            hero.Owner=1;hero.SpawnTick=-60;
            lens.LookAt(new(0,.84f,0));
            title.Text=Catalog.Name(kind);caption.Text=kind==Kind.Lynx?"FENNAS GEFÄHRTE":"TAMOS MESSINGWACHT";
            caption.AddThemeColorOverride("font_color",new Color("c3e477"));
            GD.Print($"MODEL_LOADED {current}");return;
        }
        title.Text=kind.ToString();caption.Text=hero.Kit!.Title.ToUpperInvariant();
        caption.AddThemeColorOverride("font_color",new Color(hero.Kit.Color));
        GD.Print($"MODEL_LOADED {current}");
    }
    public override void _UnhandledInput(InputEvent evt)
    {
        if(evt is not InputEventKey{Pressed:true,Echo:false} k)return;
        switch(k.Keycode)
        {
            case Key.Left:case Key.Right:
                int count=Catalog.Available;
                Select((Kind)(((int)current+count+(k.Keycode==Key.Left?-1:1))%count));break;
            case Key.Escape:GetTree().Quit();break;
            case Key.Space:paused=!paused;break;
            case Key.Q:case Key.W:case Key.E:case Key.R:
                if(!hero.Player)return;
                action=k.Keycode switch {Key.Q=>1,Key.W=>2,Key.E=>3,_=>4};
                var skill=hero.Kit!.Skills[action-1];
                hero.Action=new(){Slot=(Slot)action,Start=tick,End=tick+skill.Duration,Impact=tick+skill.Impact};
                break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if(paused)return;
        tick++;
        if(folder!="")lens.Size=4.9f+1.91f*Mathf.SmoothStep(26,50,tick);
        if(folder!="")heading=tick<5?-.44f:tick<12?.09f:tick<18?1.39f:tick<25?3.05f:-.53f;
        else heading+=(Input.IsKeyPressed(Key.D)?1:Input.IsKeyPressed(Key.A)?-1:0)*.05f;
        if(angles)
        {
            lens.Size=hero.Player?4.56f:3.34f;
            heading=(Math.Max(0,tick-1)/8)*PI/4;
        }
        hero.Face=hero.Bearing=new V(Sin(heading),Cos(heading));
        if(tick>hero.Action.End)hero.Action=default;
        if(tick==26 && folder!="" && !angles && hero.Player)
        {
            var skill=hero.Kit!.Skills[3];
            hero.Action=new(){Slot=Slot.R,Start=tick,Impact=tick+skill.Impact,End=tick+skill.Duration};
        }
        actor!.Update(hero,tick,false);
        if(hero.Player && (!actor.Body!.Hand.IsFinite() || !actor.Body.Tip.IsFinite()))
            throw new InvalidOperationException("Bad model pose");
    }
    void Capture()
    {
        if(angles)
        {
            if(tick<=0 || tick%8!=0)return;
            using var frame=GetViewport().GetTexture().GetImage();
            if(frame.SavePng($"{folder}/{current}-{tick/8}.png")!=Error.Ok){GetTree().Quit(1);return;}
            if(tick>=64)
            {
                GD.Print($"ANGLES_OK {current}");
                if(Options.Has("--all") && (int)current+1<Catalog.Available)Select(current+1);
                else GetTree().Quit();
            }
            return;
        }
        if(tick is not (4 or 11 or 17 or 24 or 58))return;
        using var img=GetViewport().GetTexture().GetImage();
        if(img.SavePng($"{folder}/{current}-{tick}.png")!=Error.Ok){GetTree().Quit(1);return;}
        if(tick==58)
        {
            if(Options.Has("--all") && (int)current+1<Catalog.Available)Select(current+1);
            else {GD.Print("GALLERY_OK");GetTree().Quit();}
        }
    }
    public override void _ExitTree()
    {
        if(folder!="")RenderingServer.FramePostDraw-=Capture;
        bank.Dispose();
    }
}
