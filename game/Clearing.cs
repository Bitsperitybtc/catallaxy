using Godot;
using System;
using static System.MathF;
using static Catallaxy.Geometry;
using V = System.Numerics.Vector2;

namespace Catallaxy;

public partial class Clearing : Node3D
{
    internal Duel State=new();
    internal Camera3D Camera=null!;
    internal bool Paused,Wasd,Demo,Chasing;
    internal V? Destination;
    internal float Time;
    internal const float Pitch=.727f;
    Node3D oldModel=null!,newModel=null!;
    ICombatant original=null!,kael=null!;
    internal ICombatant Hero=>newModel.Visible?kael:original;
    internal Champion Enemy=null!;
    internal float Zoom=23;
    string? capture;
    internal bool Movie;
    internal float EndTime;
    internal bool Portrait=>capture!=null && tick>4 && tick<20;
    int tick;
    float shake;
    bool attack;
    Ability key;
    Sound sound=null!;
    Hud hud=null!;

    public static Vector3 Ground(V p,float y=0)=>P(p.X,y,p.Y);
    public Vector2 Screen(V p,float y=0)=>Camera.UnprojectPosition(Ground(p,y));
    public Vector2 Project(Vector3 p)=>Camera.UnprojectPosition(p);
    public override void _Ready()
    {
        var args=OS.GetCmdlineUserArgs();
        if(Play.Options.Has("--menu") || Array.IndexOf(args,"--train")>=0 || Play.Options.Has("--join") || Play.Options.Has("--solo") || Play.Options.Has("--study") || Play.Options.Has("--country"))
        {
            SetPhysicsProcess(false);
            SetProcessUnhandledInput(false);
            AddChild(new Play.Playfield());
            return;
        }
        if(Array.IndexOf(args,"--gallery")>=0)
        {
            SetPhysicsProcess(false);
            SetProcessUnhandledInput(false);
            AddChild(new Play.Gallery());
            return;
        }
        if(Array.IndexOf(args,"--compare")>=0)
        {
            SetPhysicsProcess(false);
            SetProcessUnhandledInput(false);
            AddChild(new Atelier());
            return;
        }
        string? Value(string flag)
        {
            int index=Array.IndexOf(args,flag);
            return index>=0 && index+1<args.Length?args[index+1]:null;
        }
        capture=Value("--capture");
        Movie=Array.IndexOf(args,"--film")>=0;
        Demo=capture!=null || Movie || Array.IndexOf(args,"--demo")>=0;
        Camera=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=Zoom,
            Position=P(0,Sin(Pitch),Cos(Pitch))*48,Far=85};
        AddChild(Camera);
        Camera.LookAt(Vector3.Zero);
        _=new Grove(this);
        oldModel=new();newModel=new();
        AddChild(oldModel);AddChild(newModel);
        original=new Champion(oldModel,false);
        kael=new Kael(newModel);
        oldModel.Visible=Array.IndexOf(args,"--v1")>=0;
        newModel.Visible=!oldModel.Visible;
        Enemy=new(this,true);
        sound=new Sound(this);
        var ui=new CanvasLayer();
        AddChild(ui);
        hud=new Hud{World=this,MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(hud);
        hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Restart(Demo);
        if(capture!=null) RenderingServer.FramePostDraw+=CaptureFrame;
        GD.Print("CATALLAXY_READY");
    }

    void Restart(bool demo)
    {
        State=new Duel(demo?83:Random.Shared.Next());
        Destination=null;
        Chasing=Paused=attack=false;
        Demo=demo;
        key=Ability.None;
        EndTime=Time=shake=tick=0;
        hud.Reset();
        Present(true);
    }

    public override void _ExitTree()
    {
        if(capture!=null)RenderingServer.FramePostDraw-=CaptureFrame;
    }

    void CaptureFrame()
    {
        string? name=tick switch {4=>"duel",17=>"kael",60=>"thrust",87=>"counter",_=>null};
        if(name==null)return;
        var image=GetViewport().GetTexture().GetImage();
        if(image.SavePng($"{capture}/{name}.png")!=Error.Ok){GetTree().Quit(1);return;}
        if(tick==87)GetTree().Quit();
    }

    bool Hovering(Vector2 point)
    {
        var f=State.Veyra;
        var center=Screen(f.Position,1.22f+f.Height);
        return ((point-center)/(new Vector2(.76f,1.21f)*810/Zoom)).LengthSquared()<=1;
    }

    V Cursor(bool aim=false)
    {
        var point=GetViewport().GetMousePosition();
        if(aim && Hovering(point))return State.Veyra.Position;
        var origin=Camera.ProjectRayOrigin(point);
        var dir=Camera.ProjectRayNormal(point);
        var at=origin-dir*(origin.Y/dir.Y);
        return new V(at.X,at.Z);
    }

    public override void _UnhandledInput(InputEvent evt)
    {
        if(evt is InputEventKey {Pressed:true,Echo:false} k)
        {
            if(k.Keycode==Key.F3)
            {
                newModel.Visible=!newModel.Visible;oldModel.Visible=!newModel.Visible;
                Hero.Pose(State.Kael,Time,State.Empowered,State.Link>0 || State.HookLife>0,true);
                hud.Reset();hud.QueueRedraw();
                return;
            }
            if(k.Keycode==Key.F2){Restart(!Demo);return;}
            if(k.Keycode==Key.Enter){Restart(false);return;}
            if(k.Keycode==Key.Escape){Paused=!Paused;attack=false;key=Ability.None;return;}
            if(k.Keycode==Key.Tab){Wasd=!Wasd;Chasing=false;Destination=null;return;}
            if(Paused || Demo)return;
            switch(k.Keycode)
            {
                case Key.Q:key=Ability.Q;break;
                case Key.W when !Wasd:case Key.F:key=Ability.Guard;break;
                case Key.E:key=Ability.Chain;break;
                case Key.R:key=Ability.Awaken;break;
                case Key.Space:key=Ability.Dash;break;
                case Key.S when !Wasd:Chasing=false;Destination=null;break;
            }
        }
        if(!Paused && evt is InputEventMouseButton {Pressed:true} mouse)
        {
            if(mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                Zoom=Math.Clamp(Zoom+(mouse.ButtonIndex==MouseButton.WheelUp?-2:2),7,31);
                Camera.Size=Zoom;
            }
            if(Demo)return;
            if(mouse.ButtonIndex==MouseButton.Right)
            {
                Chasing=Hovering(mouse.Position);
                Destination=Chasing?null:Duel.Bound(Cursor());
            }
            if(mouse.ButtonIndex==MouseButton.Left)attack=true;
        }
    }

    Command GetCommand()
    {
        if(Demo)return Sparring.Input(State,tick);
        float Held(Key k)=>Input.IsPhysicalKeyPressed(k)?1:0;
        var move=Wasd?new V(Held(Key.D)-Held(Key.A),Held(Key.S)-Held(Key.W)):default;
        if(move!=default || key==Ability.Dash || attack)
        {
            Destination=null;
            Chasing=false;
        }
        bool basic=attack || Input.IsMouseButtonPressed(MouseButton.Left);
        V aim=Cursor(true);
        if(Chasing)
        {
            var delta=State.Veyra.Position-State.Kael.Position;
            if(delta.Length()>2.31f)move=delta;
            else {basic=true;if(key==Ability.None)aim=State.Veyra.Position;}
        }
        else if(Destination is V dest)
        {
            if((dest-State.Kael.Position).Length()<.12f)Destination=null;
            else move=dest-State.Kael.Position;
        }
        var cmd=new Command(move,aim,key,basic);
        attack=false;
        key=Ability.None;
        return cmd;
    }

    public override void _PhysicsProcess(double delta)
    {
        if(Paused){hud.QueueRedraw();return;}
        tick++;
        State.Step(GetCommand());
        if(State.Mode is Mode.Won or Mode.Lost)EndTime+=1f/Duel.Hz;
        if(State.Stop==0 || EndTime>0)Time+=1f/Duel.Hz;
        shake*=.76f;
        foreach(var effect in State.Events)
        {
            if(capture==null && DisplayServer.GetName()!="headless")sound.Play(effect.Cue);
            if(effect.Cue is Cue.Parry or Cue.Hurt or Cue.Hit)
                shake=effect.Cue==Cue.Parry?.128f:.069f;
        }
        Present(false);
        hud.Tick();
    }

    void Present(bool reset)
    {
        var k=State.Kael;
        var f=State.Veyra;
        var focus=Ground(k.Position)*Mathf.Lerp(.95f,.6f,Mathf.SmoothStep(10,26,Zoom))+Vector3.Up;
        if(capture!=null || Movie)
        {
            focus=Ground((k.Position+f.Position)/2,1.16f);
            Zoom=Movie?Mathf.Lerp(Zoom,Max(9.25f,5+V.Distance(k.Position,f.Position)*1.12f),reset?1:.071f):
                tick<=4?23:tick<20?5.7f:9.5f;
            if(Portrait)
            {
                focus=Ground(k.Position,1.19f);
                Camera.Rotation=new Vector3(-.44f,Atan2(k.Face.X,k.Face.Y)-.245f,0);
                Zoom=4.01f;
            }
            else Camera.Rotation=new Vector3(-Pitch,0,0);
        }
        Camera.Size=Zoom;
        float limit=31.8f-Zoom*8/9;
        focus.X=Math.Clamp(focus.X,-limit,limit);
        var basePos=focus+Camera.Basis.Z*48;
        Camera.Position=reset || capture!=null?basePos:Camera.Position.Lerp(basePos,.19f);
        Camera.HOffset=shake*Cos(tick*2.7f);
        Camera.VOffset=shake*Sin(tick*2.7f);
        if(reset || EndTime>0 || State.Stop==0 || State.Events.Count>0)
        {
            Hero.Pose(k,Time,State.Empowered,State.Link>0 || State.HookLife>0,reset);
            Enemy.Pose(f,Time,false,false,reset);
        }
        hud.QueueRedraw();
    }
}
