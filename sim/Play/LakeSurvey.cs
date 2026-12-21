#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public static partial class Lake
{
    // Broad phase. Brushes only need to be exact within eight metres
    // of a ledge. The query stays cheap in the middle of a boss attack.
    const int Across=12,Down=20;
    const float CellSize=12;
    sealed record Cell(int[] Land,int[] Stones);
    static class Plot
    {
        internal static readonly Cell[] Cells=Divide();
        static Cell[] Divide()
        {
            var cells=new Cell[Across*Down];
            for(int y=0;y<Down;y++)
            for(int x=0;x<Across;x++)
            {
                V q=At((x-Across/2+.5f)*CellSize,(y-Down/2+.5f)*CellSize);
                List<int> land=[],rock=[];
                for(int i=0;i<Platforms.Length;i++)
                {
                    var p=Platforms[i];
                    if(Battle.LineDistance(q,p.A,p.B)<17+Max(p.Start,p.End))land.Add(i);
                }
                for(int i=0;i<Piers.Length;i++)
                    if(V.Distance(q,Piers[i].At)<18+Piers[i].Radius)rock.Add(i);
                cells[x+Across*y]=new(land.ToArray(),rock.ToArray());
            }
            return cells;
        }
    }

    static Cell? Tile(V p)
    {
        int x=(int)Floor(p.X/CellSize)+Across/2,y=(int)Floor((p.Y-Level)/CellSize)+Down/2;
        return x<0 || y<0 || x>=Across || y>=Down?null:Plot.Cells[x+y*Across];
    }
    public static float Rim(V p,LakeWay paths=LakeWay.All)
    {
        var zone=Tile(p);
        if(zone==null)return -8;
        float best=-8;
        foreach(int i in zone.Land)
        {
            var patch=Platforms[i];
            if((paths&patch.Way)==patch.Way)best=Max(best,patch.Clearance(p));
        }
        return best;
    }
    // Signed colour separations of the drawing. The renderer uses all four
    // values to animate the three initially submerged beds independently.
    public static System.Numerics.Vector4 Courses(V p)
    {
        var zone=Tile(p);
        float dry=-8,steps=-8,gallery=-8,overflow=-8;
        if(zone!=null)
        foreach(int i in zone.Land)
        {
            var patch=Platforms[i];
            float d=patch.Clearance(p);
            switch(patch.Way)
            {
                case LakeWay.Steps:steps=Max(steps,d);break;
                case LakeWay.Gallery:gallery=Max(gallery,d);break;
                case LakeWay.Overflow:overflow=Max(overflow,d);break;
                default:dry=Max(dry,d);break;
            }
        }
        return new(dry,steps,gallery,overflow);
    }
    public static float Clearance(V p,LakeWay paths)
    {
        float land=Rim(p,paths);
        if(land<0)return land;
        foreach(int i in Tile(p)!.Stones)
        {
            var pillar=Piers[i];
            land=Min(land,V.Distance(p,pillar.At)-pillar.Radius);
        }
        return land;
    }
    public static bool FloorAt(V p,LakeWay paths)=>Clearance(p,paths)>=0;

    // Low water is transparent. Shots stop at a support or a closed gate.
    public static bool Sight(V from,V to,LakeWay paths)
    {
        if(!Below(from) || !Below(to))return false;
        float north=Min(from.Y,to.Y),south=Max(from.Y,to.Y);
        if((paths&LakeWay.Gallery)==0 && north<Sill.Y && south>Sill.Y)return false;
        if((paths&LakeWay.Overflow)==0 && north<Level-82 && south>Level-82)return false;
        foreach(var pier in Piers)
        {
            if(pier.At.Y<north-pier.Radius || pier.At.Y>south+pier.Radius)continue;
            if(Battle.LineDistance(pier.At,from,to)<pier.Radius-.12f)return false;
        }
        return true;
    }
    public static Basin RoomAt(V at)
    {
        float nearest=-999;Basin room=Basin.Shaft;
        foreach(var patch in Platforms)
        {
            float d=patch.Clearance(at);
            if(d<=nearest)continue;
            nearest=d;room=patch.Room;
        }
        return room;
    }
    public static string Name(Basin room)=>room switch {
        Basin.Shaft=>"Schrägschacht",Basin.Garden=>"Umgekehrter Garten",Basin.Hidden=>"Unter dem Vorhang",
        Basin.Landing=>"Die zwei Lungen",Basin.Lotus=>"Lilienkammer",Basin.Porcelain=>"Porzellankammer",
        Basin.Gallery=>"Flutwarte",Basin.Vault=>"Glockengewölbe",_=>"Überlauf"
    };
}
