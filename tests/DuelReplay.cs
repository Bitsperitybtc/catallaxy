using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Catallaxy;

// File format uses input frames (including hit stop), not elapsed simulation ticks.
internal static class DuelReplay
{
    public record Input(float X, float Y, float AimX, float AimY, Ability Key, bool Attack)
    {
        public Command Read() => new(new(X,Y),new(AimX,AimY),Key,Attack);
    }
    public record Pose(int Hp, Act Act, int Frame, int Xmm, int Ymm)
    {
        public static Pose At(Fighter f) => new(f.Health,f.Action,f.Frame,
            (int)MathF.Round(f.Position.X*1000), (int)MathF.Round(f.Position.Y*1000));
    }
    public record Point(int InputFrame, int SimTick, Mode Mode, Pose Hero, Pose Rival,
        int Guard, int Ult, int Combo, int Link, int Stop, int Parries)
    {
        public static Point At(int frame,Duel d) => new(frame,d.Tick,d.Mode,Pose.At(d.Kael),Pose.At(d.Veyra),
            d.Cooldown[2],d.Ult,d.Combo,d.Link,d.Stop,d.Parries);
    }
    public record Tape(int Version,int Seed,List<Input> Frames,List<Point> Points);
    public static string FileName => Path.Combine(AppContext.BaseDirectory, "duel-83.json");

    public static void Record(string path)
    {
        var t=new Tape(1,83,[],[]);
        var d=new Duel(t.Seed);
        for(int i=1;i<=1800;i++)
        {
            var c=Sparring.Input(d,i);
            t.Frames.Add(new(c.Move.X,c.Move.Y,c.Aim.X,c.Aim.Y,c.Key,c.Attack));
            d.Step(c);
            if(i%60==0 || i is 1 or 19 or 20 || d.Events.Count>0)
                t.Points.Add(Point.At(i,d));
            if(d.Mode is Mode.Won or Mode.Lost)break;
        }
        // Never allow an ordinary test to overwrite the pinned fixture.
        using var output=File.Open(path,FileMode.CreateNew);
        JsonSerializer.Serialize(output,t);
    }

    static void Play(Tape tape)
    {
        if(tape.Version!=1 || tape.Points.Count<8 ||
            tape.Points[^1].InputFrame!=tape.Frames.Count || tape.Points[^1].Mode!=Mode.Won)
            throw new InvalidDataException("Incomplete demo tape");
        var d=new Duel(tape.Seed);
        int point=0;
        for(int i=0;i<tape.Frames.Count;i++)
        {
            d.Step(tape.Frames[i].Read());
            if(tape.Points[point].InputFrame!=i+1)continue;
            var expected=tape.Points[point++];
            var actual=Point.At(i+1,d);
            if(expected!=actual)throw new InvalidDataException($"Replay diverged at {i+1}: {actual}, expected {expected}");
        }
        if(point!=tape.Points.Count)throw new InvalidDataException("Missing checkpoint");
    }

    public static void Check(bool measure)
    {
        var tape=JsonSerializer.Deserialize<Tape>(File.ReadAllText(FileName))!;
        Play(tape);
        Console.WriteLine($"OK  Kael replay {tape.Frames.Count} inputs / {tape.Points.Count} checks / {tape.Points[^1]}");
        if(measure)
        {
            foreach(var p in tape.Points)Console.WriteLine(p);
            for(int i=0;i<30;i++) Play(tape);
            var timer=Stopwatch.StartNew();
            for(int i=0;i<1000;i++) Play(tape);
            Console.WriteLine($"Duel + checkpoint checks, 1000 runs, {timer.Elapsed.TotalMilliseconds:F2} ms total");
        }
        // Control for a vacuous replay. Remove every key press but keep the motion.
        var altered=tape with {Frames=tape.Frames.ConvertAll(v=>v with {Key=Ability.None})};
        try { Play(altered); }
        catch(InvalidDataException) { Console.WriteLine("OK  replay rejects missing skills"); return; }
        throw new Exception("Replay did not catch altered commands");
    }
}
