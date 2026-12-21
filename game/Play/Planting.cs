using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    enum Tree { Regular,Bush,Osier,Pine,Peak,Fir }
    readonly record struct Sapling(Tree Kind,V At,float Size,int Variant,bool Deep=false);

    // All workers see is an integer address, the read-only atlas and an
    // exclusive set of numeric buffers. Texture creation, rendering and
    // access to the scene tree stay on the main thread.
    sealed class Planting
    {
        public readonly Geometry Meadow=new(),Gravel=new(),Petals=new(),Corn=new(),Reeds=new(),Undergrowth=new();
        public readonly List<(V At,float Size,int Choice,bool Flip)> Apples=[];
        public readonly List<Sapling> Grove=[];
        public readonly List<(Vector3 At,float Size)> Shade=[];
        public readonly Littoral Air=new();
        public bool InBounds;
        public void Clear()
        {
            Meadow.Clear();Gravel.Clear();Petals.Clear();Corn.Clear();Reeds.Clear();Undergrowth.Clear();
            Apples.Clear();Grove.Clear();Shade.Clear();Air.Clear();InBounds=false;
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
        foreach(var (q,s,choice,flip) in plan.Apples)
        {
            var b=apples[choice]??=CanopiesByBank.Orchard[choice].Value.Texture();
            var pos=P(q.X,.013f,q.Y);
            Pixels.Shadow(root,treeShadow,pos,2.964f*s);
            Pixels.Shadow(root,treeShadow,pos+P(.87f,.013f,.984f)*s,3.789f*s);
            var trunk=Pixels.Place(root,b,.0231f*s,pos);
            trunk.FlipH=flip;
            cell.Crowns.Add((trunk,q,1.353f*s));
        }
        if(plan.Petals.Filled)plan.Petals.Build(root,false,blossom).ExtraCullMargin=10;
        if(plan.Corn.Filled)plan.Corn.Build(root,false,ripening).ExtraCullMargin=2f;
        plan.Air.Present(root,hazeInk,lakePlane);
        if(plan.Reeds.Filled)plan.Reeds.Build(root,false,marshPlants);
        if(plan.Undergrowth.Filled)plan.Undergrowth.Build(root,false,underLeaves).ExtraCullMargin=2.791f;
        world.meter?.Section("bepflanzen");
        foreach(var (type,q,s,variant,deep) in plan.Grove)
        {
            var pos=P(q.X,.022f,q.Y);
            if(type==Tree.Osier)
            {
                cell.Crowns.Add((Osier(root,pos,s,variant),q,s*1.229f));
                continue;
            }
            if(type is Tree.Pine or Tree.Fir or Tree.Peak)
            {
                var fir=Treeline(root,P(q.X,.017f,q.Y),s,variant,type==Tree.Peak);
                if(type==Tree.Pine)fir.Modulate=new(.819f,.963f,.989f);
                cell.Crowns.Add((fir,q,s*(type==Tree.Peak?1.12f:1.41f)));
                continue;
            }
            var grass=forest.Foliage(root,pos,s,variant,type==Tree.Bush);
            if(q.X>540)grass.Modulate=new(.77f,.83f,.976f);
            else if(deep || q.X>178)grass.Modulate=new(.63f,.83f,.89f);
            if(type!=Tree.Bush)cell.Crowns.Add((grass,q,s));
        }
        foreach(var (at,size) in plan.Shade)Pixels.Shadow(root,treeShadow,at,size);
        world.meter?.Section("baeume");
        if(!plan.InBounds)return;
        if(plan.Gravel.Filled)plan.Gravel.Build(root,true,engraved);
        if(plan.Meadow.Filled)plan.Meadow.Build(root,false);
    }
}
