using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal bool AtDoor;
    internal int JourneyChoice;
    internal int ProfileSlot;
    internal bool BackAvailable=>!AtDoor && Options.Has("--menu");
    internal string SlotName=>Options.Value("--profile",ProfileSlot==0?"Profil":$"Gast{ProfileSlot}");
    internal bool Alone=>Options.Has("--alone") || Config.TravelAlone;
    internal void ToggleEscort()
    {
        if(Options.Has("--alone"))return;
        Config.TravelAlone=!Config.TravelAlone;
        if(Options.Has("--door-log"))GD.Print($"DOOR_ALONE {Config.TravelAlone} {SlotName}");
    }
    internal JourneyRow? Existing=>previewRows[(int)Hero.Kind];
    internal string PreviewNotice=>slotIssues[(int)Hero.Kind]??saveIssue;
    internal readonly JourneyRow?[] previewRows=new JourneyRow?[Catalog.Available];
    readonly string?[] slotIssues=new string?[Catalog.Available];
    string saveIssue="";
    Preferences? primary;
    internal void NextSlot()
    {
        if(Options.Has("--profile"))return;
        ProfileSlot=(ProfileSlot+1)%4;LoadSlot();
    }
    void LoadSlot()
    {
        if(!Options.Has("--profile"))
        {
            Config=ProfileSlot==0?primary!:Preferences.Load(SlotName);
            ApplyPictureOptions();
            if(Options.Has("--quiet"))Config.Quiet=true;
        }
        ReadProfiles();
    }
    void ReadProfiles()
    {
        saveIssue="";
        Array.Clear(previewRows);Array.Clear(slotIssues);
        try
        {
            var files=new LocalProfiles(Preferences.Folder);
            var history=Archive.Preview(SaveFile);
            for(int i=0;i<previewRows.Length;i++)
            {
                try{previewRows[i]=files.Describe(history,SlotName,(Kind)i);}
                catch(Exception e) when(LocalProfiles.Failed(e)){slotIssues[i]="Profildatei nicht lesbar. Anderen Platz wählen.";}
            }
        }
        catch(Exception e) when(LocalProfiles.Failed(e))
        {
            saveIssue="Lokaler Spielstand nicht lesbar. Sicherung prüfen.";
        }
    }
    internal void ReturnFromGame()
    {
        if(stopping!=0)return;
        if(!BackAvailable){CloseGame();return;}
        int journey=Options.Number("--journey-choice");
        int selected=Options.Number("--return-slot");
        var selectedKind=Hero.Kind;
        if(ActiveLesson>=0 && Enum.TryParse<Kind>(Options.Value("--return-kind"),out var original)
            && Catalog.Playable(original))selectedKind=original;
        Config.Recent=selectedKind;
        Config.Save();
        Options.Scene("--hero",selectedKind.ToString(),"--return-slot",selected.ToString(),
            "--journey-choice",journey.ToString(),"--open-lessons",ActiveLesson.ToString());
        SwitchScene();
    }
    int enteredDoor;
    int greeting,lastPeal=-300;
    int service=-1;
    internal int Glimpse=>service;
    internal void WorldHint(int n)
    {
        service=n==service?-1:n;
        if(Options.Has("--door-log") && service>=0)GD.Print($"DOOR_SERVICE {Hero.Kind} {service+1} {Hero.Kit!.Travel[service].Name}");
    }
    internal void Peal()
    {
        if(Clock-lastPeal<71)return;
        lastPeal=Clock;
        if(!Muted)audio.Play(Cue.Toll,Config.Ambience*.91f);
        if(Options.Has("--door-log"))GD.Print($"DOOR_BELL {Hero.Kind} {Clock}");
    }
    bool dragging;
    internal void Salute()
    {
        enteredDoor=Clock;greeting=(greeting+1)%gestures.Length;
        if(Options.Has("--door-log"))GD.Print($"DOOR_SALUTE {Hero.Kind} {gestures[greeting]}");
    }
    static readonly string[] gestures=["Pose","Wave","Point","Song"];
    Puppet? preview,familiar;
    Unit? pet;
    Belfry? belfry;
    float heading=-.47f;
    void Welcome()
    {
        AtDoor=true;
        if(Options.Has("--imprint"))return;
        ProfileSlot=Math.Clamp(Options.Number("--return-slot",Config.LastProfile),0,3);
        JourneyChoice=Math.Clamp(Options.Number("--journey-choice"),0,3);
        primary=Config;LoadSlot();
        belfry=new(this);
        Pick((int)(Options.Has("--hero") || !Catalog.Playable(Config.Recent)?Options.Hero:Config.Recent));
        Span=5.8f;
        GD.Print("CATALLAXY_MENU_READY");
        FocusLesson=Options.Number("--open-lessons",-1);
        if(FocusLesson is >=0 and <Rows*2)ShowLessons();
    }

    internal void Pick(int index)
    {
        var kind=(Kind)((index+Catalog.Available)%Catalog.Available);
        preview?.Parent.QueueFree();
        familiar?.Parent.QueueFree();
        familiar=null;pet=null;
        preview=new(this,bank,kind);
        greeting=0;service=-1;dragging=false;
        Sim=new Battle(new Province());
        Hero=Sim.Spawn(kind,1,V.Zero);
        if(kind is Kind.Fenna or Kind.Tamo)
        {
            var friend=kind==Kind.Fenna?Kind.Lynx:Kind.Turret;
            familiar=new(this,bank,friend);
            pet=Sim.Spawn(friend,1,new V(1.33f,-.41f));
            pet.Owner=Hero.Id;
            pet.SpawnTick=Clock;
            pet.Face=pet.Bearing=V.Normalize(new V(-.895f,1));
            familiar.Parent.Scale=Vector3.One*.878f;
        }
        enteredDoor=Clock;
        heading=-.49f;
        if(Options.Has("--door-log"))GD.Print($"DOOR_PICK {Hero.Kind} {pet?.Kind.ToString()??"-"}");
    }

    void SaveChoice()
    {
        Config.Recent=Hero.Kind;
        if(!Options.Has("--profile"))
        {
            primary!.LastProfile=ProfileSlot;
            if(primary!=Config)primary.Save();
        }
        if(!Options.Has("--menu-check"))Config.Save();
    }
    internal void Go()
    {
        if(stopping!=0)return;
        SaveChoice();
        Options.Scene("--chosen","--hero",Hero.Kind.ToString(),"--profile",SlotName,
            "--return-slot",ProfileSlot.ToString(),"--journey-choice",JourneyChoice.ToString(),
            JourneyChoice switch {1=>"--join",2=>"--train",_=>"--solo"},
            JourneyChoice==3?"--siege":JourneyChoice==0 && Alone?"--alone":"--adventure");
        SwitchScene();
    }
    void SwitchScene()
    {
        regionMusic?.Stop();
        audio.Stop();
        stopping=10;
        Replace();
    }

    async void Replace()
    {
        SetPhysicsProcess(false);SetProcessUnhandledInput(false);
        var parent=GetParent();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        parent.RemoveChild(this);
        QueueFree();
        parent.AddChild(new Playfield());
    }

    void WelcomeKey(InputEvent evt)
    {
        if(evt is InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Left} mouse)
        {
            Pointer=mouse.Position;
            dragging=!ui.Click(Pointer) && Pointer.X>575;
        }
        if(evt is InputEventMouseButton{Pressed:false,ButtonIndex:MouseButton.Left})
        {
            if(dragging && Options.Has("--door-log"))GD.Print(FormattableString.Invariant($"DOOR_TURN {Hero.Kind} {heading:0.000}"));
            dragging=false;
        }
        if(evt is InputEventMouseMotion delta && dragging)
        {
            if(!Input.IsMouseButtonPressed(MouseButton.Left))dragging=false;
            else heading+=delta.Relative.X*.011f;
        }
        if(evt is not InputEventKey{Pressed:true,Echo:false} k)return;
        switch(k.Keycode)
        {
            case Key.B when JourneyChoice==0:ToggleEscort();break;
            case Key.U:ShowLessons();break;
            case Key.Space:Salute();break;
            case Key.Key1:case Key.Key2:case Key.Key3:WorldHint((int)(k.Keycode-Key.Key1));break;
            case Key.G:Peal();break;
            case Key.Left:Pick((int)Hero.Kind-1);break;
            case Key.Right:Pick((int)Hero.Kind+1);break;
            case Key.Up:JourneyChoice=(JourneyChoice+3)%4;break;
            case Key.Down:JourneyChoice=(JourneyChoice+1)%4;break;
            case Key.Enter:case Key.KpEnter:Go();break;
            case Key.Escape:CloseGame();break;
            case Key.Tab:NextSlot();break;
        }
    }

    void WelcomeStep()
    {
        if(Options.Has("--imprint")){ShowImprint();return;}
        if(Options.Has("--menu-gallery"))
        {
            int cycle=Options.Number("--period",138);
            cycle=Math.Max(120,cycle);
            int frame=Clock%cycle;
            if(Clock==cycle*Catalog.Available)
            {
                GD.Print("BELL_GALLERY_OK");CloseGame();return;
            }
            if(Clock==1 || frame==0)Pick(Clock/cycle);
            if(frame is 41 or 104)Snap(frame<80?"Gruss":"Warte");
            if(frame==127 && cycle>212){Salute();WorldHint((int)Hero.Kind%3);}
            if(Clock==18)Peal();
        }
        if(Input.IsKeyPressed(Key.D))heading+=.043f;
        if(Input.IsKeyPressed(Key.A))heading-=.043f;
        Pointer=GetViewport().GetMousePosition();
        var focus=Clearing.Ground(Hero.At,1.235f)+new Vector3(-2.062f,0,0);
        const float tilt=.214f;
        Place(new(focus,tilt,Span*.5f/half));
        float yaw=heading+.077f*Sin(Clock*.021f);
        Hero.Face=new V(Sin(yaw),Cos(yaw));
        belfry!.Visit(Clock,Config.Reduced || Config.NoShake,Clock-lastPeal);
        int elapsed=Clock-enteredDoor;
        int duration=greeting==3?Realm.Bar*2:81;
        if(pet!=null && familiar!=null)
        {
            var facing=-.87f+.18f*Sin(.04f*Clock);
            if(Clock-lastPeal<65)facing=2.75f;
            pet.Face=pet.Bearing=new V(Sin(facing),Cos(facing));
            familiar.Update(pet,Clock,false);
        }
        preview!.Parent.Scale=Vector3.One*(Hero.Kind==Kind.Kael?.913f:.979f);
        preview.Body!.Pose(Hero,Clock,gesture:elapsed<duration?gestures[greeting]:"",gestureTick:elapsed);
        if(DisplayServer.GetName()!="headless")
        {
            regionMusic??=new Song(this);
            regionMusic.Visit(Hero,Clock);
        }
        ui.QueueRedraw();
        if(Options.Has("--menu-check"))
        {
            if(Clock==54 || Clock==146)Snap("auswahl");
            if(Clock==70)Pick(Catalog.Available-1);
            if(Clock==160){JourneyChoice=Options.Has("--solo-check")?0:2;Go();}
        }
    }
}

internal partial class Overlay
{
    void FrontPage()
    {
        DrawRect(new Rect2(0,0,390,810),ink);
        for(int i=0;i<354;i++)
            DrawRect(new Rect2(i+390,0,1.02f,810),Fade(ink,1-Mathf.SmoothStep(.266f,.971f,i/354f)));
        DrawRect(new Rect2(0,0,1440,9),ink);
        DrawRect(new Rect2(0,801,1440,9),ink);
        for(int i=0;i<2;i++)
        {
            float x=26+5*i;
            Line(new(x,48),new(x,761),i==0?border:Fade(gold,.28f),i==0?1.64f:.82f);
            Diamond(new(x,48),i==0?6:3,gold);Diamond(new(x,761),i==0?6:3,gold);
        }
        Insignia(new(125,94),.978f);
        LabelAt("Catallaxy",192,78,67,pale,true,0,367);
        LabelAt("T H E    W O R L D    W E    M A D E",363,137,15,gold,false,1);
        Line(new(201,137),new(228,137),border);Diamond(new(228,137),3,gold);
        Line(new(501,137),new(528,137),border);Diamond(new(501,137),3,gold);
        LabelAt("Deine Figur",72,204,21,white,true);
        Btn(398,182,155,40,Options.Value("--profile",Game.ProfileSlot==0?"Mein Profil":$"Gast {Game.ProfileSlot}"),
            Game.NextSlot,false,16,Options.Has("--profile"));
        for(int i=0;i<Catalog.Available;i++)
        {
            int k=i;
            bool picked=k==(int)Me.Kind;
            int x=72+i%5*97,top=238+i/5*48;
            var kind=(Kind)i;
            var glow=new Color(Catalog.Get(kind).Color).Lerp(pale,.37f);
            var hit=new Rect2(x,top,92,41);
            bool over=hit.HasPoint(Cursor);
            Box(hit,picked?new Color("244751"):over?new Color("284055"):new Color("112936"),picked?gold:over?pale:new("3e515d"),5,picked?2:1);
            Symbol(new Vector2(x+17,top+21),kind switch {Kind.Iven=>3,Kind.Sera=>4,Kind.Orren or Kind.Fenna or Kind.Tamo=>2,_=>1},glow,kind);
            LabelAt(kind.ToString(),x+58,top+20,16,picked?gold:over?white:muted,false,1,56);
            buttons.Add((hit,()=>Game.Pick(k)));
            if(Game.previewRows[k]!=null)Diamond(new(x+86,top+7),4,mint);
        }
        int y=Catalog.Available>4?385:353;
        LabelAt("Aufbruch",72,y-24,21,white,true);
        string[] names=["Solo","Beitreten","Üben","Grauwacht"];
        string[] details=[Game.Alone?"Allein mit gespeichertem Fortschritt":"Mit Begleitung und gespeichertem Fortschritt","In eine laufende lokale Welt","Talente, Techniken und Gegenwehr","Belagerung mit 8 oder 32 Plätzen"];
        for(int j=0;j<names.Length;j++)
        {
            int k=j;
            bool active=Game.JourneyChoice==k;
            var r=new Rect2(72,y+4+j*53,481,47);
            bool over=r.HasPoint(Cursor);
            Box(r,over?slate:active?new Color("1e424c"):Fade(leather,.91f),active?gold:over?muted:slate,6,active?2:1);
            Diamond(new(91,r.GetCenter().Y),active?6:3,active?gold:muted);
            LabelAt(names[j],107,r.GetCenter().Y,18,active?gold:white);
            buttons.Add((r,()=>Game.JourneyChoice=k));
            if(j==0 && active && !Options.Has("--alone"))
            {
                string guide=Me.Kind==Kind.Iven?"Kael":"Iven";
                LabelAt("Fortschritt speichern",207,r.GetCenter().Y,15,muted,false,0,171);
                Btn(383,r.Position.Y+6,161,35,Game.Alone?"B    Allein":"B    Mit "+guide,
                    Game.ToggleEscort,!Game.Alone,16);
            }
            else LabelAt(details[j],207,r.GetCenter().Y,15,muted,false,0,330);
        }
        bool study=Game.JourneyChoice==2;
        var play=new Rect2(72,622,study?257:481,65);
        Box(play.Grow(3),Fade(gold,.17f),border,11,1);
        Box(play,play.HasPoint(Cursor)?pale:gold,border,10,2);
        if(!study)foreach(int sign in new[]{-1,1})
        {
            float edge=312+201*sign;
            Diamond(new(edge,654),8,border);
            Diamond(new(edge,654),4,pale);
            Line(new(edge-10*sign,654),new(edge-54*sign,654),border,1.3f);
        }
        var current=Game.Existing;
        string action=Game.JourneyChoice switch {1=>"Beitreten",2=>"Frei üben",3=>"Zur Festung",_=>current!=null?"Weiterspielen":"Losspielen"};
        LabelAt(action,play.GetCenter().X,653,26,ink,true,1);
        buttons.Add((play,Game.Go));
        if(study)Btn(343,622,210,65,"U    Alle Übungen",Game.ShowLessons,true,19);
        string saved=Game.PreviewNotice!=""?Game.PreviewNotice:current==null?
            "Neues Abenteuer in Brückenhain":
            $"{(Catalog.Sheeted(current.Kind)?$"Base {Sheet.Base(current.Experience)}, Job {Sheet.Job(current.Experience)}":$"Stufe {current.Level}")}   ·   {Province.Name(current.Area)}    ·    Rast bei {Province.Place(current.Home).Name}";
        if(study && Game.PreviewNotice=="")saved="Freie Talentwahl   ·   Das Abenteuer bleibt gespeichert";
        LabelAt(saved,73,712,17,Game.PreviewNotice!=""?rose:mint,false,0,500);
        if(Config.Warning!="")LabelAt(Config.Warning,72,737,14,rose,false,0,481);
        LabelAt("Pfeile   Auswählen     Tab   Profil     Enter   Start     Esc   Ende",72,764,16,muted,false,0,485);
        var bellArea=new Rect2(1191,62,136,146);
        buttons.Add((bellArea,Game.Peal));
        if(bellArea.HasPoint(Cursor))TextAt("G   Läuten",new(1256,229),17,pale,false,1,100,true);
        float mid=1010;
        var kit=Me.Kit!;
        var surface=new Rect2(mid-333,595,666,183);
        Framed(surface);
        Line(new(mid-251,666),new(mid+251,666),Fade(gold,.39f));
        Diamond(new(mid,666),6,gold);
        LabelAt(Me.Kind.ToString()+"   ·   "+kit.Title,mid,630,28,pale,true,1,580);
        int page=Game.Glimpse;
        for(int i=0;i<3;i++)
        {
            var r=new Rect2(mid-307+i*206,712,201,31);
            if(page<0 && r.HasPoint(Cursor))page=i;
        }
        LabelAt(page==-1?kit.Trait:kit.Travel[page].Action,mid,690,18,page==-1?white:mint,false,1,612);
        for(int i=0;i<3;i++)
        {
            int k=i;
            var r=new Rect2(mid-307+i*206,712,201,31);
            bool active=page==i;
            Box(r,active?new Color("23504e"):leather,active?gold:slate,5);
            LabelAt((i+1).ToString(),r.Position.X+14,727,14,active?gold:muted,false,1);
            LabelAt(kit.Travel[i].Name,r.GetCenter().X+6,727,16,active?gold:mint,false,1,166);
            buttons.Add((r,()=>Game.WorldHint(k)));
        }
        LabelAt("A / D    Drehen     ·     Leertaste    Gesten     ·     G    Glocke",mid,759,14,muted,false,1,606);
    }
}
