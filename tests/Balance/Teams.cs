#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Tournament
{
    readonly record struct Teams(int Sample,bool Swap,Challenger[] Crew);
    // Two highest win counts per class, ties broken by code, in the
    // complete 17-auswahl panel. All further seeds held separate.
    static Loadout Finalist(int hero,int rank=0)
    {
        string code=(rank==0?
            new[]{"324","216","314","113","145","315","334","312"}:
            new[]{"334","226","226","135","245","314","313","314"})[hero];
        return Loadout.Template(code[0]-'1') with {First=(byte)(code[1]-'1'),Second=(byte)(code[2]-'1')};
    }
    static IEnumerable<Teams> TeamDraw(int series,int samples,string mode)
    {
        // The 35 ways to partition eight distinct heroes into two teams of four.
        // Shuffle places and cycle all three paths before repeating a path.
        bool stacks=mode is "stack" or "formation" or "squad";
        var masks=Enumerable.Range(1,255).Where(i=>(i&1)!=0 && int.PopCount(i)==4).ToArray();
        var pairing=(from a in Enumerable.Range(0,6) from b in Enumerable.Range(0,6) where a<b select (a,b)).ToArray();
        for(int job=0;job<samples;job++)
        {
            // Complete factorial test. Within a panel of 45 choices, keep all
            // seven other builds, seats, input streams and starting sides fixed.
            int i=mode=="panel"?job%280:mode is "pursuit" or "rematch"?job/2:job;
            var random=new Random(Seed(series,i,19));
            int mask=masks[i%masks.Length];
            var left=Enumerable.Range(0,8).Where(k=>(mask&(1<<k))!=0).ToArray();
            var right=Enumerable.Range(0,8).Where(k=>(mask&(1<<k))==0).ToArray();
            if(stacks)
            {
                left=Enumerable.Repeat(i%8,4).ToArray();
                var stock=Enumerable.Range(0,8).Where(j=>j!=i%8).ToArray();
                if(mode is "formation" or "squad")
                {
                    var take=Enumerable.Range(1,127).Where(n=>int.PopCount(n)==4).ElementAt((i/8)%35);
                    right=stock.Where((_,j)=>(take&(1<<j))!=0).ToArray();
                }
                else{random.Shuffle(stock);right=stock[..4];}
            }
            if(mode=="guest")
            {
                // The ninth class takes the seat of each other class in turn.
                int seat9=job/masks.Length%8;
                left=left.Select(k=>k==seat9?8:k).ToArray();right=right.Select(k=>k==seat9?8:k).ToArray();
            }
            random.Shuffle(left);random.Shuffle(right);
            var team=new Challenger[8];
            int seat=0;
            foreach(int k in left.Concat(right))
            {
                int variant=stacks?(i/8+seat)%3:(i/masks.Length+(i%masks.Length)*7+k*5)%3;
                var load=mode=="draft" || mode=="pick" && k==(i/35)%8?
                    ChallengerBuild(k):Loadout.Template(variant);
                if(mode=="panel" && k==(i/35)%8)
                {
                    int option=job/280;
                    var (first,second)=pairing[option/3];
                    load=Loadout.Template(option%3) with {First=(byte)first,Second=(byte)second};
                }
                if(mode=="aces")load=Finalist(k);
                if(mode is "pursuit" or "rematch" or "squad")
                {
                    if(mode!="squad" && k==(i/35)%8)load=Finalist(k,job%2);
                    else if(mode=="pursuit")
                    {
                        var (first,second)=pairing[random.Next(15)];
                        load=Loadout.Template(random.Next(3)) with {First=(byte)first,Second=(byte)second};
                    }
                    else load=Finalist(k,random.Next(2));
                }
                if(Catalog.Sheeted((Kind)k))load=Sheet.Veteran((Kind)k);
                var play=seat%4<2?Approach.Press:Approach.Read;
                team[seat]=new((Kind)k,load,play,Seed(series,i,20+seat));
                seat++;
            }
            yield return new(job,false,team);
            yield return new(job,true,team);
        }
    }

    sealed class Credit
    {
        public readonly List<(int Tick,int Hero,string Skill)> Recent=[];
        public int Total;
        public readonly Dictionary<string,int> By=[];
    }
    static void Source(Battle sim,Flash e,Dictionary<int,int> index,Challenger[] builds,Credit[] setup)
    {
        if(e.Spark==Spark.Fall && index.TryGetValue(e.Actor,out int dead))
        {
            var recent=setup[dead].Recent;
            // Last damaging blow belongs to the killer, not to the setup.
            // Report at most once per caster and skill in the prior 2.5 seconds.
            var used=new HashSet<(int,string)>();
            for(int j=recent.Count-2;j>=0;j--)
            {
                var (tick,who,ability)=recent[j];
                if(sim.Now-tick>150)break;
                if(!used.Add((who,ability)))continue;
                setup[who].Total++;
                setup[who].By[ability]=setup[who].By.GetValueOrDefault(ability)+1;
            }
            recent.Clear();
            return;
        }
        bool cc=e.Spark is Spark.Stagger or Spark.Root;
        if(!cc && e.Spark!=Spark.Contact)return;
        if(!index.TryGetValue(cc?e.Actor:e.Target,out int target))return;
        if(sim.At(cc?e.Target:e.Actor) is not {} u || !index.TryGetValue(u.Pet?u.Owner:u.Id,out int owner))return;
        string origin=u.Pet && e.Slot==Slot.Basic?u.Kind.ToString():
            e.Slot is Slot.D or Slot.F?"T"+(builds[owner].Build.Technique(e.Slot)+1):e.Slot.ToString();
        setup[target].Recent.Add((sim.Now,owner,origin));
    }
    sealed record Cards(string Outcome,string[] Lines,string[] Setups);
    static Cards TeamFight(Teams job,BridgeTape? tape=null,bool reproduce=false)
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store){LobbyTicks=3};
        Player[] players=new Player[8];
        Rival[] minds=new Rival[8];
        Count[] counts=new Count[8];
        Credit[] helpers=new Credit[8];
        var index=new Dictionary<int,int>();
        var draft=job.Crew;
        for(int i=0;i<8;i++)
        {
            int k=job.Swap?(i+4)%8:i;
            int side=i<4?War.West:War.East;
            var c=draft[k];
            var p=realm.Enter((100+k).ToString("x32"),"Hüter "+k,c.Kind);
            players[k]=p;index.Add(p.Body.Id,k);
            minds[k]=new(c.Seed,c.Style);counts[k]=new();helpers[k]=new();
            realm.Submit(p,new(new(default,default,Number:1),new(Verb.JoinBridge,Index:side,Build:c.Build)));
        }
        realm.Step();var war=realm.Match!;
        if(war.Entries.Count!=8 || players.Where((p,i)=>p.Body.Build!=draft[i].Build).Any())throw new Exception("Budget");
        realm.Sim.Trace+=(u,t)=>{
            if(t.Result is not (Outcome.Started or Outcome.Buffered) && index.TryGetValue(u.Id,out int i))counts[i].Misses++;
        };
        int west=0,east=0;
        int pos=0,frame=0;
        var held=new Order[8];
        bool first=true;
        while(realm.Match!=null && realm.Time<War.PracticeLimit+5400)
        {
            for(int k=0;k<8;k++)
            {
                var p=players[k];int place=k%4;
                Order input;int plate;
                if(reproduce)
                {
                    if(tape!.Ticks<realm.Time)throw new Exception("Abgelaufenes Band");
                    plate=0;
                    if(pos<tape.Changes.Count && tape.Changes[pos].Tick==realm.Time && tape.Changes[pos].Seat==k)
                    {
                        var cmd=tape.Changes[pos++];
                        held[k]=cmd.Input;plate=cmd.Plate;
                    }
                    input=held[k] with{Number=realm.Time+1};
                }
                else
                {
                    input=minds[k].Next(realm.Sim,p.Body,war.BridgeGoal(p.Body,place));
                    plate=minds[k].Passage;
                    if(tape!=null && (plate>0 || input with{Number=0}!=held[k]))
                    {
                        held[k]=input with{Number=0};
                        tape.Changes.Add(new(realm.Time,k,held[k],plate));
                    }
                }
                realm.Submit(p,new(input,plate>0?new(Verb.Use,plate):default));
            }
            realm.Step();
            if(tape!=null)
            {
                tape.CheckFrame(realm,war,players,ref frame,reproduce,ref first);
                if(reproduce && realm.Time==tape.Ticks)break;
            }
            for(int k=0;k<8;k++)counts[k].Track(players[k].Body,realm.Time);
            foreach(var e in realm.Sim.Events)Source(realm.Sim,e,index,draft,helpers);
            west=Math.Max(west,war.Left-war.Right);east=Math.Max(east,war.Right-war.Left);
        }
        if(tape!=null)return tape.End(realm,war,frame,first);
        if(realm.Report is not MatchReport report)throw new Exception("Unentschiedene Verlängerung "+job.Sample);
        int delta=report.Winner==War.West?east:west;
        int win=(report.Winner==War.West?1:-1)*(job.Swap?-1:1);
        string id=job.Sample+","+(job.Swap?1:0);
        string outcome=$"{id},{win},{report.Ticks},{report.Left},{report.Right},{delta},{report.Reason}";
        string[] lines=new string[8];
        var summary=new List<string>();
        foreach(var line in report.Lines)
        {
            int k=index[line.Id];var c=draft[k];var m=counts[k];var h=helpers[k];
            lines[k]=string.Join(',',id,k,line.Team,(line.Team==report.Winner?1:0),c.Kind,PathFor(c.Build),Pair(c.Build),c.Style,c.Seed,line.Kills,line.Deaths,line.Damage,line.Healing,
                line.Guarded,line.Saves,line.Control,line.Goal,m.Lock,m.Longest,m.Root,m.Misses,m.Actions,h.Total);
            foreach(var q in h.By)summary.Add($"{id},{k},{c.Kind},{q.Key},{q.Value}");
        }
        return new(outcome,lines,summary.ToArray());
    }
    static void Group(string folder,int series,int samples,string mode)
    {
        var batch=TeamDraw(series,samples,mode).ToArray();
        Cards[] rows=new Cards[batch.Length];
        Parallel.For(0,batch.Length,Options,i=>rows[i]=TeamFight(batch[i]));
        void Save(string suffix,string header,IEnumerable<string> content)=>
            File.WriteAllLines(Path.Combine(folder,mode+suffix+".csv"),content.Prepend("sample,flip,"+header));
        Save("","winner,ticks,west,east,comeback,reason",rows.Select(r=>r.Outcome));
        Save("-class","seat,side,won,hero,path,pair,style,seed,kills,deaths,damage,heal,shield,saves,control,goal,lock,chain,root,miss,casts,setup",rows.SelectMany(r=>r.Lines));
        Save("-skills","seat,hero,skill,amount",rows.SelectMany(r=>r.Setups));
        foreach(var hero in rows.SelectMany(r=>r.Lines).Select(s=>s.Split(',')).Where(x=>
            mode is "stack" or "formation" or "squad"?x[2]=="0":mode is not ("pick" or "panel" or "pursuit" or "rematch") || (int)Enum.Parse<Kind>(x[5])==int.Parse(x[0])/(mode is "pursuit" or "rematch"?70:35)%8).GroupBy(x=>x[5]))
            Console.WriteLine($"{hero.Key,-8} {hero.Count(),4}   {hero.Average(x=>int.Parse(x[4]))*100,5:F1}%   {hero.Average(x=>int.Parse(x[10])),4:F1} Kills, {hero.Average(x=>int.Parse(x[12])),5:F0} Schaden, {hero.Average(x=>int.Parse(x[13])),5:F0} Heilung, {hero.Average(x=>int.Parse(x[17]))/60,5:F1}s am Ziel");
    }
}
