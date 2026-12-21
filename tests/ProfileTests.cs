#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Catallaxy.World;

internal static partial class Checks
{
    public static void ProfileTests()
    {
        int initial=checks;
        string folder=Directory.CreateTempSubdirectory("catallaxy-profiles-").FullName;
        try
        {
            var profiles=new LocalProfiles(folder);
            var save=Path.Combine(folder,"heim.db");
            bool Invalid(Action read)
            {
                try{read();return false;}
                catch(Exception e) when(LocalProfiles.Failed(e)){return true;}
            }
            var empty=Archive.Preview(save);
            for(int i=0;i<8;i++)Test(profiles.Describe(empty,"Profil",(Kind)i)==null,"no saved slot");
            Test(!Directory.EnumerateFileSystemEntries(folder).Any(),"preview creates nothing");
            string[] results=new string[20];
            Parallel.For(0,results.Length,i=>results[i]=profiles.Open("Profil",Kind.Liora));
            Test(results.Distinct().Count()==1,"concurrent new slot");
            Test(!Directory.EnumerateFiles(folder,"*.tmp",SearchOption.AllDirectories).Any(),"no partial files");
            var key=results.First();
            Test(profiles.Open("Profil",Kind.Liora)==key && profiles.Open("Profil",Kind.Kael)!=key &&
                profiles.Open("Gast1",Kind.Liora)!=key,"independent profiles");
            using(var db=new Archive(save))
            {
                var history=Archive.Preview(save);
                Test(history.Heroes.Count==0,"empty active world");
                var realm=new Realm(db);
                var p=realm.Enter(key,"Sternlicht",Kind.Liora);
                p.Data.Experience=155;p.Body.At=Province.Place(Stone.Pines).At;
                p.Data.Home=Stone.Pines;p.Data.Visited.Add(Stone.Pines);
                realm.Save();
                bool refused=false;
                try{realm.Enter(key,"Klinge",Kind.Kael);}
                catch(InvalidOperationException){refused=true;}
                Test(refused && p.Online && p.Body.Kind==Kind.Liora,"duplicate login cannot change the active character");
                var stored=Archive.Preview(save);
                var line=profiles.Describe(stored,"Profil",Kind.Liora);
                Test(line is {Level:4,Experience:155,Area:Region.Pines,Home:Stone.Pines,Places:2,Name:"Sternlicht"},"preview WAL");
                Test(profiles.Describe(stored,"Profil",Kind.Kael)==null,"unknown avatar in existing world");
                Test(profiles.Describe(stored,"Gast1",Kind.Liora)==null,"other local user");
                Test(line!=null && !line.ToString().Contains(key),"no ticket shown");
                p.Data.Experience=720;
                Test(profiles.Describe(Archive.Preview(save),"Profil",Kind.Liora)==line,"no unsaved data");
                Test(Invalid(()=>{using var other=new Archive(save);}),"second writer cannot open");
                Test(db.Integrity=="ok","live archive intact");
            }
            var data=File.ReadAllBytes(save);
            Test(profiles.Describe(Archive.Preview(save),"Profil",Kind.Liora) is {Level:4},"after close");
            Test(data.SequenceEqual(File.ReadAllBytes(save)),"stored bytes untouched");
            using(var db=new Archive(save))
            {
                var world=new Realm(db);
                Player back=world.Enter(key,"Klinge",Kind.Kael);
                Test(world.Connected==1 && world.Data.Heroes.Count==1 && back.Body.Kind==Kind.Liora &&
                    back.Data.Name=="Sternlicht","server owns the class after reopen");
            }
            string old=Path.Combine(folder,"old.db");
            using(var db=new Archive(old))db.Exec("PRAGMA user_version=1;");
            var v1=File.ReadAllBytes(old);
            Test(Archive.Preview(old).Heroes.Count==0 && v1.SequenceEqual(File.ReadAllBytes(old)),"read v1 without migration");
            string newer=Path.Combine(folder,"future.db");
            using(var db=new Archive(newer))db.Exec("PRAGMA user_version=64;");
            var future=File.ReadAllBytes(newer);
            Test(Invalid(()=>Archive.Preview(newer)) && future.SequenceEqual(File.ReadAllBytes(newer)),"unsupported future archive");
            string broken=Path.Combine(folder,"broken.db");
            File.WriteAllText(broken,"unlesbar");
            Test(Invalid(()=>Archive.Preview(broken)) && File.ReadAllText(broken)=="unlesbar","preserve broken archive");
            string wrong=profiles.FileFor("Falsch",Kind.Tamo);
            File.WriteAllText(wrong,key);
            Test(Invalid(()=>profiles.Describe(Archive.Preview(save),"Falsch",Kind.Tamo)),"incompatible avatar");
            File.WriteAllText(wrong,"defekt");
            Test(Invalid(()=>profiles.Open("Falsch",Kind.Tamo)) && File.ReadAllText(wrong)=="defekt","do not replace damaged profile");
            Console.WriteLine($"PROFILES_OK checks={checks-initial} slots=8 opens=20 committed=4 v1=intact future=intact");
        }
        finally{Directory.Delete(folder,true);}
    }
}
