using System;
using System.Linq;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    BellRun[]? bellCrew;
    Player[] guests=[];
    BellRun? bellTester;
    int forgeLast=-1,phaseAt;
    void BeginBells()
    {
        theatre=new(":memory:");show=new Realm(theatre);
        Kind[] roles=Options.Has("--quartet")?[Kind.Kael,Kind.Iven,Kind.Liora,Kind.Sera]:[Options.Hero];
        bellCrew=roles.Select(k=>new BellRun(roles.Length){Log=s=>GD.Print(s)}).ToArray();
        guests=roles.Select((k,i)=>{
            var p=show.Enter(Guid.NewGuid().ToString("N"),k.ToString(),k);
            p.Body.At=p.Body.Prev=Province.Sluice+V.UnitY*i*.736f;
            p.Data.Experience=720;p.Data.WorldSkills=7;p.Data.Learned=63;
            p.Body.Build=p.Data.Build=Loadout.Template((int)k%3);
            return p;
        }).ToArray();
        subject=guests[0];
        Hero=subject.Body;Sim=show.Sim;Demo=true;
        Land=new Landscape(this);Land.Visit(Hero.At,0);
        reelFrame=Wire.Inspect(show,subject);Present(true);
    }

    void RecordFurnace()
    {
        var f=View?.People.Furnace;
        int phase=(int?)f?.Phase??-1;
        if(phase!=forgeLast)
        {
            forgeLast=phase;
            phaseAt=Clock;
        }
        if(f!=null && Clock-phaseAt is 27 or 83 or 142 or 231 or 374)
            Snap("Guss-"+f.Phase+"-"+(Clock-phaseAt));
    }

    void CastBells()
    {
        var w=show!;
        for(int i=0;i<guests.Length;i++)
        {
            var move=bellCrew![i].Decide(Wire.Inspect(w,guests[i]));
            w.Submit(guests[i],new(move.Command with {Number=Clock},move.Request));
        }
        w.Step();reelFrame=Wire.Inspect(w,subject!);
        Land!.Visit(Hero.At,Time);Present(false);RecordFurnace();
        if(bellCrew!.All(m=>m.Done))
        {
            GD.Print($"FOUNDRY_OK t={Clock} n={guests.Length} phases={bellCrew![0].PhaseMask} title={subject!.Data.Success(Feat.Bronze)}");
            CloseGame();
        }
        else if(Clock>8400) {GD.PushError("FORGE_TIMEOUT");GetTree().Quit(1);}
        else if(Clock>=Options.Number("--length",9100))CloseGame();
    }

    Order ForgeTest(Order input)
    {
        bellTester??=new(Options.Number("--people",1)){Log=s=>GD.Print(s)};
        var result=bellTester.Decide(View!);
        Outgoing=result.Request;
        if(Outgoing.Verb==Verb.Visit){Inspecting=Outgoing.Id;ActiveRequest=input.Number;PreviewUntil=Time+660;}
        if(Outgoing.Verb==Verb.Accept){Inspecting=0;Open(Layer.Game);}
        RecordFurnace();
        if(bellTester.Done)
        {
            GD.Print($"FORGE_CLIENT_OK {Hero.Name} t={Time} phases={bellTester.PhaseMask} retries={bellTester.Failures}");
            CloseGame();
        }
        if(Clock>11100){GD.PushError($"FORGE_CLIENT_TIMEOUT {Hero.Name} stage {bellTester.Stage} {Hero.At} {View!.You.Hint}");GetTree().Quit(1);}
        return result.Command with {Number=input.Number};
    }
}
