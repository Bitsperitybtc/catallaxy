using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using static Godot.RenderingServer;
using static Godot.RenderingServer.ViewportRenderInfo;
using static Godot.RenderingServer.ViewportRenderInfoType;
namespace Catallaxy.Play;

// Measuring only the time spent in _PhysicsProcess would hide rendering,
// garbage collection, synchronization and presentation. Record one row
// per actual viewport update. Keep filesystem work out of the samples.
internal sealed class FrameMeter
{
    readonly record struct Sample(long T,int Step,int Clock,int Rigs,int Projectiles,int Fields,long Physics,
        long Present,double CPU,double GPU,int Draw,int Canvas,int Triangles,int Minor,int Major,long Allocation,
        Vector3 Camera,Vector3 Root,System.Numerics.Vector2 At,int Leg,double Fraction,long Submitted,long Prepared,ulong Pipelines);
    readonly List<Sample> frames=new(20000);
    readonly string file;
    readonly Playfield game;
    readonly Rid view;
    long step,paint,stepStart,paintStart,mark,submitted,prepared;
    readonly List<(string name,int tick,int clock,double ms)> gaps=[];
    public FrameMeter(Playfield scene,string output)
    {
        file=Path.GetFullPath(output);
        game=scene;
        view=scene.GetViewport().GetViewportRid();
        ViewportSetMeasureRenderTime(view,true);
        FramePreDraw+=BeforeDraw;
        FramePostDraw+=Drawn;
        GD.Print($"FRAME_START {GetVideoAdapterName()} {GetCurrentRenderingDriverName()} {GetCurrentRenderingMethod()} "
            +$"{DisplayServer.WindowGetSize()} msaa={scene.GetViewport().Msaa3D} ticks={Engine.PhysicsTicksPerSecond} freq={Stopwatch.Frequency}");
    }
    readonly long begin=Stopwatch.GetTimestamp();
    long last;
    public void Load(string name)
    {
        long t=Stopwatch.GetTimestamp();
        double total=(t-begin)*1000d/Stopwatch.Frequency;
        double part=(t-(last==0?begin:last))*1000d/Stopwatch.Frequency;
        GD.Print(FormattableString.Invariant($"FRAME_LOAD {name} ms={part:F2} total={total:F2}"));
        last=t;
    }
    public void BeginStep()=>mark=stepStart=Stopwatch.GetTimestamp();
    public void Section(string name)
    {
        if(stepStart==0)return;
        long t=Stopwatch.GetTimestamp();
        double ms=(t-mark)*1000d/Stopwatch.Frequency;
        if(ms>3)gaps.Add((name,game.Time,game.Clock,ms));
        mark=t;
    }
    public void BeginPaint()=>paintStart=Stopwatch.GetTimestamp();
    public void EndPaint()
    {
        long now=Stopwatch.GetTimestamp();
        paint+=now-paintStart;
        if(stepStart>0){step+=now-stepStart;stepStart=0;}
    }
    internal void OnProcess()=>submitted=Stopwatch.GetTimestamp();
    void BeforeDraw()=>prepared=Stopwatch.GetTimestamp();
    void Drawn()
    {
        if(game.Sim==null || game.Clock<=0)return;
        long at=Stopwatch.GetTimestamp();
        int actors=0;
        foreach(var p in game.Figures.Values)if(p.Body!=null && p.Parent.Visible)actors++;
        var feet=game.Figures.TryGetValue(game.Hero.Id,out var puppet)?puppet.Body?.RootPosition??default:default;
        frames.Add(new(at,game.Time,game.Clock,actors,game.Sim.Shots.Count,game.Sim.Fields.Count,step,paint,
            ViewportGetMeasuredRenderTimeCpu(view),ViewportGetMeasuredRenderTimeGpu(view),
            ViewportGetRenderInfo(view,Visible,DrawCallsInFrame),ViewportGetRenderInfo(view,Canvas,DrawCallsInFrame),
            ViewportGetRenderInfo(view,Visible,PrimitivesInFrame),GC.CollectionCount(0),GC.CollectionCount(2),GC.GetTotalAllocatedBytes(),
            game.Lens.Position,feet,game.Hero.At,game.MeasuredLeg,Engine.GetPhysicsInterpolationFraction(),submitted,prepared,
            GetRenderingInfo(RenderingInfo.PipelineCompilationsMesh)+GetRenderingInfo(RenderingInfo.PipelineCompilationsDraw)+
            GetRenderingInfo(RenderingInfo.PipelineCompilationsSurface)+GetRenderingInfo(RenderingInfo.PipelineCompilationsCanvas)+GetRenderingInfo(RenderingInfo.PipelineCompilationsSpecialization)));
        step=paint=0;
    }
    public void Finish()
    {
        FramePreDraw-=BeforeDraw;
        FramePostDraw-=Drawn;
        if(frames.Count<2)return;
        using var buffer=new StreamWriter(file);
        buffer.WriteLine("clock,tick,ms,step,paint,render_cpu,render_gpu,heroes,shots,fields,draw_calls,canvas_calls,triangles,gen0,gen2,bytes,cx,cy,hx,hy,hx_sim,hy_sim,leg,fraction,process,prepare,draw,pipelines,monotonic");
        double k=1000.0/Stopwatch.Frequency;
        for(int i=1;i<frames.Count;i++)
        {
            var f=frames[i];var old=frames[i-1];
            buffer.WriteLine(FormattableString.Invariant($"{f.Clock},{f.Step},{(f.T-old.T)*k:0.000},{f.Physics*k:0.000},{f.Present*k:0.000},{f.CPU:0.000},{f.GPU:0.000},{f.Rigs},{f.Projectiles},{f.Fields},{f.Draw},{f.Canvas},{f.Triangles},{f.Minor-old.Minor},{f.Major-old.Major},{f.Allocation-old.Allocation},{f.Camera.X:R},{f.Camera.Z:R},{f.Root.X:R},{f.Root.Z:R},{f.At.X:R},{f.At.Y:R},{f.Leg},{f.Fraction:0.0000},{(f.Submitted-old.T)*k:0.000},{(f.Prepared-f.Submitted)*k:0.000},{(f.T-f.Prepared)*k:0.000},{f.Pipelines-old.Pipelines},{f.T*k:0.000}"));
        }
        foreach(var g in gaps)
            GD.Print(FormattableString.Invariant($"FRAME_GAP {g.name} tick={g.tick} clock={g.clock} ms={g.ms:F3}"));
        GD.Print($"FRAME_END samples={frames.Count-1} ticks={game.Clock} reduced={game.Config.Reduced}");
    }
}
