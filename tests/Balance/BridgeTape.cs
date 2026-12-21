#nullable enable
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Catallaxy.World;

internal static partial class Tournament
{
    // Team positions, input changes and per-player health/damage on every
    // contact. This is also useful to compare the *same* inputs under a
    // different ruleset until the first plate activation or changed hit.
    sealed class BridgeTape
    {
        public int Sample {get;set;}
        public bool Swap {get;set;}
        public Challenger[] Draft {get;set;}=[];
        public int Ticks {get;set;}
        public List<Signal> Changes {get;set;}=[];
        public List<string> Frames {get;set;}=[];
        public void CheckFrame(Realm realm,War war,Player[] players,ref int frame,bool playback,ref bool first)
        {
            int t=realm.Time;
            string contacts="";
            foreach(var e in realm.Sim.Events)
                if(e.Spark==Spark.Contact)
                    contacts+=$" {realm.Sim.At(e.Actor)?.Kind}.{e.Slot}>{realm.Sim.At(e.Target)?.Kind}={e.Amount}";
            if(contacts=="" && t%30!=0 && realm.Match!=null && (!playback || t!=Ticks))return;
            string line=$"{t} · {war.Left}/{war.Right} · "+string.Join(" ",players.Select(p=>{
                var u=p.Body;
                return $"{u.Hp}:{u.Stats.Damage}/{(int)MathF.Round(u.At.X*100)}/{(int)MathF.Round((u.At.Y-360)*100)}";
            }))+" ·"+contacts;
            if(!playback)Frames.Add(line);
            else if(first && (frame>=Frames.Count || line!=Frames[frame]))
            {
                first=false;
                Console.WriteLine("Erster Unterschied im Schritt "+t);
                if(frame<Frames.Count)Console.WriteLine("Alt "+Frames[frame]);
                Console.WriteLine("Neu "+line);
            }
            frame++;
            if(contacts.Contains("Nyra.R>"))Console.WriteLine(t+contacts);
        }

        public Cards End(Realm realm,War war,int count,bool same)
        {
            Ticks=realm.Time;
            Console.WriteLine($"Bis Schritt {realm.Time}, {Changes.Count} Wechsel, {count} Kontrollpunkte, identisch={same && count==Frames.Count}");
            Console.WriteLine($"Punkte {war.Left}/{war.Right}  Ende {realm.Report?.Winner} {realm.Report?.Reason}");
            return new("",[],[]);
        }
    }
    static void BridgeReview(string[] args)
    {
        var path=args[1];
        bool play=args[0]=="play";
        BridgeTape tape;
        if(!play)
        {
            int index=int.Parse(args[4]);
            var fixture=TeamDraw(int.Parse(args[2]),index+1,args[3]).ElementAt(2*index+int.Parse(args[5]));
            tape=new(){Sample=index,Swap=fixture.Swap,Draft=fixture.Crew};
        }
        else
        {
            using var file=File.OpenRead(path);
            using var stream=new GZipStream(file,CompressionMode.Decompress);
            tape=JsonSerializer.Deserialize<BridgeTape>(stream,Catallaxy.World.Archive.Json)??throw new InvalidDataException();
        }
        Console.WriteLine("Brücke "+string.Join("  ",tape.Draft.Select(u=>u.Kind+" "+PathFor(u.Build)+Pair(u.Build))));
        TeamFight(new(tape.Sample,tape.Swap,tape.Draft),tape,play);
        if(!play)
        {
            using var file=File.Open(path,FileMode.CreateNew,FileAccess.Write);
            using var stream=new GZipStream(file,CompressionLevel.SmallestSize);
            JsonSerializer.Serialize(stream,tape,Catallaxy.World.Archive.Json);
        }
    }
}
