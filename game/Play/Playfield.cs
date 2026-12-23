using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield : Node3D
{
    internal Battle Sim=null!;
    internal Unit Hero=null!;
    internal Practice? Room;
    internal Controls Pad=null!;
    internal Preferences Config=null!;
    internal readonly Camera3D Lens=new();
    internal readonly Dictionary<int,Puppet> Figures=[];
    readonly RigBank bank=new();
    SpellArt effects=null!;
    readonly Overlay ui=new(){TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
    Sound audio=null!;
    Song? regionMusic;
    internal int Focus=-1;
    internal V? Destination;
    internal V Aim;
    V groundAim;
    internal Vector2 Pointer;
    internal string Message="";
    internal int Until;
    internal int WorldSlot=-1;
    internal Button Listening;
    internal bool Movie=>Options.Has("--reel");
    internal int Clock;
    internal float Shake;
    internal string Proof="";
    internal bool Demo;
    bool chasing;
    int seen;
    readonly List<Flash> feedback=[];
    internal IReadOnlyList<Flash> Feedback=>feedback;
    internal int Time=>Sim.Now;
    internal bool Muted=>Config.Quiet || DisplayServer.GetName()=="headless";
    internal bool InMatch=>Hero.Side is War.West or War.East;
    internal bool CanEdit=>Room!=null || !InMatch && !Hero.InCombat(Time);
    Daylight? air;
    internal Daylight? Air{get=>air;set{air=value;air?.Detail(Config.Quality);}}
    internal void Picture(int quality)
    {
        Config.Quality=Math.Clamp(quality,0,2);
        // Keep the viewport, silhouettes and text at native resolution.
        GetViewport().Msaa3D=Config.Quality switch {
            0=>Viewport.Msaa.Disabled,1=>Viewport.Msaa.Msaa2X,_=>Viewport.Msaa.Msaa4X};
        GetViewport().ScreenSpaceAA=Config.Quality==0?Viewport.ScreenSpaceAAEnum.Disabled:Viewport.ScreenSpaceAAEnum.Smaa;
        Air?.Detail(Config.Quality);
    }
    void ApplyPictureOptions()
    {
        Picture(Options.Number("--quality",Options.Has("--high") || Movie?2:Config.Quality));
        Config.Interface=Math.Clamp(Options.Number("--ui-scale",(int)Round(Config.Interface*100)),85,115)/100f;
        Config.Scale=Math.Clamp(Options.Number("--bar-scale",(int)Round(Config.Scale*100)),70,140)/100f;
        if(Options.Has("--low"))Config.Reduced=true;
        if(Options.Has("--high"))Config.Reduced=false;
    }
    public override void _Ready()
    {
        GetTree().AutoAcceptQuit=false;
        Config=Preferences.Load();
        if(DisplayServer.GetName()!="headless")Overlay.PreparePages();
        nativePointer=DisplayServer.GetName()!="headless" && !Options.Has("--frame-log") && !Movie;
        ApplyPictureOptions();
        if(Options.Has("--menu") || Options.Has("--solo") || Options.Has("--join") || Options.Has("--country"))
        {
            Landscape.Prime();
            if(DisplayServer.GetName()!="headless")Song.Prime();
        }
        if(Options.Value("--frame-log") is {Length:>0} file)meter=new(this,file);
        Proof=Options.Value("--proof");
        Demo=Movie || Proof!="";
        if(Options.Has("--direct"))Config.Variant=Layout.Direct;
        if(Options.Has("--reference"))Config.Variant=Layout.Reference;
        if(Options.Has("--mouse"))Config.Profile=Profile.Mouse;
        if(Options.Has("--shift"))Config.Variant=Layout.Shift;
        if(Options.Has("--wasd"))Config.Profile=Profile.Wasd;
        if(Options.Has("--quiet"))Config.Quiet=true;
        SetUpTrial();
        Pad=new(Config.Map()){Preview=Config.Preview};
        AddChild(Lens);SetLens();
        audio=new Sound(this);
        meter?.Load("toene");
        effects=new SpellArt(this);ui.Ground=new Seals(this,3);
        meter?.Load("effekte");
        var layer=new CanvasLayer();
        ui.Game=this;
        AddChild(layer);layer.AddChild(ui);
        ui.MouseFilter=Control.MouseFilterEnum.Ignore;
        ui.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if(Options.Has("--menu") && !Options.Has("--chosen")){Welcome();return;}
        if(ActiveLesson>=0 && Options.Has("--door-log"))
            GD.Print($"LESSON_START {ActiveLesson} hero={Options.Hero} profile={SlotName}");
        if(Options.Has("--tape")){OpenTape();return;}
        if(Options.Has("--beetle")){BeginTrail();return;}
        if(Options.Has("--tent")){BeginTent();return;}
        if(Options.Has("--signature")){BeginExample();return;}
        if(Options.Has("--breach")){BeginBreach();return;}
        if(Options.Has("--homecoming")){VictoryScene(false);return;}
        if(Options.Has("--siege-show")){BeginSiegeShow();return;}
        if(Options.Has("--keep")){BeginVisit();return;}
        if(Options.Has("--atlas")){StartAtlas();return;}
        if(Options.Has("--whale") || Options.Value("--study")=="Whale"){BeginClouds();return;}
        if(Options.Has("--foundry") || Options.Value("--study")=="Founder"){BeginBells();return;}
        if(Options.Has("--catwalk")){BridgeLesson();return;}
        if(Options.Has("--country")){if(Options.Has("--sights"))BeginSurvey();else if(Options.Has("--choir"))ChorusPlay();else BeginWalk();return;}
        if(Options.Has("--study")){BeginObservation();return;}
        if(Options.Has("--join") || Options.Has("--solo")){Explore();return;}
        Air=new Grove(this).Air;
        if(Options.Has("--kit-check")){StartEquipment();return;}
        if(Options.Has("--steel-check")){BeginSteel();return;}
        if(Options.Has("--loom-check")){BeginLoom();return;}
        if(Options.Has("--cantata-check")){BeginCantata();return;}
        if(Options.Has("--wind-check")){BeginArchery();return;}
        if(Options.Has("--impact-check")){BeginResponses();return;}
        if(Options.Has("--spar"))OpenSparring();
        else if(Options.Has("--master") && CombatLesson.Supports(Options.Hero))
            Train(Options.Hero,Exercise.Master,lesson:Math.Clamp(Options.Number("--part",1)-1,0,CombatLesson.Count-1));
        else if(Options.Has("--hunt"))Train(Options.Hero,Exercise.Hunt);
        else if(Options.Has("--chain"))Train(Kind.Kael,Exercise.Chain);
        else if(Options.Has("--guard"))Train(Kind.Kael,Exercise.Guard);
        else
        {
            int preset=Options.Number("--preset");
            Train(Options.Hero,Exercise.Free,preset is >=1 and <=3?Loadout.Template(preset-1):null);
        }
        if(Proof!=""){RenderingServer.FramePostDraw+=Capture;subscribed=true;}
        GD.Print("CATALLAXY_PRACTICE_READY");
    }

    internal bool LessonSlow;
    int lastAnchor,lastBaton;
    internal void Train(Kind kind,Exercise exercise,Loadout? loadout=null,int lesson=0)
    {
        if(exercise is not (Exercise.Chain or Exercise.Master))LessonSlow=false;
        retryAdvice="";
        var build=exercise is Exercise.Guard or Exercise.Chain?Loadout.Template(0):loadout??Config.Custom.GetValueOrDefault(kind,Loadout.Template(0));
        Practice room=new(kind,build.Valid()?build:Loadout.Template(0),exercise,lesson:lesson);
        Room=room;Sim=room.Battle;Hero=room.Me;
        if(Options.Has("--key-check"))GD.Print($"KEY_TRAIN {Hero.Kind} {exercise} {Pad.Keys.Profile} {Pad.Keys.Variant} {Pad.Keys.Label(Button.W)}");
        ClearView();RecordDrill();
        if(exercise==Exercise.Free && (Options.Has("--footwork") || Options.Has("--footwork-check")))Steps=new();
        Present(true);
    }
    void ClearView()
    {
        Pad.Clear();Focus=-1;Destination=null;chasing=false;WorldSlot=-1;
        Message="";Until=0;feedback.Clear();Shake=0;seen=0;
        Steps=null;lastAnchor=lastBaton=0;lastAttackOrder=-1000;AcknowledgedClick=-1000;PathOrder.Clear();draggingGround=searching=false;
        ClearPulse();
        foreach(var p in Figures.Values)p.Parent.QueueFree();
        Figures.Clear();ui.Reset();
    }
    public override void _ExitTree()
    {
        EndGlide();
        meter?.Finish();meter=null;
        if(watchPresent)RenderingServer.FramePostDraw-=TimedPicture;
        if(still && decision==0)RenderingServer.FramePostDraw-=StartReadingClock;
        if(tracing)RenderingServer.FramePostDraw-=DrawnWarning;
        if(subscribed)RenderingServer.FramePostDraw-=Capture;
        quill.Dispose();CloseNetwork();study?.Dispose();theatre?.Dispose();bank.Dispose();
        if(Options.Has("--frame-log"))GD.Print("FRAME_RELEASED");
    }
    internal FrameMeter? meter;
    bool subscribed;
    int stopping;
    internal void CloseGame()
    {
        if(stopping>0)return;
        if(Pad?.Panel==Layer.Menu)Config.Save();
        ui?.WordReport();
        meter?.Finish();meter=null;
        audio?.Stop();regionMusic?.Stop();
        stopping=10;
    }
    public override void _Notification(int what)
    {
        if(what==NotificationWMCloseRequest){CloseGame();return;}
        if(what==NotificationWMWindowFocusIn && Pad!=null)Pad.ReleaseMissing(Pressed);
        if(what==NotificationWMWindowFocusOut && Pad!=null)
        {
            if(!TrialPage)recorder?.FocusLost.Add(Time);
            if(Options.Has("--key-check"))GD.Print($"KEY_FOCUS_LOST {Listening} {Pad.Panel}");
            Listening=Button.None;
            dragging=false;
            Pad.Clear();Destination=null;chasing=false;WorldSlot=-1;
        }
    }

    internal void Note(string line,int duration=132)
    {
        Message=line;Until=Time+duration;
    }
    internal void NewProfile(Profile profile,Layout layout)
    {
        var old=(Config.Profile,Config.Variant);
        Config.Profile=profile;Config.Variant=layout;
        if(!Pad.Switch(Config.Map(),Hero.InCombat(Time) && Room==null))
        {
            (Config.Profile,Config.Variant)=old;
            Note("Zum Wechsel alle Tasten loslassen und den Kampf beenden.");
            return;
        }
        Destination=null;chasing=false;
        recorder?.ObserveKeys(Pad.Keys);
        Note(Config.Save()?ui.ProfileName:Config.Warning);
    }
    internal void Open(Layer panel)
    {
        if(panel==Layer.Map)ui.BrowseArea();
        if(panel!=Layer.Dialog)Conversation=null;
        Pad.Open(panel);WorldSlot=-1;
        if(Options.Has("--key-check"))GD.Print($"KEY_LAYER {panel}");
        if(panel!=Layer.Game){Destination=null;chasing=false;}
    }
    internal void SwitchLayout()
    {
        NewProfile(Config.Profile,(Layout)(((int)Config.Variant+1)%3));
    }

    static string Mouse(MouseButton button)=>"Mouse"+button;
    void PointerAt(Vector2 where)
    {
        Pointer=where;Aim=groundAim=WorldAt(where);
        Focus=-1;
        float best=2;
        foreach(var u in Sim.Actors)
        {
            if(u==Hero || u.Hidden || u.Kind==Kind.Iria && u.Invulnerable || !Sim.Sight(Hero,u))continue;
            float height=u.Boss?1.69f:u.Elite?1.43f:u.Player || u.Kind==Kind.Trainer?1.04f:.77f;
            float radius=Max(u.Radius*1.14f,u.Player?.8f:.74f);
            var gap=(where-Screen(Shown(u),height))/(new Vector2(radius,Max(radius,height+.26f))*ScaleAt(u.At));
            float d=gap.LengthSquared();
            if(d>1 || d>=best)continue;
            Focus=u.Id;best=d;
        }
        if(Focus!=-1 && !Input.IsKeyPressed(Key.Ctrl))
        {
            // Standing targets occupy a vertical segment on the screen. A shot
            // through a shoulder must retain its horizontal lead. The apparent
            // height may correct depth only, never pull a point to the centre.
            var target=Sim.Actors[Focus];
            float height=target.Boss?1.69f:target.Elite?1.43f:target.Player || target.Kind==Kind.Trainer?1.04f:.77f;
            float depth=height/Tan(Tilt);
            Aim.Y+=Math.Clamp(target.At.Y-Aim.Y,0,depth);
        }
    }
    public override void _UnhandledInput(InputEvent evt)
    {
        if(ChoosingLesson){LessonKey(evt);return;}
        if(Postcard && evt is InputEventKey{Pressed:true,Echo:false,Keycode:Key.Escape}){FinishLesson();return;}
        if(TrialPage){DrillInput(evt);return;}
        if(Singing){SingInput(evt);return;}
        if(Example!=null){ExampleInput(evt);return;}
        if(breach!=null){BreachInput(evt);return;}
        if(tapeScreen){CinemaInput(evt);return;}
        if(AtDoor){WelcomeKey(evt);return;}
        if(Demo && !Options.Has("--ui-test") || Options.Has("--journey") || Options.Has("--pair-test"))return;
        if(OnlineMode && !Linked)
        {
            if(evt is InputEventKey {Pressed:true,Echo:false} wait)
            {
                if(wait.Keycode==Key.Escape)ReturnFromGame();
                else if(RetryAllowed && wait.Keycode is Key.Enter or Key.KpEnter)ConnectWorld();
            }
            else if(evt is InputEventMouseButton{ButtonIndex:MouseButton.Left,Pressed:true} tap)
            {Pointer=tap.Position;ui.Click(Pointer);}
            return;
        }
        if(WriteMessage(evt))return;
        if(evt is InputEventMouseMotion motion){PointerAt(motion.Position);return;}
        string code;
        bool down,shift;
        if(evt is InputEventMouseButton m)
        {
            PointerAt(m.Position);
            if(m.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                if(m.Pressed && Pad.Panel==Layer.Game)
                    Magnify(m.ButtonIndex==MouseButton.WheelUp?-1.5f:1.5f);
                return;
            }
            code=Mouse(m.ButtonIndex);down=m.Pressed;shift=m.ShiftPressed;
        }
        else if(evt is InputEventKey k && !k.Echo)
        {
            code=(k.PhysicalKeycode==Key.None?k.Keycode:k.PhysicalKeycode).ToString();
            down=k.Pressed;shift=k.ShiftPressed;
        }
        else return;
        var button=Pad.Keys.Find(new(code,shift));
        Slot aid=down && button is >=Button.Q and <=Button.S?(Slot)button:Pad.Aiming;
        var ally=aid!=Slot.None && (Hero.Kit!.SkillAt(aid,Hero.Build).Shape==Shape.Ally ||
            Hero.Kind==Kind.Sera && aid==Slot.W || Hero.Kind==Kind.Orren && aid is Slot.W or Slot.E)?ui.AssistTarget(Pointer):null;
        V spot=ally?.At??Aim;
        if(Focus>=0 && ally==null && (button==Button.Basic || aid!=Slot.None &&
            Hero.Kit!.SkillAt(aid,Hero.Build).Shape==Shape.Ally))spot=Sim.Actors[Focus].At;
        int targetId=ally?.Id??Focus;
        if(!down)
        {
            if(Pad.Panel==Layer.Book && code=="MouseLeft")ui.Drop(Pointer);
            Pad.Up(code,spot,Time,targetId);return;
        }
        if(Pad.Panel==Layer.Book)
        {
            if(code=="Escape" || button==Button.Book)ui.CloseBook();
            else if(code=="MouseLeft"){ui.Grab(Pointer);ui.Click(Pointer);}
            else if(button is >=Button.Q and <=Button.S)ui.LayKey((Slot)button);
            return;
        }
        if(WorldKey(code))return;
        if(code=="Escape")
        {
            if(Listening!=Button.None){Listening=Button.None;Until=0;return;}
            if(Pad.Panel==Layer.Menu && !Config.Save())Note(Config.Warning);
            if(Pad.Aiming!=Slot.None || Pad.Panel!=Layer.Game)
            {
                Open(Layer.Game);Listening=Button.None;return;
            }
            Open(Layer.Menu);return;
        }
        if(Listening!=Button.None)
        {
            RegisterKey(code,shift);return;
        }
        if(code=="MouseLeft" && ally==null && ui.Click(Pointer))return;
        if(evt is InputEventMouseButton && button==Button.Move && Pad.Panel==Layer.Game && Pad.Aiming==Slot.None && ui.OverUi(Pointer))return;
        if(evt is InputEventMouseButton && (button==Button.Move || code=="MouseLeft" && ally==null) &&
            OnlineMode && !ui.OverUi(Pointer) && HoverHost() is {} home){Speak(home);return;}
        if(Pad.Panel is Layer.Menu or Layer.Chat)return;
        if(Room!=null && Pad.Keys.TrainingKey(code,shift,evt is InputEventKey{CtrlPressed:true}) && TrainingShortcut(code))return;
        var before=Pad.Panel;
        var active=aid==Slot.None?null:Sim.Description(Hero,aid,Sim.Next(Hero,aid));
        var press=Pad.Down(new(code,shift),spot,Time,Hero.Kit!,Hero.Build,targetId,active);
        RecordPress(press,before);
        if(press.Aborted){WorldSlot=-1;return;}
        if(press.Button==Button.None)return;
        if(press.Button<=Button.Basic)
        {
            if(press.Button==Button.Basic)chasing=searching=false;
            WorldSlot=-1;
            return;
        }
        switch(press.Button)
        {
            case Button.Profile:
                Pad.Up(code,Aim,Time);
                NewProfile(Config.Profile==Profile.Wasd?Profile.Mouse:Profile.Wasd,Config.Variant);
                break;
            case Button.Book:
                if(Room?.Duel!=null){Note($"{Pad.Keys.Shortcut("F5")}   ·   Im freien Training kannst du Talente wählen.");break;}
                if(Room?.Course!=null)
                {Note($"Feste Ausbildung   ·   {Pad.Keys.Shortcut("F5")} fürs freie Training");break;}
                if(Room?.Mode is Exercise.Guard or Exercise.Chain)
                {Note($"Kaels feste Belegung   ·   {Pad.Keys.Shortcut("F5")} für das freie Training");break;}
                if(CanEdit)ui.Book();else Note("Am Rastplatz kannst du deine Fähigkeiten ändern.");
                break;
            case Button.Move:case Button.AttackMove:
                if(Pad.Panel!=Layer.Game || Pad.Aiming!=Slot.None)break;
                MouseOrder(press.Button==Button.AttackMove);
                break;
            case Button.Stop:draggingGround=searching=false;chasing=false;Destination=null;AcknowledgedClick=-1000;break;
            case >=Button.Up and <=Button.Right:draggingGround=searching=false;chasing=false;Destination=null;break;
            case Button.Travel:
                if(InMatch){Note("Während einer Runde sind Weltfähigkeiten gesperrt");break;}
                Open(Pad.Panel==Layer.Wheel?Layer.Game:Layer.Wheel);break;
            case >=Button.Service1 and <=Button.Service3:PickService((int)press.Button-(int)Button.Service1);break;
            case Button.Use:
                if(Room?.Course!=null){CourseContinue();break;}
                if(Room?.Duel is {} duel)
                {
                    if(duel.Over)Rematch();
                    else if(duel.Waiting)duel.Start();
                    else if(Sim.PadAt(Hero) is {} pad)duel.UsePad(pad.Id);
                    break;
                }
                Interact();
                break;
            default:WorldButton(press.Button);break;
        }
    }
    internal void Interact()
    {
        int post=Siege.Near(Hero.At);
        if(OnlineMode && InMatch && post>=0 && View?.People.Arena?.Fort is {} fort &&
            fort.Work(post)==null && Siege.CanTurn(post,Hero.Side,fort.Open,fort.Turned,fort.Held(War.West)))Use();
        else if(Sim.PadAt(Hero) is {} jump && Pad.Panel==Layer.Game)
        {
            if(OnlineMode)Send(new(Verb.Use,jump.Id));
            else Sim.Plate(Hero,jump.Id);
        }
        else if(OnlineMode)Use();else Note("Im Übungshof sind Reisen gesperrt.");
    }
    internal void PickService(int index)
    {
        if(InMatch){Note("Während einer Runde sind Weltfähigkeiten gesperrt");return;}
        if(OnlineMode){EnterService(index);return;}
        if(Room?.Mode==Exercise.Guard && index==0)Room.SelectionTicks.Add(Time);
        Open(Layer.Placement);WorldSlot=index;
    }
    internal void Place()
    {
        if(OnlineMode && WorldSlot>=0)
        {
            Send(new(Verb.Service,Index:WorldSlot,Aim:Aim));return;
        }
        Open(Layer.Game);Note("Hier übst du nur das Zielen und Abbrechen.");
    }
    bool TrainingShortcut(string code)
    {
        switch(code)
        {
            case "F1":Train((Kind)(((int)Hero.Kind+1)%Catalog.Available),Exercise.Free);return true;
            case "F2":Train(Hero.Kind,Exercise.Hunt,Hero.Build);return true;
            case "F3":Train(Kind.Kael,Exercise.Guard);return true;
            case "F4":
                if(Room!.Chain==null)SwitchLayout();
                else NewProfile(Config.Profile,Config.Variant==Layout.Direct?Layout.Shift:Layout.Direct);
                return true;
            case "F5":Train(Hero.Kind,Exercise.Free,Hero.Build);return true;
            case "F6":Report("trial");return true;
            case "F7":Train(Kind.Kael,Exercise.Chain);return true;
            case "F8" when Room!.Mode==Exercise.Free:
                Steps=Steps==null?new():null;return true;
            case "F9" when Room!.Mode==Exercise.Free && Steps==null:StartSparring();return true;
            case "F9" when Room!.Duel!=null:TakeBack();return true;
            case "F8" when Room!.Chain!=null || Room.Course!=null || Room.Duel!=null:
                LessonSlow=!LessonSlow;
                return true;
        }
        return false;
    }

    internal Order ReadOrder()
    {
        bool auto=false;
        V move=Pad.Direction;
        V cursor=Pad.AttackHeld && Focus>=0?Sim.Actors[Focus].At:Aim;
        if(!Hero.Alive){Destination=null;chasing=draggingGround=false;}
        if(move==default)DragWalk();
        if(searching && Destination!=null && Pad.Aiming==Slot.None)Acquire();
        if(chasing)
        {
            if(Sim.Live(chaseId,out var target) && !(target.Kind==Kind.Iria && target.Invulnerable) && Sim.Sight(Hero,target))
            {
                var d=target.At-Hero.At;
                float reach=Battle.SwingReach(Hero,Time);
                if(d.LengthSquared()>reach*reach)
                {
                    if(move==default)move=Steering(target.At);
                }
                else if(Pad.Aiming==Slot.None){auto=true;cursor=target.At;}
            }
            else chasing=false;
        }
        if(move==default && Destination is V point)move=Steering(point);
        if(Destination==null){searching=false;Approaching=LakeKey.None;}
        var order=Pad.Next(move,cursor,auto,chasing?chaseId:Focus) with {Turned=Input.IsKeyPressed(Key.Shift)};
        // Going into the mist also means letting go of the victim.
        if(order.Cast!=Slot.None && Hero.Kind==Kind.Nyra && Battle.Skilled(Hero,order.Cast)==Art.Veil)
        {
            chasing=searching=false;order=order with {Attack=false};
        }
        // Space while point-and-clicking always dodges towards the pointer.
        // A running destination never counts as a held movement key.
        if(order.Cast==Slot.Dodge && Pad.Direction==default)
            order=order with {Move=default};
        if(order.Cast!=Slot.None)Pulse(order);
        return order;
    }

    public override void _PhysicsProcess(double delta)
    {
        if(stopping>0)
        {
            // Draining cell meshes during native Mono shutdown can leave
            // queued instance bindings. Let the finalizers run and pump
            // deferred frees while the scene tree is still alive.
            if(stopping==9 && Land!=null)GC.Collect();
            if(stopping==1)GetTree().Quit();else stopping--;
            return;
        }
        if(startingJourney){PrepareArrival();return;}
        meter?.BeginStep();
        Clock++;
        if(Clock==1 && ActiveLesson>=0 && Options.Has("--door-log"))
        {
            string mode=Postcard?"Stroll":Singing?"Choir":crossingClass!=null?"Bridge":breach!=null?"Breach":
                Example!=null?"Aim":Steps!=null?"Step":Room?.Mode.ToString()??"Missing";
            GD.Print($"LESSON_READY {ActiveLesson} {mode} role={Hero.Kind} saved={Options.Value("--return-kind")} slot={SlotName}");
        }
        // Battle ticks are integral. Scaling the engine delta alone would
        // still advance this exercise 60 times a second.
        if(LessonSlow && (Room?.Chain!=null || Room?.Course!=null || Room?.Duel!=null) && Clock%2==0)return;
        if(tapeScreen){Cinema();return;}
        if(AtDoor){WelcomeStep();return;}
        if(ChoosingLesson){ui.QueueRedraw();return;}
        if(Options.Has("--card-check")){CardSamples();return;}
        if(Options.Has("--book-check")){InspectBook();return;}
        if(Options.Has("--books")){BookSamples();return;}
        if(Options.Has("--ui-test"))SimulateKeys();
        if(ScriptedDrill && DriveDrill())return;
        if(TrialPage)return;
        if(Options.Has("--kit-check")){EquipmentShow();return;}
        if(Options.Has("--steel-check")){SwordShow();return;}
        if(Options.Has("--loom-check")){LoomShow();return;}
        if(Options.Has("--cantata-check")){CantataShow();return;}
        if(Options.Has("--wind-check")){ArcheryShow();return;}
        if(Options.Has("--impact-check")){Responses();return;}
        if(Options.Has("--spar-check"))InspectBout();
        else if(Options.Has("--master-check"))InspectCourse();
        else if(Options.Has("--stride-check"))InspectWalk();
        else if(Options.Has("--night-check"))InspectNight();
        else if(Options.Has("--element-check"))InspectElements();
        else if(Options.Has("--footwork-check"))InspectKite();
        else if(Options.Has("--bow-check"))ArcheryCheck();
        else if(Options.Has("--ui-scale-check"))InspectBar();
        else if(Options.Has("--tech-check"))CompareTechniques();
        else if(!Demo)PointerAt(GetViewport().GetMousePosition());
        if(Example!=null){ExampleStep();return;}
        if(breach!=null){BreachStep();return;}
        if(homeFilm){VictoryTick();return;}
        if(storyboard!=null){SiegeShow();return;}
        if(crossingClass!=null){BridgeStep();return;}
        if(show!=null){if(trackedOtter!=null)TrailPlay();else if(lurker!=null)CampPlay();else if(visit!=null)RoundTrip();else if(Options.Has("--atlas"))InspectAtlas();else if(walkCloud!=null)Soar();else if(bellCrew!=null)CastBells();else if(sightIndex>=0)ScoutView();else if(choristers!=null)EveningSong();else CountryWalk();return;}
        if(study!=null){NaturalHistory();return;}
        if(OnlineMode){WalkWorld();return;}
        if(Room!=null)
        {
            if(Pad.Panel==Layer.Book || Room.Duel!=null && (Pad.Panel==Layer.Menu || Room.Duel.Over))
            {
                ui.QueueRedraw();
                return;
            }
            var cmd=Demo && !Options.Has("--ui-test")?Room.Demonstrate():ReadOrder();
            bool completed=Room.Course?.Done==true;
            Room.Step(cmd);
            if(Room.Duel is {Over:true} finish)ShowResult(finish);
            if(!completed && Room.Course is {Done:true} lesson)
            {
                Pad.Clear();Destination=null;chasing=draggingGround=searching=false;
                if(!Muted && Config.Sound>0)audio.Play(lesson.Passed?Cue.Challenge:Cue.Unready,.61f*Config.Sound,true);
            }
            Steps?.Observe(Sim,Hero);
            if(Options.Has("--key-check") && cmd.Cast!=Slot.None)GD.Print($"KEY_CAST {Room.Mode} {cmd.Cast} {Hero.LastAttempt.Result} {cmd.Number}");
            if(Room.Mode==Exercise.Guard && Room.Results.Count>seen)
            {
                seen=Room.Results.Count;
                var r=Room.Results[^1];
                var timing=r.Input<0?"keine Parade":$"{r.Milliseconds:0} ms · Treffer nach {(r.Impact-r.Signal)*1000/60} ms";
                Note((r.Success?"Pariert":"Verpasst")+"   ·   "+timing,154);
            }
            if(seen==10 && recorder!=null && Time>=Room.Results[^1].Impact+24)FinishDrill();
        }
        Present(false);
    }

    internal void Present(bool reset)
    {
        meter?.BeginPaint();meter?.Section("ansicht");
        if(Land!=null && DisplayServer.GetName()!="headless")
        {
            regionMusic??=new Song(this);
            regionMusic.Visit(Hero,Time);
            meter?.Section("klang");
        }
        float focus=Room!=null?.63f:1;
        var center=Clearing.Ground(CenterOfHero*focus,1.09f);
        if(Example!=null)center=Clearing.Ground((Example.Hero.At+Example.Archer.At)*.5f,1.1f);
        if(Replay!=null)center=Clearing.Ground((Replay.West.At+Replay.East.At)*.5f,1.1f);
        if(Demo && Room!=null)center=Clearing.Ground((Hero.At+Room.Rival.At)*.5f,1.1f);
        if(study!=null)center=Clearing.Ground(Options.Has("--macro")?study.Subject.At:V.Lerp(Hero.At,study.Subject.At,.41f),1.25f);
        if(study!=null && Options.Has("--hunt-film"))
        {
            float view=Mathf.SmoothStep(62,159,Clock);
            Span=Mathf.Lerp(5.36f,14.3f,view)+Mathf.SmoothStep(288,518,Clock)*4.65f;
            center=Clearing.Ground(V.Lerp(study.Subject.At,Hero.At,.524f*view),1.346f-.21f*view);
        }
        if(homeFilm && !InMatch && Options.Has("--close"))
            center=Clearing.Ground(Landscape.Council+new V(2.38f,2.2f),1.35f);
        if(Singing)center=Clearing.Ground(new(-8.63f,-1.47f),1.25f);
        if(choristers!=null && Options.Has("--mill-view"))center=Clearing.Ground(new(-9.71f,-3.56f),1.25f);
        if(Riding && Land!=null)center=Land.RiderCenter(center);
        if(sightIndex>=0 && Options.Has("--treeline") && Options.Has("--close"))
        {
            float t=Mathf.SmoothStep(26,104,Clock)*(1-Mathf.SmoothStep(241,310,Clock));
            Span=Mathf.Lerp(22.5f,4.7f,t);
            center=center.Lerp(Clearing.Ground(Windshift.Den,1.05f),t);
        }
        RoomCamera(ref center,reset);
        AimCamera(center,reset);
        SoundReply();
        PocketSound(reset);
        if(Hero.Kind==Kind.Liora && Hero.Peak>0 && Hero.DrawFrom>0 && Hero.Peak!=lastAnchor)
        {
            lastAnchor=Hero.Peak;
            if(!Muted && Config.Sound>0 && Time-Hero.Peak<=7)audio.Play(Cue.Anchor,.88f*Config.Sound,true);
        }
        if(Hero.Kind==Kind.Sera && Hero.Alive && !Muted && Config.Sound>0 && Hero.Stunned<=Time)
        {
            // A soft pick-up precedes the gold window. Allow a skipped
            // network snapshot, never play the same pick-up twice.
            bool choir=Hero.Action.Slot==Slot.R;
            int left=choir?Battle.NextPulse(Hero,Time)-Time-Battle.ConductStart:Battle.BeatIn(Hero,Time);
            if(left is >=1 and <=7 && lastBaton!=Time+left && (!choir || Battle.Conductible(Hero,Time)))
            {
                lastBaton=Time+left;
                audio.Play(Cue.Baton,.76f*Config.Sound,true);
                if(Options.Has("--cues"))GD.Print($"CUE {Time} event={Time} Sera {(choir?Slot.R:Slot.None)} Timing Baton focus=True");
            }
        }
        if(Catalog.Sheeted(Hero.Kind) && Hero.Holding!=Slot.None && Hero.DrawFrom>0 && !Muted && Config.Sound>0)
        {
            // She hears the moment as well as she sees it.
            int held=Time-Hero.DrawFrom;
            if(held==Battle.TapTime)audio.Play(Cue.Gather,.4f*Config.Sound,true);
            if(Hero.Kind==Kind.Thessa && held==Battle.FullAt(Hero))audio.Play(Cue.Overtone,.5f*Config.Sound,true);
        }
        ShowRuins();
        SiegeSound();meter?.Section("kamera");
        audio.Background(dangerUntil>Time);
        Shake*=.745f;
        foreach(var f in Sim.Fields)
            if(f.Kind==FieldKind.Shock && f.Born==Time && Figures.TryGetValue(f.Owner,out var mage))mage.Body?.Snap(Time);
        int fanVoice=-1,splitVoice=-1;
        foreach(var flash in Sim.Events)
        {
            feedback.Add(flash);
            if(flash.Spark is Spark.Contact or Spark.Absorbed && Figures.TryGetValue(flash.Target,out var receiver))
                receiver.Stagger(flash);
            if((flash.Spark==Spark.Contact && flash.Amount>=(Sim.At(flash.Actor)?.Kind==Kind.Nyra?40:60) || flash.Spark==Spark.Critical) && Figures.TryGetValue(flash.Actor,out var hitter) &&
               hitter.Kind is Kind.Kael or Kind.Nyra or Kind.Orren or Kind.Fenna)
                hitter.Body?.Strike(flash.Tick);
            if(flash.Spark==Spark.Discharge && Figures.TryGetValue(flash.Actor,out var caster))caster.Body?.Snap(flash.Tick,flash.Target<0);
            bool answer=flash.Spark==Spark.Answer;
            if((answer || flash.Spark==Spark.Erupt) && flash.Step==(int)Element.Water && flash.Target<0 && Sim.At(flash.Actor) is {Kind:Kind.Thessa} well)
                foreach(var v in Sim.Actors)
                    if(v.Alive && v.Stunned>flash.Tick+Battle.JetLift/2 && Sim.Enemies(well,v) && V.Distance(v.At,flash.At)<(answer?flash.Amount*.01f:Battle.JetRadius+.55f)+v.Radius && Figures.TryGetValue(v.Id,out var tossed))
                        tossed.Launch(flash.Tick,Battle.JetLift,true);
            if(flash.Spark==Spark.Launch && Figures.TryGetValue(flash.Target,out var puppet))
                puppet.Launch(flash.Tick,flash.Amount);
            bool interrupted=flash.Spark==Spark.Break && Sim.At(flash.Target)?.Stunned>flash.Tick;
            if(interrupted)
            {
                if(Figures.TryGetValue(flash.Target,out var broken))broken.Body?.Interrupt(flash.Tick);
                audio.CancelWindup(flash.Target);
            }
            if(!Config.NoShake && !Config.Reduced && (flash.Target==Hero.Id || flash.Actor==Hero.Id))
                Shake=flash.Spark switch {Spark.Guard=>.115f,Spark.Contact=>.027f+.071f*Mathf.SmoothStep(38,151,flash.Amount),Spark.Burst=>.133f,Spark.Critical=>.092f,_=>Shake};
            if(!Config.NoShake && !Config.Reduced)Shake=Max(Shake,Max(Quake(flash),NightQuake(flash)));
            var author=Sim.At(flash.Actor);
            bool cantor=author?.Kind==Kind.Sera;
            if(cantor && flash.Spark==Spark.Cancel && flash.Slot==Slot.R)audio.CancelWindup(flash.Actor);
            bool sign=flash.Spark==Spark.Windup && flash.Slot==Slot.R && author?.Player==true;
            float distance=V.Distance(flash.At,Hero.At);
            if(sign || flash.Actor==Hero.Id)distance=Min(distance,V.Distance(author!.At,Hero.At));
            if(!Muted && Config.Sound>0 && distance<20)
            {
                int technique=author?.Kind==Kind.Liora?author.Build.Technique(flash.Slot):-1;
                // The five shafts are one sound with offset transients.
                if(technique==3 && flash.Spark==Spark.Cast)
                {
                    if(fanVoice==flash.Actor)continue;
                    fanVoice=flash.Actor;
                }
                bool weaver=author?.Kind==Kind.Iven;
                int rune=weaver?author!.Build.Technique(flash.Slot):-1;
                if(weaver && flash.Spark==Spark.Cast && flash.Slot==Slot.Q && flash.Amount==42)
                {
                    if(splitVoice==flash.Actor)continue;
                    splitVoice=flash.Actor;
                }
                int sword=author?.Kind==Kind.Kael?author.Build.Technique(flash.Slot):-1;
                Cue? own=null;
                bool magic=author?.Kind==Kind.Thessa && ElementCue(flash,out own);
                var cue=flash.Spark switch {
                    _ when magic=>own,
                    _ when author?.Kind==Kind.Nyra && NightCue(flash,out own)=>own,
                    Spark.Tempo when author==Hero && flash.Slot!=Slot.R=>Cue.Breath,
                    Spark.Daybreak=>Cue.Chandelier,
                    Spark.March=>flash.Amount>2?Cue.Benediction:Cue.Pilgrim,
                    Spark.BreakVoice=>Cue.StrikeBell,
                    Spark.Canon=>flash.Amount>0?Cue.Antiphon:Cue.Cantor,
                    Spark.Refrain=>flash.Amount>0?Cue.Release:Cue.Rest,
                    Spark.Harmony=>Cue.Discord,
                    Spark.RecallBell=>Cue.Peal,
                    Spark.PerfectReturn=>Cue.Overtone,
                    Spark.Conduct when author==Hero=>flash.Amount>0?Cue.Answer:Cue.Measure,
                    Spark.Anthem=>flash.Amount>0?Cue.ChoirBass:Cue.StrikeBell,
                    Spark.Cast when cantor && flash.Slot==Slot.Q=>flash.Amount==48?null:Cue.Choir,
                    Spark.Burst when cantor && flash.Slot==Slot.E=>Cue.Bronze,
                    Spark.Burst when cantor && flash.Slot==Slot.W && flash.Amount>=93=>Cue.Magnolia,
                    Spark.Break when cantor && !interrupted && flash.Slot is Slot.D or Slot.F=>Cue.Vow,
                    Spark.Step when cantor && flash.Slot is Slot.D or Slot.F=>null,
                    Spark.Windup when cantor && !sign && flash.Slot!=Slot.Basic=>null,
                    Spark.Carve=>Cue.Stylus,
                    Spark.Refraction=>Cue.Reserve,
                    Spark.Reprise=>Cue.Echo,
                    Spark.Pin=>Cue.Gemlock,
                    Spark.Fold=>Cue.Rift,
                    Spark.Deflect=>Cue.Dome,
                    Spark.Shunt=>Cue.Helix,
                    Spark.Chain when weaver=>flash.Step==(int)ActionStep.Follow || rune==3?Cue.Spool:Cue.String,
                    Spark.Windup when weaver && sign && flash.Step==(int)ActionStep.Follow=>Cue.Breaking,
                    Spark.Windup when rune==1=>Cue.Gather,
                    Spark.Windup when weaver && !sign=>null,
                    Spark.Cast when rune==0=>Cue.Prism,
                    Spark.Cast when weaver && flash.Slot==Slot.Q && flash.Amount==42=>Cue.Rain,
                    Spark.Cast when weaver && (flash.Slot==Slot.W || flash.Step==(int)ActionStep.Follow)=>null,
                    Spark.Cast when weaver=>Cue.Quartz,
                    Spark.Burst when rune==1=>Cue.Glass,
                    Spark.Burst when weaver && flash.Amount==0 && author!.Build.A==4=>Cue.Descent,
                    Spark.Burst when weaver && flash.Amount==0 && author!.Build.C==4=>Cue.Dome,
                    Spark.Burst when weaver && flash.Amount==0 && author!.Build.B==4=>Cue.Tide,
                    Spark.Windup when sign && author?.Kind==Kind.Kael && flash.Step==(int)ActionStep.Follow=>Cue.Uphold,
                    Spark.Verdict=>flash.Amount==4?Cue.Splinter:Cue.Riven,
                    Spark.Seal when author==Hero=>Cue.Inlay,
                    Spark.Capture=>Cue.Rebound,
                    Spark.Guard when sword==1 && flash.Target<0=>Cue.Brace,
                    Spark.Crossstep=>Cue.Strafe,
                    Spark.Lunge when author?.Kind==Kind.Kael=>Cue.Windlass,
                    Spark.Cast when author?.Kind==Kind.Kael && (flash.Slot==Slot.W || sword==1)=>Cue.Backlash,
                    Spark.Cast when author?.Kind==Kind.Kael && flash.Slot==Slot.E=>Cue.Fetters,
                    Spark.Cut when author?.Kind==Kind.Kael && flash.Slot==Slot.Q=>(ActionStep)flash.Step switch
                    {
                        ActionStep.Second=>Cue.Reap, ActionStep.Third=>Cue.Upstroke,
                        ActionStep.Follow=>Cue.Pierce, _=>Cue.Sweep
                    },
                    Spark.Cut when author?.Kind==Kind.Kael && (flash.Slot==Slot.W || sword==1)=>null,
                    Spark.Oath or Spark.Swap when author?.Kind==Kind.Kael=>Cue.Banner,
                    Spark.Windup when sword is 0 or 3 && flash.Step==0=>Cue.Brace,
                    Spark.Windup when sword==4=>Cue.Windlass,
                    Spark.Windup when sword==5=>Cue.Fetters,
                    Spark.Windup when sign=>author!.Kind switch {
                        Kind.Kael=>Cue.Clasp,Kind.Iven=>Cue.RuneRise,Kind.Liora=>Cue.Draw,Kind.Sera=>Cue.FirstBell,
                        Kind.Orren=>Cue.Plate,Kind.Nyra=>Cue.Veil,Kind.Fenna=>Cue.Signal,_=>Cue.Rotor},
                    Spark.Burst when author?.Kind==Kind.Iven && flash.Slot==Slot.R=>Cue.RuneFall,
                    Spark.Break when interrupted=>Cue.Fracture,
                    Spark.Step=>author?.Kind==Kind.Nyra?Cue.Dash:Cue.Footsteps,
                    Spark.Cancel when author==Hero=>Cue.Feint,
                    Spark.Service when author?.Kind==Kind.Kael && flash.Amount==(int)Service.Span=>Cue.Cables,
                    Spark.Service when Province.Zone(flash.At)==Region.Foundry=>Cue.Turn,
                    Spark.Windup when author?.Kind==Kind.Founder=>flash.Slot==Slot.R?Cue.Toll:Cue.Stone,
                    Spark.Windup when author?.Kind==Kind.Bumble=>Cue.Nectar,
                    Spark.Burst when author?.Kind==Kind.Bumble=>Cue.Sneeze,
                    Spark.Windup when author?.Kind==Kind.Boar=>Cue.Trot,
                    Spark.Burst when author?.Kind==Kind.Boar=>Cue.Basket,
                    Spark.Windup when author?.Kind==Kind.Crab=>Cue.Rattle,
                    Spark.Burst when author?.Kind==Kind.Crab=>Cue.Snapper,
                    Spark.Windup when author?.Kind==Kind.Heron=>Cue.Bobber,
                    Spark.Burst when author?.Kind==Kind.Heron=>Cue.Harpoon,
                    Spark.Windup when author?.Kind==Kind.Newt=>Cue.Hiss,
                    Spark.Burst when author?.Kind==Kind.Founder=>Cue.Smith,
                    Spark.Windup when author?.Kind==Kind.Moth=>Cue.Lullaby,
                    Spark.Windup when author?.Kind is Kind.Ram or Kind.Stag=>Cue.Horn,
                    Spark.Windup when author?.Kind is Kind.Cairn or Kind.Matriarch=>Cue.Stone,
                    Spark.Break when author?.Kind==Kind.Stag=>Cue.Slam,
                    Spark.Burst when author?.Kind==Kind.Matriarch=>Cue.Avalanche,
                    Spark.Burst when author?.Kind is Kind.Fenna or Kind.Lynx=>Cue.Twin,
                    Spark.Ping or Spark.Chain when author?.Kind==Kind.Fenna && flash.Slot is Slot.W or Slot.E=>Cue.Whistle,
                    Spark.Cast or Spark.Cut when author?.Kind is Kind.Fenna or Kind.Lynx=>Cue.Claw,
                    Spark.Windup when author?.Pet==true=>null,
                    Spark.Alert or Spark.Burst when author?.Kind==Kind.Tamo=>Cue.Blowoff,
                    Spark.Rise or Spark.Swap or Spark.Guard when author?.Kind==Kind.Tamo=>Cue.Latch,
                    Spark.Cast when author?.Kind is Kind.Turret or Kind.Tamo=>Cue.Muzzle,
                    Spark.Burst when author?.Kind==Kind.Orren && flash.Slot==Slot.R=>Cue.Barrage,
                    Spark.Guard or Spark.Cut or Spark.Counter when author?.Kind==Kind.Orren=>Cue.Buckler,
                    Spark.Burst when author?.Kind==Kind.Nyra=>Cue.Moonset,
                    Spark.Knot=>Cue.Knot,
                    Spark.Critical=>Cue.Critical,
                    Spark.Unveil=>Cue.Veil,
                    Spark.Elude=>Cue.Slip,
                    Spark.Rise when flash.Amount>0=>Cue.Benediction,
                    Spark.Swap or Spark.Chain when author?.Kind==Kind.Nyra=>Cue.Fold,
                    Spark.Cut or Spark.Cast when author?.Kind==Kind.Nyra=>Cue.Crescent,
                    Spark.Burst when author?.Kind==Kind.Sera && flash.Slot==Slot.R=>flash.Amount<0?Cue.Hush:Cue.Cadence,
                    Spark.Burst when author?.Kind==Kind.Sera && flash.Slot==Slot.W && flash.Amount>0=>Cue.Heart,
                    Spark.Burst or Spark.Cast when author?.Kind==Kind.Sera=>Cue.Chime,
                    Spark.Feather=>Cue.Pin,
                    Spark.Crosscut=>Cue.Cross,
                    Spark.Reaim=>Cue.Bearing,
                    Spark.Windup when author?.Kind==Kind.Liora && flash.Slot==Slot.E=>Cue.Vault,
                    Spark.Windup when technique==2=>Cue.Bird,
                    Spark.Windup when technique==0=>Cue.Vane,
                    Spark.Windup when technique==4=>Cue.Slip,
                    Spark.Burst when author?.Kind==Kind.Liora && flash.Slot==Slot.W=>Cue.Loop,
                    Spark.Burst when author?.Kind==Kind.Liora=>Cue.Gale,
                    Spark.Cast when technique==3=>Cue.Flock,
                    Spark.Cast when author?.Kind==Kind.Liora && flash.Slot==Slot.Q && flash.Amount>=150=>Cue.Loose,
                    Spark.Cast when author?.Kind==Kind.Liora && flash.Slot!=Slot.R=>Cue.Bow,
                    Spark.Guard=>Cue.Parry,Spark.Chain=>Cue.Tether,Spark.Fall=>Cue.Down,
                    Spark.Dodge or Spark.Lunge=>Cue.Dash,Spark.Cut=>Cue.Slash,
                    Spark.Burst=>Cue.Awaken,Spark.Cast=>Cue.Cast,
                    Spark.Absorbed=>Cue.Shell,
                    Spark.Slipped=>Cue.Slip,
                    Spark.Heal when author?.Kind!=Kind.Sera && (flash.Target==Hero.Id || author==Hero)=>Cue.Heart,
                    Spark.Obstructed when author==Hero=>Cue.Sand,
                    Spark.Contact when flash.Amount>=88=>Cue.Crack,
                    Spark.Contact=>flash.Target==Hero.Id?Cue.Hurt:Cue.Hit,
                    Spark.Windup when flash.Slot==Slot.R || flash.Actor!=Hero.Id=>Cue.Warn,
                    _=>(Cue?)null
                };
                if(cue.HasValue)
                {
                    float d=distance;
                    bool local=author==Hero || flash.Target==Hero.Id;
                    bool warning=author?.Kind==Kind.Iven && author.Side!=Hero.Side &&
                        flash.Slot==Slot.R && flash.Spark is Spark.Burst or Spark.Windup;
                    float gain=local?1f:.62f;
                    if(flash.Spark is Spark.Capture or Spark.Seal)gain*=.73f;
                    if(cantor && flash.Spark is Spark.Tempo or Spark.Harmony or Spark.Anthem)gain*=.77f;
                    if(!local && InMatch && View?.People.Arena?.Fort!=null)
                    {
                        if(flash.Spark==Spark.Heal || d>10 && flash.Slot!=Slot.R)continue;
                        gain=(flash.Slot==Slot.R?.59f:.39f)*(1-.57f*Mathf.SmoothStep(2,12,d));
                        if(warning)gain=.87f;
                    }
                    audio.Play(cue.Value,Config.Sound*gain*(1-.032f*d),local || warning,sign?flash.Actor:-1);
                    if(Options.Has("--cues") && (Example!=null || flash.Slot==Slot.R || local))
                        GD.Print($"CUE {Time} event={flash.Tick} {author?.Kind} {flash.Slot} {flash.Spark} {cue.Value} focus={local||warning}");
                }
            }
        }
        Lens.HOffset=Shake*Sin(Time*2.7f);Lens.VOffset=Shake*Cos(Time*2.3f);
        feedback.RemoveAll(f=>Time-f.Tick>51);
        bool raisedOne=false;
        foreach(var u in Sim.Actors)
        {
            // The bell carp is already swimming in the lake before it becomes a target.
            if(u.Kind==Kind.Iria && Lake.Below(Hero.At))continue;
            if(u.Hidden || V.DistanceSquared(u.At,Hero.At)>45*45)
            {
                if(Figures.TryGetValue(u.Id,out var away))away.Parent.Visible=false;
                continue;
            }
            if(!Figures.TryGetValue(u.Id,out var puppet) || puppet.Kind!=u.Kind)
            {
                // A herd arrives far outside the view. One body per step is plenty.
                if(raisedOne && !reset && V.DistanceSquared(u.At,Hero.At)>24*24)continue;
                raisedOne=true;
                puppet?.Parent.QueueFree();
                meter?.Section("figuren");
                Figures[u.Id]=puppet=new Puppet(this,bank,u.Kind);
                meter?.Section("tier_"+u.Kind);
            }
            if(smoothFrames)puppet.ResumePose();
            if((u.Player || u.Kind==Kind.Lynx) && Land!=null)Land.Seat(puppet,u,View?.People.Whale);
            puppet.Parent.Visible=!u.Hidden && (u==Hero || Sim.Sight(Hero,u) || (u.Hp==0 && Time-u.LostAt<105));
            if(!puppet.Parent.Visible)continue;
            if(smoothFrames && Linked && View?.People.Whale?.Riding(u.Id)!=true)
                puppet.HoldPose(u,Clock,reset,u==Hero?localWalk:null);
            puppet.Body?.Emblem(!InMatch || View?.People.Arena?.Fort==null?0:u==Hero?1:u.Side==Hero.Side?2:3);
            var info=View?.People.Players.FirstOrDefault(x=>x.Id==u.Id);
            if(u.Player)puppet.FollowWith(info,u,Time,InMatch || Riding || V.DistanceSquared(u.At,Hero.At)>22*22);
            var gesture=info==null || info.Gesture==Gesture.None ||
                info.Gesture==Gesture.Song && info.Beat>Time?"":info.Gesture.ToString();
            int poseAge=Math.Max(0,Time-(info?.EmoteTick??0));
            if(info is {Working:>=0})
            {
                gesture="Work"+info.Working;
                int duration=u.Kind==Kind.Iven && info.Working==0?120:48;
                poseAge=(int)MathF.Round(60f*(Time+duration-info.Complete)/duration);
            }
            if(u.Kind==Kind.Nyra && puppet.Body!=null)puppet.Body.held=Sim.InHand(u);
            puppet.Update(u,Time,u.LinkEnd>Time || Sim.Shots.Any(s=>s.Kind==ShotKind.Chain && s.Owner==u.Id),
                gesture,poseAge,V.DistanceSquared(u.At,Hero.At)>19*19);
        }
        effects.Show(this);
        ui.QueueRedraw();meter?.Section("figuren");meter?.EndPaint();
    }

    void Capture()
    {
        if(stopping>0 || Options.Has("--books"))return;
        if(Options.Has("--ui-test"))
        {
            if(Clock is 4 or 10 or 25 or 43)
            {
                using var still=GetViewport().GetTexture().GetImage();
                if(still.SavePng($"{Proof}/ui-{Clock}.png")!=Error.Ok)GetTree().Quit(1);
            }
            return;
        }
        if(Clock is not (4 or 45 or 86 or 123 or 144 or 167 or 196 or 228 or 249 or 278 or 305))return;
        using var img=GetViewport().GetTexture().GetImage();
        if(img.SavePng($"{Proof}/{Hero.Kind}-cast-{Clock}.png")!=Error.Ok){GetTree().Quit(1);return;}
        if(Clock==305){ GD.Print($"COMBAT_CAPTURE_OK {Hero.Kind} · {Hero.Stats.Damage}"); CloseGame(); }
    }
}
