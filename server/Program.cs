using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Net.Sockets;
using System.Text.Json;
using Catallaxy.World;

string Arg(string flag,string other)
{
    int i=Array.IndexOf(args,flag);return i>=0 && i+1<args.Length?args[i+1]:other;
}
int Number(string key,int value)=>int.Parse(Arg(key,value.ToString()));
try{Run();}
catch(Exception error) when(error is IOException or UnauthorizedAccessException or InvalidDataException or
    JsonException or SocketException or DllNotFoundException or FormatException or ArgumentOutOfRangeException or OverflowException)
{
    string reason=error switch {
        SocketException=>"PORT",InvalidDataException or JsonException=>"ARCHIVE",
        UnauthorizedAccessException=>"ACCESS",DllNotFoundException=>"LIBRARY",
        FormatException or ArgumentOutOfRangeException or OverflowException=>"OPTION",
        _=>"BUSY"};
    Console.WriteLine("CATALLAXY_WORLD_REFUSED "+reason);
    Console.Error.WriteLine("Welt konnte nicht gestartet oder gespeichert werden. "+error.Message);
    Environment.ExitCode=2;
}
void Run()
{
string save=Arg("--save",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "godot","app_userdata","Catallaxy","realm.db"));
using var db=new Archive(save);
var world=new Realm(db,backgroundPositions:true,backgroundTravel:true);
world.SeedProvince();
world.LobbyTicks=Math.Clamp(Number("--lobby",12),2,180)*60;
world.SiegeLobbyTicks=Math.Clamp(Number("--siege-lobby",Number("--lobby",30)),2,180)*60;
world.MatchSeed=Math.Clamp(Number("--match-seed",83),0,100000);
world.AttackPlan=(Strategy)Math.Clamp(Number("--assault",0),0,2);
world.DefensePlan=(Strategy)Math.Clamp(Number("--guard",0),0,2);
CourtPath.WarmUp();
world.GuideSolo=Array.IndexOf(args,"--companion")>=0;
int hz=Number("--snapshots",60);
if(hz is not (20 or 60))throw new ArgumentOutOfRangeException(nameof(hz));
using var host=new Host(world,Number("--port",Wire.Port),hz==60);
string measurements=Arg("--meter-dir","");
using var meter=measurements==""?null:new WorldMeter(measurements);
int idle=Number("--idle",0),until=Number("--limit",int.MaxValue),quiet=0;
int pid=Number("--parent",0),startup=Number("--startup-idle",idle);
bool joined=false;
bool cancel=false;
// The menu owns only the server it launched. EOF on its private pipe
// ends the loop cleanly even when the Godot parent returns to selection.
if(Array.IndexOf(args,"--watch-input")>=0)
{
    new Thread(()=>{
        try{Console.ReadLine();}
        catch(IOException){}
        Volatile.Write(ref cancel,true);
    }){IsBackground=true,Name="Catallaxy.LocalHost"}.Start();
}
Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;Volatile.Write(ref cancel,true);};
Console.WriteLine($"CATALLAXY_WORLD_READY {host.Port} · 127.0.0.1 · 60 Hz · SQLite v{db.Schema} · tick {world.Time}");
var timer=Stopwatch.StartNew();
long origin=timer.ElapsedTicks;
for(int steps=1;steps<=until && !Volatile.Read(ref cancel);steps++)
{
    long begin=meter==null?0:Stopwatch.GetTimestamp();
    host.Step();
    meter?.Log(host,begin,Stopwatch.GetTimestamp());
    quiet=world.Connected>0?0:quiet+1;
    joined|=world.Connected>0;
    int timeout=joined?idle:startup;
    if(timeout>0 && quiet>=timeout*60)break;
    if(pid>0 && steps%60==0)
    {
        try{using var parent=Process.GetProcessById(pid);if(parent.HasExited)break;}
        catch(ArgumentException){break;}
    }
    long due=origin+(long)steps*Stopwatch.Frequency/60;
    if(timer.ElapsedTicks-due>Stopwatch.Frequency)origin=timer.ElapsedTicks-(long)steps*Stopwatch.Frequency/60;
    while(timer.ElapsedTicks<due)
    {
        double left=(due-timer.ElapsedTicks)*1000.0/Stopwatch.Frequency;
        if(left>1.3)Thread.Sleep(Math.Max(1,(int)(left-.3)));
        else if(left>.16)Thread.Sleep(TimeSpan.FromMilliseconds(left));
        else Thread.SpinWait(48);
    }
}
world.Save();
Console.WriteLine($"CATALLAXY_WORLD_CLOSED tick={world.Time} snapshots={host.Broadcasts} queueMax={host.MaxBacklog} rejected={host.Rejected}");
}
