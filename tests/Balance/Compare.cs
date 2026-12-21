#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Catallaxy.World;
internal static partial class Tournament
{
    // One comparison holds every original input fixed up to the first
    // ending. The second keeps the contestants but lets them react afresh.
    static void Compare(string path,string folder)
    {
        Directory.CreateDirectory(folder);
        var summary=new List<string>{"name,west,east,before_ticks,before_west,before_east,frozen_ticks,frozen_west,frozen_east,after_ticks,after_west,after_east"};
        var log=new List<string>{"name,tick,old_west,old_east,fixed_west,fixed_east,old_dx,old_dy,fixed_dx,fixed_dy"};
        foreach(var file in Directory.GetFiles(path,"*.json.gz").Order())
        {
            var tape=DuelTape.Read(file);
            var fixedInputs=new TrialDuel(tape.West,tape.East);
            var s=fixedInputs.Sim;
            var w=fixedInputs.West;var e=fixedInputs.East;
            int k=0,j=0;
            var last=new Order[2];
            string name=Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(file));
            var before=tape.Samples[^1];
            while(!fixedInputs.Over && s.Now<before.Tick)
            {
                int lp=0,rp=0;
                while(k<tape.Changes.Count && s.Now==tape.Changes[k].Tick)
                {
                    var r=tape.Changes[k++];last[r.Seat]=r.Input;
                    if(r.Seat==0)lp=r.Plate;else rp=r.Plate;
                }
                TrialDuel.Apply(s,w,last[0] with{Number=s.Now+1},lp);
                TrialDuel.Apply(s,e,last[1] with{Number=s.Now+1},rp);
                s.Advance();
                if(s.Now!=tape.Samples[j].Tick)continue;
                var old=tape.Samples[j++];var q=fixedInputs.State;
                log.Add(string.Join(',',name,s.Now,old.West,old.East,w.Hp,e.Hp,old.OneX-old.TwoX,old.OneY-old.TwoY,q.OneX-q.TwoX,q.OneY-q.TwoY));
            }
            var replay=new TrialDuel(tape.West,tape.East,true);
            while(!replay.Over)replay.Step();
            var here=Path.Combine(folder,name+".json.gz");
            replay.Tape!.Save(here);Watch(here,false);
            var after=replay.State;
            summary.Add(string.Join(',',name,w.Kind,e.Kind,before.Tick,before.West,before.East,s.Now,w.Hp,e.Hp,after.Tick,after.West,after.East));
        }
        if(summary.Count<2)throw new ArgumentException("Keine Bänder");
        File.WriteAllLines(Path.Combine(folder,"eingaben.csv"),log);
        File.WriteAllLines(Path.Combine(folder,"ausgang.csv"),summary);
        Console.WriteLine($"{summary.Count-1} Bänder. {log.Count-1} gemeinsame Kontrollpunkte. Neue Gegenkämpfe geprüft.");
    }
}
