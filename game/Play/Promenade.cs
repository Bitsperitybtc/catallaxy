#nullable enable
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // Cross the main bridge with regular right clicks. No headless fast
    // forward, direct pose writes or fixed rendering interval.
    // "--promenade east" follows the road from the square into the forest.
    static readonly V[] stretch=Options.Value("--promenade")=="east"?
        System.Array.ConvertAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(1,21)),i=>new V(i*10,Province.Trail(i*10))):[
        new(12,.14f),new(25,.14f),new(11,.14f),new(-2,.14f),new(-15,.14f),new(-26,.14f),
        new(-12,.14f),new(2.07f,.14f),new(2.07f,-10.7f),new(2.07f,-21.4f),
        new(2.07f,-14.4f),new(2.07f,-7.2f),new(2.07f,.14f),new(2.07f,7.3f),
        new(2.07f,14.4f),new(2.07f,21.5f),new(2.07f,11.1f),new(2.07f,.14f),new(-3,.14f)
    ];
    int turnAt=-1,measureLeg,orderedAt;
    internal int MeasuredLeg=>measureLeg;
    void Promenade()
    {
        if(turnAt<0)turnAt=Clock+125;
        if(Clock<turnAt)return;
        if(measureLeg>0)
        {
            float gap=V.Distance(stretch[measureLeg-1],Hero.At);
            if(Clock-orderedAt>280)
            {
                GD.PushError($"WALK_BLOCKED {measureLeg} at={Hero.At} goal={Destination} gap={gap}");GetTree().Quit(1);return;
            }
            if(gap>.222f)return;
            if(measureLeg==stretch.Length)
            {
                if(Clock-orderedAt>75)
                {
                    GD.Print($"PROMENADE_OK {measureLeg} from={turnAt} end={Clock} at={Hero.At}");
                    CloseGame();
                }
                return;
            }
        }
        var target=Screen(stretch[measureLeg]);
        foreach(bool down in new[]{true,false})
        {
            using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Right,Position=target,Pressed=down};
            GetViewport().PushInput(click,true);
        }
        GD.Print($"PROMENADE {++measureLeg} at={Clock} pos={Hero.At} dest={Destination} screen={target}");
        orderedAt=Clock;
    }
}
