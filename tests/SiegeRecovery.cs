#nullable enable
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using Catallaxy.World;
internal static partial class Checks
{
    static void PauseAt(string stage,long id,int tick)
    {
        Console.WriteLine($"CUT {stage} {id} {tick}");
        Console.Out.Flush();
        // Wait inside the pending transaction or immediately after Step.
        // Only the parent of this disposable process can release the pipe.
        Console.ReadLine();
        throw new Exception("Test child lost its parent");
    }
    public static void SiegeRecovery()
    {
        int initial=checks;
        var folder=Directory.CreateTempSubdirectory("catallaxy-bell-");
        try
        {
            foreach(string stage in new[]{"before","after"})
            {
                string file=Path.Combine(folder.FullName,stage+".db");
                var start=new ProcessStartInfo(Environment.ProcessPath!)
                    {UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true};
                if(Path.GetFileNameWithoutExtension(Environment.ProcessPath)=="dotnet")
                    start.ArgumentList.Add(typeof(Checks).Assembly.Location);
                foreach(var arg in new[]{"--siege-cut",file,stage})start.ArgumentList.Add(arg);
                using var child=Process.Start(start)!;
                long match;int tick;
                try
                {
                    var ready=child.StandardOutput.ReadLineAsync();
                    Test(ready.Wait(60000) && ready.Result?.StartsWith("CUT "+stage)==true,"child at "+stage);
                    var fields=ready.Result!.Split(' ');
                    match=long.Parse(fields[2]);tick=int.Parse(fields[3]);
                    Test(!child.HasExited && tick>Siege.Ring,"child at real final step");
                }
                finally
                {
                    if(!child.HasExited)child.Kill();
                    if(!child.WaitForExit(30000))throw new TimeoutException("child could not stop");
                }
                Test(child.ExitCode!=0,"ungraceful exit");
                using var archive=new Archive(file);
                var raw=archive.Read();
                bool won=stage=="after";
                string label=won?"result":"cancelled";
                Test(archive.Integrity=="ok" && raw.Heroes.Count==32,"DB consistency after hard stop");
                Test(raw.ActiveMatch==(won?0:match) && raw.LastSiege?.Id==(won?match:(long?)null),"commit boundary");
                Test(archive.Entry(match)==(won?"result":null),"no partial journal");
                int n=archive.Count;
                for(int attempt=0;attempt<3;attempt++)
                {
                    var restart=new Realm(archive);
                    var story=restart.Data.Stories.Single(x=>x.Event==match);
                    Test(restart.Match==null && restart.Data.ActiveMatch==0,"no revived round");
                    Test(archive.Count==n+(won?0:1) && archive.Entry(match)==label,"exactly one event");
                    Test(won?story.Detail.Contains(Dawn) && restart.Report?.Winner==War.West &&
                        restart.Report.Fort?.PeakBell==480 && restart.Data.Defenders==Dawn &&
                        restart.Data.Banner==Dawn:story.Title=="Abgebrochen" &&
                        restart.Report==null && restart.Data.Defenders=="" && restart.Data.Banner=="","recover banner and report");
                }
                archive.Backup(file+".copy");
                using var copy=new Archive(file+".copy");
                var restored=new Realm(copy){SiegeLobbyTicks=3};
                var leader=restored.Data.Heroes.Single(e=>e.Value.Name=="Licht 0");
                var rival=restored.Data.Heroes.Single(e=>e.Value.Name=="Licht 16");
                var a=restored.Enter(leader.Key,"ignored",Kind.Iven);
                var b=restored.Enter(rival.Key,"ignored",Kind.Iven);
                Test(a.Body.Hp==357 && a.Body.Kind==Kind.Kael &&
                    Province.Refuge(a.Body.At) && !a.InBattle && a.Data.Guild==Dawn,"original character recovers");
                Test(copy.Integrity=="ok" && copy.Entry(match)==label,"backup includes exact event");
                void Enter(Player p,int side,int seq)=>restored.Submit(p,new(new(default,default,Number:seq),
                    new(Verb.JoinSiege,Index:side,Build:Loadout.Template(1))));
                Enter(a,War.West,1);restored.Step();
                Test(a.InBattle!=won,"only the actual winner must defend");
                if(won)Enter(a,War.East,2);
                Enter(b,won?War.West:War.East,1);restored.Step();
                var next=restored.Match!;
                Test(a.InBattle && b.InBattle && next.Id!=match && next.RightName==(won?Dawn:Dusk),"follow-up in restored backup");
                Console.WriteLine($"RECOVER {stage} tick={tick} id={match} exit={child.ExitCode} event={label} count=1 saved={n} now={archive.Count} reloads=3 backup={copy.Integrity} next={next.Id} {next.LeftName}/{next.RightName}");
            }
        }
        finally{folder.Delete(true);}
        Console.WriteLine($"SIEGE_RECOVERY_OK assertions={checks-initial}");
    }
}
