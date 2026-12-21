#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Bounds are a broad phase. The actual shore and the walkable portion are
// independent, so an illustration can distinguish trees, water and open air.
public sealed record LandSheet(string Id,V Low,V High,Func<V,bool> Shore,Func<V,bool> Ground,
    Chart Map,bool CheckCorners=true)
{
    internal bool Owns(V p)=>p.X>=Low.X && p.X<=High.X && p.Y>=Low.Y && p.Y<=High.Y && Shore(p);
}

// The first survey keeps ownership of its existing ground. New sheets add
// territory outside it. A seam points to dry land on *both* drawings.
// The same grid is shared by all clients of this edition of the atlas.
public sealed class LandAtlas
{
    readonly LandSheet[] pages;
    readonly Seam[] links;
    internal readonly Lazy<Footpath.Grid> Paths;
    public readonly V Low,High;
    public IReadOnlyList<LandSheet> Pages {get;}
    public IReadOnlyList<Seam> Roads {get;}

    public LandAtlas(LandSheet first):this([first],[]){}
    LandAtlas(LandSheet[] sheets,Seam[] joins)
    {
        pages=sheets;links=joins;
        Pages=Array.AsReadOnly(sheets);Roads=Array.AsReadOnly(joins);
        Low=pages[0].Low;High=pages[0].High;
        var ids=new HashSet<string>();
        foreach(var page in pages)
        {
            if(string.IsNullOrWhiteSpace(page.Id) || !ids.Add(page.Id) ||
                !float.IsFinite(page.Low.LengthSquared()+page.High.LengthSquared()) ||
                page.Low.X>=page.High.X || page.Low.Y>=page.High.Y ||
                !Lake.Surface(page.Low) || !Lake.Surface(page.High))
                throw new ArgumentException("Invalid surface sheet "+page.Id);
            Low=V.Min(Low,page.Low);High=V.Max(High,page.High);
        }
        var names=new HashSet<string>();
        foreach(var road in links)
        {
            if(string.IsNullOrWhiteSpace(road.Id) || !names.Add(road.Id) || road.From==road.To ||
               !Landing(road.From,road.A) || !Landing(road.To,road.B) ||
               !Clear(road.A,road.B) || !Clear(road.B,road.A))
                throw new ArgumentException("Invalid road "+road.Id);
        }
        Paths=new(()=>new Footpath.Grid(this));
    }

    bool Landing(string id,V at)=>At(at) is {} sheet && sheet.Id==id && sheet.Ground(at) &&
        sheet.Map.OnPaper(sheet.Map.Plot(at)) && V.DistanceSquared(sheet.Map.Read(sheet.Map.Plot(at)),at)<.00001f;

    public LandAtlas Extend(LandSheet sheet,params Seam[] connections)
    {
        if(connections.Length==0 || connections.Any(s=>s.To!=sheet.Id && s.From!=sheet.Id))
            throw new ArgumentException("Each new road must serve "+sheet.Id);
        return new([..pages,sheet],[..links,..connections]);
    }
    public LandSheet? At(V point)
    {
        foreach(var page in pages)if(page.Owns(point))return page;
        return null;
    }
    public bool Open(V p)=>At(p)?.Ground(p)==true;
    public bool Clear(V start,V end)
    {
        if(!Open(start) || !Open(end))return false;
        int n=(int)Ceiling(V.Distance(start,end)*12);
        for(int i=1;i<n;i++)if(!Open(V.Lerp(start,end,i/(float)n)))return false;
        return true;
    }

    // Orient either way. The A side is always the point a visitor can
    // see on the current map. B is the safe arrival on the next one.
    public IEnumerable<Seam> Exits(string page)
    {
        foreach(var road in links)
        {
            if(road.From==page)yield return road;
            else if(road.To==page)yield return new(road.Id,road.To,road.From,road.B,road.A);
        }
    }
}

public sealed partial class Province
{
    public static LandAtlas Atlas=>Journeys.Sheets;
    static class Journeys
    {
        public static readonly LandAtlas Sheets=Draw();
        static LandAtlas Draw()
        {
            var local=Bellvale.Map;
            var east=Bellvale.Forest;
            var valley=new LandSheet(local.Id,local.Rim.MinCorner,local.Rim.MaxCorner,
                p=>p.X<Bellvale.Join && (local.Rim.Contains(p) || p.Y>77 && Bellvale.OnPier(p)),
                p=>!Water(p) && !Chasm(p) && !(p.X<33 && Bellvale.Rampart(p)) &&
                    !Bellhouse.Obstructed(p) && !Bellvale.Built(p),Chart.Vale);
            var road=new LandSheet(east.To,new(Bellvale.Join,-70),new(End,70),
                p=>Abs(p.Y-Trail(p.X))<=Margin(p.X),p=>!Chasm(p) && !Rock(p),
                Chart.Map(east.B,WarMode.Peace),CheckCorners:false);
            return new LandAtlas(valley).Extend(road,east);
        }
    }
}
