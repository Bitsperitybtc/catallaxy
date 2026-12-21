#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Catallaxy.World;
using Catallaxy.Play;
internal static partial class Checks
{
    internal static void SettingsWriter(string dir,int index)
    {
        var options=Preferences.LoadAt(dir,"parallel");
        options.Custom[(Kind)index]=Loadout.Template(index%3);
        Console.WriteLine("WAIT");
        if(Console.ReadLine()!="save")return;
        if(!options.Save())throw new IOException(options.Warning+" "+options.Detail);
    }
    static void Writers(string dir)
    {
        var pool=new List<Process>();
        try
        {
            for(int i=0;i<8;i++)
            {
                var app=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,
                    RedirectStandardInput=true,RedirectStandardOutput=true};
                if(Path.GetFileNameWithoutExtension(Environment.ProcessPath)=="dotnet")
                    app.ArgumentList.Add(typeof(Checks).Assembly.Location);
                foreach(var arg in new[]{"--pref-write",dir,i.ToString()})app.ArgumentList.Add(arg);
                pool.Add(Process.Start(app)!);
            }
            foreach(var p in pool)
            {
                var wait=p.StandardOutput.ReadLineAsync();
                Test(wait.Wait(15000) && wait.Result=="WAIT","each child read its own empty copy");
            }
            foreach(var p in pool)p.StandardInput.WriteLine("save");
            foreach(var p in pool)Test(p.WaitForExit(9000) && p.ExitCode==0,"child write");
        }
        finally
        {
            foreach(var child in pool)
            {
                child.StandardInput.Close();
                if(!child.WaitForExit(3000))child.Kill();
                child.Dispose();
            }
        }
        var both=Preferences.LoadAt(dir,"parallel");
        for(int i=0;i<8;i++)Test(both.Custom[(Kind)i]==Loadout.Template(i%3),"merge hero "+i);
    }
    internal static void SettingsTests()
    {
        int initial=checks;
        var folder=Directory.CreateTempSubdirectory("catallaxy-settings-");
        try
        {
            string root=folder.FullName;
            string file=Preferences.Name(root,"Profil");
            Preferences Read()=>Preferences.LoadAt(root,"Profil",key=>key!="InventedKey");
            var prefs=Read();
            Test(!Directory.EnumerateFileSystemEntries(root).Any(),"read created no settings");
            prefs.NoChat=true;prefs.Recent=Kind.Nyra;prefs.Music=0;
            prefs.LastProfile=2;prefs.Custom[Kind.Liora]=Loadout.Template(2);
            foreach(Profile p in Enum.GetValues<Profile>())
            foreach(Layout v in Enum.GetValues<Layout>())
            {
                var map=new Keymap(p,v);
                string button="F"+(1+((int)p)*3+(int)v);
                Test(map.TrySet(Button.W,new(button),out _) && prefs.Set(map),"store "+button);
                var other=Read();
                Test(other.Profile==p && other.Variant==v && other.Map().Keys[Button.W].Code==button,"active variant");
            }
            var restored=Read();
            Test(restored.Mappings.Count==6 && restored.NoChat && restored.Recent==Kind.Nyra &&
                restored.Custom[Kind.Liora]==Loadout.Template(2) && restored.LastProfile==2 && restored.Music==0,
                "all settings");
            foreach(Profile p in Enum.GetValues<Profile>())
            foreach(Layout v in Enum.GetValues<Layout>())
            {
                restored.Profile=p;restored.Variant=v;
                Test(restored.Map().Find(new Binding("F"+(1+((int)p)*3+(int)v)))==Button.W,"profiles independent");
            }
            string kept=File.ReadAllText(file);
            var dry=Preferences.LoadAt(root,"Profil",write:false);
            dry.Sound=.14f;
            Test(dry.Save() && File.ReadAllText(file)==kept,"trial leaves file alone");
            foreach(string name in new[]{"Gast1","Gast2","Gast3","Farn"})
            {
                var guest=Preferences.LoadAt(root,name);
                Test(guest.Mappings.Count==0 && guest.Quality==1,"independent controls for "+name);
                guest.Quality=2;
                Test(guest.Save() && Preferences.LoadAt(root,name).Quality==2 && File.ReadAllText(file)==kept,
                    "restore "+name);
            }
            Test(Path.GetDirectoryName(Preferences.Name(root,"../../tmp/a"))==Path.Combine(root,"profiles"),"file stays local");

            // Two independently opened windows change unrelated settings.
            var a=Read();var b=Read();
            a.Quality=2;b.Sound=.35f;
            Test(a.Save() && b.Save() && Read().Sound==b.Sound && Read().Quality==a.Quality,"preserve peer");
            a.NoShake=true;
            Test(a.Save() && Read().Sound==b.Sound,"another change preserves peer");
            var previous="""{"Music":0.2,"ExtraKey":177,"Mappings":{"Mouse-Direct":{"W":{"Code":"Z"}}}}""";
            File.WriteAllText(file,previous);
            var old=Read();old.Preview=true;
            Test(old.Music==.2f && old.Map().Find(new("Z"))==Button.W && old.Save() &&
                Read().Extra?["ExtraKey"].GetInt32()==177,"legacy partial map and unknown field");
            string[] damaged=[
                "{","null","[]","""{"Custom":null}""","""{"LastProfile":-1}""","""{"Quiet":"yes"}""",
                """{"Music":1.2}""","""{"Sound":-1}""","""{"Ambience":1e76}""","""{"Profile":2}""",
                """{"Recent":33}""","""{"Quality":3}""","""{"CursorPixels":256}""","""{"Interface":5}""","""{"Scale":0.2}""",
                """{"Custom":{"Kael":{"First":5,"Second":5}}}""","""{"Custom":{"Trainer":{"Second":1}}}""",
                """{"Mappings":null}""","""{"Mappings":{"Mouse-Direct":null}}""",
                """{"Mappings":{"Mouse-Direct":{"W":{}}}}""",
                """{"Mappings":{"Mouse-Direct":{"W":{"Code":"KpEnter"}}}}""",
                """{"Mappings":{"Mouse-Direct":{"W":{"Code":"E"}}}}""",
                """{"Mappings":{"Mouse-Direct":{"W":{"Code":"InventedKey"}}}}""",
                """{"Mappings":{"Wasd-Reference":{"F":{"Code":"M"}}}}""",
                """{"Mappings":{"Mouse-Direct":{"Typos":{"Code":"F2"}}}}""",
                """{"Mappings":{"Wasd-Late":{}}}"""];
            var backups=new HashSet<string>();
            foreach(string data in damaged)
            {
                File.WriteAllText(file,data);
                var fallback=Read();
                Test(fallback.Warning!="" && fallback.Quality==1 && fallback.Map().Find(new("W"))==Button.W,
                    "malformed settings "+data);
                Test(File.ReadAllText(file)==data,"preview leaves original");
                fallback.Quiet=true;
                Test(fallback.Save() && Read().Quiet,"recover "+data);
                var backup=Directory.GetFiles(root,"*.defekt").Single(path=>!backups.Contains(path));
                backups.Add(backup);
                Test(File.ReadAllText(backup)==data,"exact backup");
            }
            foreach(string unsupported in new[]{"""{"SettingsVersion":2}""",new string('Z',262145)})
            {
                File.WriteAllText(file,unsupported);
                var future=Read();future.Quality=0;
                Test(!future.Save() && future.Warning!="" && File.ReadAllText(file)==unsupported,"future or too big");
            }
            var collision=Preferences.LoadAt(root,"Farn");
            using(var material=new FileStream(collision.FileName+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
            {
                collision.NoChat=true;
                Test(!collision.Save() && collision.Warning!="" && !Preferences.LoadAt(root,"Farn").NoChat,"lock failure");
            }
            Test(collision.Save() && Preferences.LoadAt(root,"Farn").NoChat,"retry");
            Writers(root);
            Test(!Directory.EnumerateFiles(root,"*.tmp",SearchOption.AllDirectories).Any(),"no stray partial files");
            Console.WriteLine($"SETTINGS_OK checks={checks-initial} maps=6 slots=5 preserved={backups.Count} processes=8");
        }
        finally{folder.Delete(true);}
    }
}
