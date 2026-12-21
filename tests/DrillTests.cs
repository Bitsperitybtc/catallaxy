#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void DrillTests()
    {
        int initial=checks;
        DrillLine[]? baseline=null;
        foreach(Layout layout in Enum.GetValues<Layout>())
        foreach(Profile profile in Enum.GetValues<Profile>())
        {
            var room=new Practice(Kind.Kael,Loadout.Template(0),Exercise.Guard);
            var controller=new Controls(new(profile,layout));
            var drill=new Drill(room,controller.Keys);
            var key=controller.Keys.Keys[Button.W];
            int due=0;
            for(int t=0;t<3400;t++)
            {
                if(room.Results.Count==10 && t>room.Results[^1].Impact+24)break;
                int n=room.Results.Count;
                var current=room.Rival.Action;
                if(!current.Ready && current.Start==t)
                {
                    if(n is 1 or 3 or 6 or 8){room.SelectionTicks.Add(t);controller.Open(Layer.Placement);}
                    if(n==3){controller.Open(Layer.Wheel);}
                    due=n switch
                    {
                        1=>t+2,2=>current.Impact+3,4=>-1,5=>t+1,6=>current.Impact-1,_=>current.Impact-6
                    };
                }
                drill.Image(current.Ready || t>=current.Impact?0:current.Start,t,t*16667L,
                    n!=5 || t>=current.Start+3);
                if(due==t && t>0)
                {
                    var before=controller.Panel;
                    var down=controller.Down(key,V.UnitX,t,room.Me.Kit!,room.Me.Build);
                    if(down.Button==Button.W)
                        drill.Presses.Add(new(t,controller.Sequence+1,down.Button,before,t*16667L+2100));
                    controller.Up(key.Code,V.UnitX,t);
                }
                room.Step(controller.Next(default,V.UnitX));
            }
            var log=drill.Lines();
            Test(log.Length==10 && drill.Warnings.Count==10 && drill.Hidden.Count==1,"one timestamp per drawn cue");
            Test(log[0].Success && log[0].Verdict=="Pariert","aligned guard");
            Test(log[1].Verdict=="Zu früh" && log[1].Selection && log[1].Origin=="Placement","shortened guard");
            Test(log[2].Verdict=="Zu spät" && log[2].Arrived==log[2].Impact+4,"late press belongs to correct warning");
            Test(log[3].Origin=="Wheel" && log[3].Success,"wheel does not protect the dummy");
            Test(log[4].Verdict=="Keine Eingabe" && log[4].RenderToKeyMs==null,"no fabricated response");
            Test(log[5].Drawn==log[5].Signal+3 && log[5].RenderToKeyMs==null,"predicted key precedes the first image");
            Test(log[6].Started==log[6].Impact && log[6].Success,"last possible step");
            Test(log.All(x=>x.Earliest==x.Impact-12),"show real window");
            Test(log.All(x=>x.Arrived==null || x.Arrived==x.KeyFrame+1),"next simulation boundary");
            Test(log.All(x=>x.Started==null || x.Started>=x.Allowed),"actual starts");
            Test(drill.Fps is >59 and <61,"interval between drawn frames");
            Test(Drill.Median(log.Select(x=>x.RenderToKeyMs))>0 && Drill.Median([1,3,null,9,21])==6 &&
                Drill.Median([null,null])==null,"median of measured trials");
            drill.ObserveKeys(controller.Keys);
            Test(!drill.Changed,"same profile");
            controller.Keys.TrySet(Button.W,new("U"),out _);drill.ObserveKeys(controller.Keys);
            Test(drill.Changed,"invalidate mixed keymaps");
            baseline??=log;
            Test(log.SequenceEqual(baseline),"same inputs and results in all six configurations");
        }
        Console.WriteLine($"DRILL_OK checks={checks-initial} layouts=6 timing=[late,early,missing,hidden,edge,placement,radial]");
    }
}
