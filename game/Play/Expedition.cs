using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed class LocalHost : IDisposable
{
    readonly Process process;
    public int Port {get;private set;}
    readonly System.Threading.Tasks.Task<string?> greeting;
    readonly long began;
    bool closed;
    public bool Running=>!closed && !process.HasExited;
    public LocalHost()
    {
        string lib=Path.GetFullPath("../server/bin/Release/net10.0/Server.dll",ProjectSettings.GlobalizePath("res://"));
        string path=Playfield.SaveFile;
        string? dotnet=System.Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if(string.IsNullOrEmpty(dotnet) || !File.Exists(Path.Combine(dotnet,"dotnet")))
            dotnet=Path.GetFullPath("../.tools/dotnet",ProjectSettings.GlobalizePath("res://"));
        if(!File.Exists(Path.Combine(dotnet,"dotnet")) || !File.Exists(lib))
            throw new IOException("Weltprogramm fehlt. Über das Startskript öffnen.");
        var start=new ProcessStartInfo(Path.Combine(dotnet,"dotnet"))
            {UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardInput=true};
        foreach(string arg in new[]{lib,"--save",path,"--port",Options.Value("--port",Wire.Port.ToString()),
            "--parent",System.Environment.ProcessId.ToString(),"--idle","120","--watch-input"})
            start.ArgumentList.Add(arg);
        if(!Options.Has("--alone"))start.ArgumentList.Add("--companion");
        process=Process.Start(start)??throw new IOException("Welt konnte nicht gestartet werden");
        began=Stopwatch.GetTimestamp();
        try{greeting=process.StandardOutput.ReadLineAsync();}
        catch{Dispose();throw;}
    }

    // Do not block the window on the disk or on a second CLR starting up.
    public bool Announced()
    {
        if(Port!=0 && Running)return true;
        try
        {
            if(!greeting.IsCompleted)
            {
                if(Stopwatch.GetElapsedTime(began).TotalSeconds<8)return false;
                throw new IOException("Welt antwortet nicht. Erneut versuchen.");
            }
            string? marker=greeting.GetAwaiter().GetResult();
            if(marker==null || !marker.StartsWith("CATALLAXY_WORLD_READY ") || !int.TryParse(marker.Split(' ')[1],out int ready))
                throw new IOException(marker switch {
                    "CATALLAXY_WORLD_REFUSED PORT"=>"Port belegt. Eine laufende Welt über Beitreten öffnen.",
                    "CATALLAXY_WORLD_REFUSED ARCHIVE"=>"Spielstand nicht lesbar. Sicherung prüfen.",
                    "CATALLAXY_WORLD_REFUSED ACCESS"=>"Kein Zugriff auf den Speicherordner.",
                    "CATALLAXY_WORLD_REFUSED LIBRARY"=>"SQLite fehlt. Installation prüfen.",
                    "CATALLAXY_WORLD_REFUSED OPTION"=>"Ungültige Weltoption.",
                    _=>"Welt belegt oder nicht erreichbar. Bei laufender Welt Beitreten wählen."});
            GD.Print(marker);Port=ready;return true;
        }
        catch{Dispose();throw;}
    }
    public void Dispose()
    {
        if(closed)return;
        closed=true;
        try
        {
            if(!process.HasExited)process.StandardInput.Close();
            if(!process.WaitForExit(3600))
                GD.PushWarning("Die Welt speichert noch. Vor erneutem Start kurz warten.");
            else
                GD.Print($"LOCAL_WORLD_DONE exit={process.ExitCode}");
        }
        catch(Exception ex) when(ex is IOException or InvalidOperationException){GD.PushWarning(ex.Message);}
        finally{process.Dispose();}
    }
}

internal partial class Playfield
{
    Client? network;
    Playback playback=new();
    LocalHost? host;
    Login login=null!;
    int port,lastNotice,startClock;
    int lastKeyResult;
    ulong reportArrival;
    bool started;
    internal Snapshot? View=>reelFrame??playback.Frame;
    internal bool OnlineMode;
    internal bool Linked=>(network is {Closed:false} || crossingClass!=null) && View!=null;
    internal string Connecting="";
    internal Request Outgoing;
    internal Landscape? Land;
    internal int ActiveRequest;
    internal long Inspecting;
    internal bool OpenServices;
    internal int serviceIndex;
    internal int PreviewUntil;
    internal int LastLevel;

    internal static string SaveFile=>Options.Value("--save",Path.Combine(Preferences.Folder,"realm.db"));
    internal bool RetryAllowed;
    void Explore()
    {
        OnlineMode=true;
        BeginGlide();
        _=System.Threading.Tasks.Task.Run(Footpath.WarmUp);
        var kind=Options.Hero;
        meter?.Load("beginn");
        Sim=new Battle(new Province());
        Hero=Sim.Spawn(kind,1,default,new Loadout(0,0,0,0,1));
        boarding=Arrival().GetEnumerator();
        ConnectWorld();
        meter?.Load("welt");
    }
    internal void ConnectWorld()
    {
        network?.Dispose();
        network=null;startClock=Clock;reportArrival=0;
        Pad.Rejoin();lastNotice=0;playback=new();
        Outgoing=default;Inspecting=0;OpenServices=false;Conversation=null;ActiveRequest=PreviewUntil=0;
        Connecting="Der Weg nach Brückenhain";RetryAllowed=false;startingJourney=true;
        try
        {
            if(!int.TryParse(Options.Value("--port",Wire.Port.ToString()),out port) ||
                port is <0 or >65535 || port==0 && !Options.Has("--solo"))
                throw new IOException("Ungültiger lokaler Port.");
            var kind=Options.Hero;
            var files=new LocalProfiles(Preferences.Folder);
            string slot=Options.Value("--profile","Profil");
            if(Options.Has("--solo"))
            {
                History preview;
                try{preview=Archive.Preview(SaveFile);}
                catch(Exception e) when(LocalProfiles.Failed(e)){Unavailable("Spielstand nicht lesbar. Sicherung prüfen.");return;}
                files.Describe(preview,slot,kind);
            }
            string ticket=files.Open(slot,kind);
            login=new(Wire.Version,ticket,Options.Value("--name",kind.ToString()),kind);
            if(Options.Has("--solo"))
            {
                if(host is not {Running:true}){host?.Dispose();host=new LocalHost();}
            }
        }
        catch(SocketException){Unavailable("Keine lokale Welt erreichbar. Zuerst Solo oder den Weltprozess starten.");}
        catch(Exception e) when(LocalProfiles.Failed(e) || e is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException)
        {
            Unavailable(e is InvalidDataException || e.Message.StartsWith("Profil")?"Profil nicht lesbar. Einen anderen Platz wählen.":
                e is IOException && !e.Message.Contains('/')?e.Message:"Welt oder Profil nicht lesbar. Speicherort prüfen.");
        }
    }
    void OpenRoute()
    {
        try
        {
            if(host!=null)
            {
                if(!host.Announced())return;
                port=host.Port;
            }
            network=new Client(port,login,Options.Has("--delay")?new Conditions(302):null);
            startingJourney=false;startClock=Clock;
            GD.Print($"CLIENT_JOIN {login.Name} :{port}");
            meter?.Load("verbindung");
        }
        catch(SocketException){Unavailable("Keine lokale Welt erreichbar. Zuerst Solo oder den Weltprozess starten.");}
        catch(Exception e) when(LocalProfiles.Failed(e) || e is InvalidOperationException or AggregateException)
        {
            Unavailable(e is IOException && !e.Message.Contains('/')?e.Message:"Welt oder Profil nicht lesbar. Speicherort prüfen.");
        }
    }
    void Unavailable(string reason)
    {
        startingJourney=false;
        Connecting=reason;RetryAllowed=true;
        GD.Print("LOCAL_UNAVAILABLE "+reason);
        ui.QueueRedraw();
    }
    void CloseNetwork()
    {
        boarding?.Dispose();boarding=null;
        network?.Dispose();host?.Dispose();
    }
    internal void Send(Request request)
    {
        if(!Linked)return;
        Outgoing=request;Destination=null;chasing=false;
        Open(Layer.Game);
        OpenServices=false;
    }
    internal void Use()
    {
        if(View==null)return;
        if(InMatch)
        {
            if(View.People.Arena is {Fort:{} siege} war)
            {
                int key=Siege.Near(Hero.At);
                if(key>=0){Send(new(Verb.SiegeUse,war.Id,key));return;}
                Note("Winde oder Glocke aus der Nähe bedienen");return;
            }
            Note(Pad.Keys.Label(Button.Match)+"   ·   Stand der Runde");return;
        }
        ui.ResetPage();
        if(Pad.Panel==Layer.Dialog || Pad.Panel==Layer.Social)
        {Inspecting=0;Open(Layer.Game);return;}
        if(Hero.Alive && Province.Zone(Hero.At)==Region.Foundry && View.People.Furnace is FurnaceView f &&
            Foundry.NeedsValve(f.Phase) && Foundry.Turnable(f.Valve,Hero.At))
        {
            Send(new(Verb.Operate,f.Id,(int)(f.Valve==0?Handle.Copper:Handle.Jade)));return;
        }
        if(Pad.Panel==Layer.Game && TouchLake(Lake.NextTo(Hero.At,View.You.Data.Bag.Worn)))return;
        if(MountainKey(View.People.Whale))return;
        if(Pad.Panel==Layer.Game && Land?.Occupied is {} room && Hero.Alive && !Hero.InCombat(Time)){Speak(room);return;}
        if(Pad.Panel==Layer.Game && Threshold() is {} home){WalkToDoor(home,false);return;}
        Inspecting=0;
        Open(Layer.Dialog);
    }
    internal void Inspect(long id)
    {
        Inspecting=id;
        ActiveRequest=Pad.Sequence+1;
        PreviewUntil=Time+500;
        Send(new(Province.Arrival(id,out _)?Verb.Visit:Verb.Inspect,id));
    }
    internal void EnterService(int index)
    {
        if(View==null || View.You.Casting!=null)return;
        if((View.You.Data.WorldSkills&(1<<index))==0){Note($"Wegprobe ab Stufe {index+1}   ·   {Pad.Keys.Label(Button.Use)} am Wegstein");Open(Layer.Game);return;}
        if((Hero.Kind,index) is (Kind.Nyra,2) or (Kind.Liora,2) or (Kind.Sera,0) or (Kind.Fenna,1 or 2) or (Kind.Tamo,2) or (Kind.Thessa,2))
        {
            Open(Layer.Placement);WorldSlot=index;return;
        }
        if(Hero.Kind==Kind.Iven && index!=1 || Hero.Kind==Kind.Thessa && index==0 || Hero.Kind==Kind.Fenna && index==0)
        {
            serviceIndex=index;OpenServices=true;Open(Layer.Dialog);return;
        }
        Send(new(Verb.Service,Index:index,Aim:Aim));
    }
    void ServiceReply(Snapshot next)
    {
        if(next.You.Notice!=lastNotice)
        {
            lastNotice=next.You.Notice;
            if(next.You.HintEnd>Time)Note(next.You.Hint,next.You.HintEnd-Time);
        }
        if(Inspecting!=0 && next.You.Ack>=ActiveRequest)
        {
            if(Inspecting==next.You.Preview && Time<PreviewUntil)Open(Layer.Dialog);
            else {if(Pad.Panel==Layer.Dialog)Open(Layer.Game);Inspecting=0;}
        }
    }
    void WalkWorld()
    {
        if(network is not {Closed:false})
        {
            if(network!=null && !RetryAllowed)
            {
                GD.Print($"CLIENT_LEFT {login.Name} {network.Error}");
                Unavailable(View==null?"Welt hat den Beitritt abgelehnt. Ist das Profil bereits im Spiel?":
                    View.People.SavingSince>0?"Beim Sichern getrennt. Der letzte Fortschritt ist möglicherweise noch offen.":
                    "Verbindung unterbrochen. Beim Wiedereinstieg gilt der letzte gesicherte Stand.");
                if(Options.Has("--lake-trip")){GD.PushError("RESERVOIR_CONNECTION");GetTree().Quit(1);}
            }
            ui.QueueRedraw();
            return;
        }
        bool fresh=network.Pump();
        meter?.Section("antwort");
        bool first=View==null;
        if(fresh)
        {
            var next=network.Latest!;
            bool before=InMatch;
            bool shore=!first && Lake.Below(Hero.At)!=Lake.Below(next.Me.At);
            if(shore && Options.Has("--door-log"))GD.Print($"RESERVOIR_SHIFT {next.Sim.Now} {Clock} {(Lake.Below(next.Me.At)?"down":"up")}");
            playback.Receive(next);
            Sim=next.Sim;Hero=next.Me;
            if(Options.Has("--key-check") && Hero.LastAttempt is {Number:>0} action && action.Number!=lastKeyResult)
            {
                lastKeyResult=action.Number;
                var ally=Sim.At(action.Target);
                float gap=ally==null?-1:V.Distance(ally.At,action.Aim);
                GD.Print($"KEY_REPLY {Hero.Kind} {action.Slot} {action.Result} target={ally?.Kind} gap={gap:0.00} id={action.Number}");
            }
            if(first)
            {
                meter?.Load("willkommen");
                ClearView();Connecting="";RetryAllowed=false;
                LastLevel=next.You.Data.Level;
                if(Options.Has("--siege"))
                {
                    ui.Selected=WarMode.Siege;
                    ui.SmallSiege=Options.Has("--practice");
                    if(!InMatch)Open(Layer.War);
                }
                else if(Options.Has("--camp"))Open(Layer.War);
                GD.Print($"CLIENT_READY {Hero.Name} · id {Hero.Id} · tick {Time}");
                if(Options.Has("--key-check"))GD.Print($"KEY_START {Hero.At}");
                if(Options.Has("--door-log"))GD.Print($"ESCORT {Hero.Kind} with={Sim.At(next.You.Helper)?.Kind.ToString()??"none"} slot={SlotName}");
            }
            if(first || before!=InMatch || shore)
            {
                if(!first){Open(Layer.Game);Destination=null;chasing=false;feedback.Clear();ClearPulse();}
                ui.Versus=next.You.Data.Versus;
                if(!first && before && next.People.Report!=null)Open(Layer.Results);
            }
            ServiceReply(next);
        }
        if(View==null)
        {
            if(Clock-startClock>510 && !RetryAllowed)Unavailable("Warten auf den ersten Weltstand.");
            ui.QueueRedraw();return;
        }
        if(Options.Has("--latency-check"))TimedInput();
        if(Options.Has("--promenade"))Promenade();
        var cmd=ReadOrder();
        if(Options.Has("--key-check") && cmd.Cast!=Slot.None)
            GD.Print($"KEY_WORLD {Hero.Kind} {cmd.Cast} target={Sim.At(cmd.Selected)?.Kind} id={cmd.Number}");
        if(Options.Has("--trace-orders") && (fresh || cmd.Edge!=InputEdge.None))
            GD.Print($"STEP {Clock} sim={Time} id={cmd.Number} x={Hero.At} move={cmd.Move} edge={cmd.Edge} nav={Destination} free={Battle.FreeFeet(Hero,Time)}");
        if(Options.Has("--pair-test"))cmd=WalkPair(cmd);
        if(Options.Has("--journey"))cmd=Tour(cmd);
        if(Options.Has("--trek"))cmd=OverThePass(cmd);
        if(Options.Has("--lake-trip"))cmd=LakeTrip(cmd);
        if(Options.Has("--foundry-test"))cmd=ForgeTest(cmd);
        if(Options.Has("--choir-windows"))cmd=BothBanks(cmd);
        if(Options.Has("--party-test"))cmd=FourFriends(cmd);
        if(Options.Has("--arena-test"))cmd=Contest(cmd);
        if(Options.Has("--siege-test"))cmd=PlaySiege(cmd,fresh);
        if(Options.Has("--siege-return"))SavedSiege();
        if(Options.Has("--return-trip") && Clock>40 && !started)
        {
            started=true;
            var saved=View.You.Data;
            var last=View.People.Report;
            if(InMatch || saved.Level<5 || saved.Learned==0 || saved.Home!=Stone.Town ||
                !saved.Visited.Contains(Stone.Meadow) || Hero.Build.Points==7 || saved.WorldSkills!=7 ||
                View.People.Offers.Count!=0 || last==null || last.Winner==0)
            {
                GD.PushError($"RETURN_FAIL {Hero.Kind} level {saved.Level} {Hero.Build} {last?.Winner}");
                GetTree().Quit(1);return;
            }
            GD.Print($"RETURN_OK {Hero.Kind} level {saved.Level} talents {Hero.Build} learned {saved.Learned} home {saved.Home} visited {saved.Visited.Count} portals {View.People.Offers.Count} last {last.Id} winner {last.Winner} ticks {last.Ticks}");
            Open(Layer.Results);Snap("chronik");
        }
        if(Options.Has("--learn-check"))LearnOnTheRoad();
        if(Options.Has("--solo-check") && Clock>74 && !started)
        {
            started=true;GD.Print($"SOLO_READY {Hero.Kind} @ {Time}");Snap("solo");
        }
        if(started && Clock>140)CloseGame();
        if(stopping!=0)return;
        if(Outgoing.Verb!=Verb.None)cmd=cmd with {Move=default,Attack=false};
        network.Push(new(cmd,Outgoing));
        Outgoing=default;
        playback.Step(cmd,fresh);
        FollowSteps(first);
        Land!.SetupArena(View.People.Arena?.Mode??WarMode.Peace);
        meter?.Section("eingabe");
        Land.Visit(Hero.At,Time);
        meter?.Section("landschaft");
        Land.Lesson(View.You.Trial,Time);
        Present(first);
        if(first)
        {
            meter?.Load("bereit");
            if(Options.Has("--door-log"))reportArrival=Engine.GetProcessFrames()+1;
        }
        else if(reportArrival>0 && Engine.GetProcessFrames()>=reportArrival)
        {
            GD.Print($"ARRIVED {Hero.Kind} @ {Time}");
            reportArrival=0;
        }
        if(Options.Has("--key-check")){CheckDoorSight(first);LakeTrace();}
        if(Options.Has("--latency-check"))TimedFrame();
    }

    bool WorldKey(string key)
    {
        if(!OnlineMode)return false;
        if(!Linked)return true;
        if(key=="Escape" && Pad.Panel==Layer.Dialog)
        {
            if(Inspecting!=0)Send(new(Verb.Decline));
            Inspecting=0;OpenServices=false;Open(Layer.Game);return true;
        }
        return false;
    }

    internal void WorldButton(Button b)
    {
        if(!OnlineMode)return;
        switch(b)
        {
            case Button.Match:
                Open(Pad.Panel is Layer.War or Layer.Results?Layer.Game:Layer.War);break;
            case Button.Guide:case Button.Pouch:
                if(InMatch){Note("Im Gefecht ruht das Feldbuch.");break;}
                bool bag=b==Button.Pouch;
                if(Pad.Panel==Layer.Guide && bag==ui.BrowsingBag)Open(Layer.Game);
                else {ui.BrowseBag(bag);Open(Layer.Guide);}
                break;
            case Button.Social:if(InMatch){Note("Enter für den Teamchat");break;}ui.ResetPage();Open(Pad.Panel is Layer.Social or Layer.Guild?Layer.Game:Layer.Social);break;
            case Button.Map:Open(Pad.Panel==Layer.Map?Layer.Game:Layer.Map);break;
            case Button.Sit:case Button.Beckon:case Button.Point:case Button.Pose:
                var gesture=b switch {Button.Sit=>Gesture.Sit,Button.Beckon=>Gesture.Wave,Button.Point=>Gesture.Point,_=>Gesture.Pose};
                Send(new(Verb.Emote,Index:(int)gesture,Aim:Aim));break;
            case Button.Ping:
                if(Pad.Panel!=Layer.Map)Send(new(Verb.Pin,Aim:Aim));
                else if(ui.MapTarget(out var spot))Outgoing=new(Verb.Pin,Aim:spot);
                else Note("Eine begehbare Stelle auf der Karte wählen");
                break;
        }
    }
}
