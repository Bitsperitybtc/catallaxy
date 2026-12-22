using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    enum Tree { Regular,Bush,Apple,Pine,Peak,Fir }
    readonly record struct Sapling(Tree Kind,V At,float Size,int Variant);

    // All workers see is an integer address, the read-only atlas and an
    // exclusive set of numeric buffers. Texture creation, rendering and
    // access to the scene tree stay on the main thread.
    sealed class Planting
    {
        public readonly Geometry Gravel=new(),Petals=new(),Corn=new(),Reeds=new(),Undergrowth=new();
        public readonly List<Sapling> Grove=[];
        public readonly Littoral Air=new();
        public readonly List<float> Blades=[],Blooms=[];
        public bool InBounds;
        public void Clear()
        {
            Gravel.Clear();Petals.Clear();Corn.Clear();Reeds.Clear();Undergrowth.Clear();
            Grove.Clear();Air.Clear();Blades.Clear();Blooms.Clear();InBounds=false;
        }
    }

    const int nurserySlots=4;
    readonly Dictionary<(int X,int Y),Task<Planting>> sowing=[];
    readonly Stack<Planting> nursery=[];
    void Recycle(Planting plan)
    {
        plan.Clear();
        if(nursery.Count+sowing.Count<nurserySlots)nursery.Push(plan);
    }
    void StartPlanting((int X,int Y) at)
    {
        var next=nursery.TryPop(out var free)?free:new Planting();
        sowing.Add(at,Task.Run(()=>{Sow(next,at.X,at.Y);return next;}));
    }
    void PrepareSquare()
    {
        // The four cells that meet under the market bridge. The actual
        // spawn can be elsewhere, so don't attach them speculatively.
        for(int x=-1;x<=0;x++)for(int y=-1;y<=0;y++)StartPlanting((x,y));
    }
    void PrepareBorder()
    {
        if(!world.OnlineMode)return;
        foreach(var (at,job) in sowing)
        {
            if(!job.IsCompleted || pending.Contains(at))continue;
            sowing.Remove(at);
            Recycle(job.GetAwaiter().GetResult());
        }
        foreach(var at in pending)
        {
            if(sowing.Count>=nurserySlots)break;
            if(!sowing.ContainsKey(at))StartPlanting(at);
        }
    }
    void AddBorder()
    {
        if(!pending.TryPeek(out var at))return;
        if(world.OnlineMode)
        {
            PrepareBorder();
            // The ring is outside the camera. Never stall a frame on it.
            if(!sowing.TryGetValue(at,out var job) || !job.IsCompleted)return;
        }
        LoadCell(pending.Dequeue());
        PrepareBorder();
    }
    Planting TakePlanting((int X,int Y) at)
    {
        if(sowing.Remove(at,out var job))return job.GetAwaiter().GetResult();
        // Direct jumps, including a first login on a distant road, need
        // visible ground immediately. Offline shots use this same brush.
        var next=nursery.TryPop(out var free)?free:new Planting();
        Sow(next,at.X,at.Y);
        return next;
    }
    void Plant(Cell cell,Planting plan)
    {
        var root=cell.Site;
        if(plan.Petals.Filled)plan.Petals.Build(root,false,blossom).ExtraCullMargin=10;
        if(plan.Corn.Filled)plan.Corn.Build(root,false,ripening).ExtraCullMargin=2f;
        plan.Air.Present(root,hazeInk,lakePlane);
        if(plan.Reeds.Filled)plan.Reeds.Build(root,false,marshPlants);
        if(plan.Undergrowth.Filled)plan.Undergrowth.Build(root,false,underLeaves).ExtraCullMargin=2.791f;
        world.meter?.Section("bepflanzen");
        forest.Lawn(root,plan.Blades,plan.Blooms);
        foreach(var (type,q,s,variant) in plan.Grove)PlantTree(cell,type,q,s,variant);
        world.meter?.Section("baeume");
        if(!plan.InBounds)return;
        if(plan.Gravel.Filled)plan.Gravel.Build(root,true,engraved);
    }
}
