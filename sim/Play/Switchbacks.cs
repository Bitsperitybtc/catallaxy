using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Horizontal folds are intentional. Each curve is walked in order, never
// reduced to a single height for a given longitude.
public static class Switchbacks
{
    public const int West=637,East=777;
    public static readonly V[] High=Road();
    public static readonly V[] Low=LowRoad();
    static V[] LowRoad()
    {
        var path=new V[East-West+1];
        for(int i=0;i<path.Length;i++)path[i]=Province.OnRoad(West+i);
        return path;
    }
    static V[] Road()
    {
        List<V> line=[
            Province.OnRoad(West),new(642,4.35f),new(646.26f,1.18f),new(647.1f,-.28f),
            new(645.36f,-1.34f),new(642.41f,-2.2f),new(641.73f,-3.51f),new(644.1f,-6.16f),
            new(650,-9.41f),new(654,-10.7f),new(662,-14.53f),new(670,-17.1f),new(679,-17.41f),
            new(688,-15.71f),new(696,-12.83f),new(702,-9.81f),new(706,-7.11f),new(711.22f,-2.18f),
            new(718,1.43f),new(725,3.8f),new(731,6.51f),new(727,9.78f),new(724,10.76f),
            new(725.62f,12.02f),new(731,13.07f),new(737,11.38f),new(746,9.82f),
            new(755.38f,11.02f),new(758.43f,11.42f),new(765.28f,10.84f),new(769.78f,12.47f),
            new(771.6f,14.12f),new(769.54f,16.87f),new(772.1f,18.92f),Province.OnRoad(East)];
        for(int i=0;i<2;i++)
        {
            var next=new List<V>(line.Count*2){line[0]};
            for(int j=1;j<line.Count;j++)
            {
                next.Add(V.Lerp(line[j-1],line[j],.23f));
                next.Add(V.Lerp(line[j-1],line[j],.77f));
            }
            next.Add(line[^1]);line=next;
        }
        return line.ToArray();
    }

    public static float Length(V[] points)
    {
        float total=0;
        for(int i=1;i<points.Length;i++)total+=V.Distance(points[i-1],points[i]);
        return total;
    }

    // One patrol, render track and test route. Advance only after reaching
    // the next waypoint. No collision, movement or aggro exemptions.
    public static V Walk(V position,ref int leg,bool reverse=false,bool low=false)
    {
        var path=low?Low:High;
        while(leg<path.Length)
        {
            V target=path[reverse?path.Length-leg-1:leg];
            if(V.DistanceSquared(position,target)>.106f*.106f)return target-position;
            leg++;
        }
        return default;
    }
}
