#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public readonly record struct Challenger(Kind Kind,Loadout Build,Approach Style,int Seed);
public readonly record struct Signal(int Tick,int Seat,Order Input,int Plate=0);
public readonly record struct Checkpoint(int Tick,int West,int East,int OneX,int OneY,int TwoX,int TwoY,
                                        int DamageA,int DamageB,int Projectiles,int Zones);

// Input tapes replay the actual arena with no AI. Checkpoints verify the
// simulation again on load, including the final tick, even on a timeout.
public sealed class DuelTape
{
    static readonly JsonSerializerOptions Opt=new(){IncludeFields=true};
    public Challenger West {get;set;}
    public Challenger East {get;set;}
    public List<Signal> Changes {get;set;}=[];
    public List<Checkpoint> Samples {get;set;}=[];
    public void Save(string path)
    {
        using var file=File.Create(path);
        using var stream=new GZipStream(file,CompressionLevel.Fastest);
        JsonSerializer.Serialize(stream,this,Opt);
    }
    public static DuelTape Read(string path)
    {
        using var file=File.OpenRead(path);
        using var stream=new GZipStream(file,CompressionMode.Decompress);
        var tape=JsonSerializer.Deserialize<DuelTape>(stream,Opt);
        if(tape==null || tape.Samples.Count is <1 or >200 || tape.Changes.Count>2*TrialDuel.Limit ||
           tape.Samples[^1].Tick is <=0 or >TrialDuel.Limit)throw new InvalidDataException("Ungültiges Duell");
        return tape;
    }
}

public sealed class TrialDuel
{
    public const int Limit=90*60;
    public readonly Battle Sim=new(new Province{Arena=WarMode.Duel}){Adventure=true};
    public readonly Unit West,East;
    public readonly Challenger Left,Right;
    public bool Over=>Sim.Now>=Limit || !West.Alive || !East.Alive;
    public bool Timeout=>Sim.Now>=Limit && West.Alive && East.Alive;
    public int Winner=>Math.Sign(West.Hp*East.MaxHp-East.Hp*West.MaxHp);
    public readonly DuelTape? Tape;
    readonly Rival? red,blue;
    readonly bool playback;
    int pos,sample;
    readonly Order[] last=new Order[2];

    public TrialDuel(Challenger west,Challenger east,bool record=false)
    {
        Left=west;Right=east;
        West=Spawn(west,War.West);East=Spawn(east,War.East);
        red=new(west.Seed,west.Style);blue=new(east.Seed,east.Style);
        if(record)Tape=new(){West=west,East=east};
    }
    public TrialDuel(DuelTape tape)
    {
        playback=true;Tape=tape;Left=tape.West;Right=tape.East;
        West=Spawn(Left,War.West);East=Spawn(Right,War.East);
    }
    Unit Spawn(Challenger begin,int side)
    {
        var u=Sim.Spawn(begin.Kind,side,War.StartAt(WarMode.Duel,side,0),begin.Build);
        u.Reset(u.At,0,true);u.Face=side==War.West?V.UnitX:-V.UnitX;u.Safe=76;
        return u;
    }

    public static void Apply(Battle b,Unit u,Order order,int plate)
    {
        u.Input=order;
        if(plate>0 && order.Cast==Slot.None && !order.Attack && !order.Drawing)b.Plate(u,plate);
        if(order.Cast!=Slot.None || order.Attack)u.Safe=0;
    }
    void Feed(Unit u,int seat,Order order,int plate)
    {
        Apply(Sim,u,order,plate);
        if(playback || Tape==null)return;
        order=order with{Number=0};
        if(last[seat]!=order || plate>0)
        {
            Tape.Changes.Add(new(Sim.Now,seat,order,plate));
            last[seat]=order;
        }
    }
    static int Mm(float p)=>(int)MathF.Round(p*1000);
    public Checkpoint State=>new(Sim.Now,West.Hp,East.Hp,Mm(West.At.X),Mm(West.At.Y),Mm(East.At.X),Mm(East.At.Y),
                                  West.Stats.Damage,East.Stats.Damage,Sim.Shots.Count,Sim.Fields.Count);

    public void Step()
    {
        if(Over)return;
        if(playback)
        {
            int l=0,r=0;
            var signals=Tape!.Changes;
            while(pos<signals.Count && signals[pos].Tick==Sim.Now)
            {
                var change=signals[pos++];
                last[change.Seat]=change.Input;
                if(change.Seat==0)l=change.Plate;else r=change.Plate;
            }
            Feed(West,0,last[0] with{Number=Sim.Now+1},l);
            Feed(East,1,last[1] with{Number=Sim.Now+1},r);
        }
        else
        {
            Feed(West,0,red!.Next(Sim,West),red.Passage);
            Feed(East,1,blue!.Next(Sim,East),blue.Passage);
        }
        Sim.Advance();
        if(Tape==null || !Over && Sim.Now%30!=0)return;
        if(!playback)Tape.Samples.Add(State);
        else if(sample>=Tape.Samples.Count || Tape.Samples[sample++]!=State ||
                Over && (sample!=Tape.Samples.Count || pos!=Tape.Changes.Count))
            throw new InvalidDataException($"Wiedergabe weicht in Schritt {Sim.Now} ab.");
    }
}
