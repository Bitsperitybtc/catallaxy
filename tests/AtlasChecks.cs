#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void AtlasChecks()
    {
        int initial=checks;
        var old=Province.Atlas;
        var forest=Bellvale.Forest;
        Test(old.Roads is [var established] && established==forest &&
            old.Exits(forest.To).Single().A==forest.B && old.Exits(forest.From).Single().A==forest.A,"two legible sides");
        // A test valley west of the cider press, with a river that can
        // only be crossed at a narrow bridge north of the approach.
        var newCountry=new LandSheet("test-valley",new(-186,-25),new(-125,23),
            p=>p.X< -137 || Abs(p.Y+7)<3.5f,
            p=>Abs(p.X+158)>2.7f || Abs(p.Y+17)<1.9f,new(new(-154,0),new(720,394),new(9,5)));
        var crossing=new Seam("test-pass",forest.From,newCountry.Id,new(-124,-7),new(-135,-7));
        V lodge=new(-174,8);
        var island=old.Extend(newCountry,crossing);
        Test(!old.Open(lodge) && island.Open(lodge) && !Province.Open(lodge),"edition isolated from live world");
        Test(old.Exits(forest.From).Count()==1 && island.Exits(forest.From).Count()==2,"no global registration");
        Test(island.Exits(newCountry.Id).Single().B==crossing.A,"reversed landing");
        Test(!island.Clear(crossing.A,lodge) && island.Clear(crossing.A,crossing.B),"no walking across new river");
        void Invalid(Func<LandAtlas> bad,string why)
        {
            try{bad();}catch(ArgumentException){Test(true,why);return;}
            Test(false,why);
        }
        Invalid(()=>old.Extend(newCountry),"disconnected");
        Invalid(()=>old.Extend(newCountry,crossing with{B=new(-158,-7)}),"in the water");
        Invalid(()=>old.Extend(newCountry,crossing with{B=new(-181,-7)}),"open endpoints but blocked in between");
        Invalid(()=>old.Extend(newCountry,crossing with{A=crossing.B}),"wrong shore");
        Invalid(()=>old.Extend(newCountry,crossing with{Id=forest.Id}),"reused road name");
        Invalid(()=>island.Extend(newCountry,crossing),"reused place name");
        Invalid(()=>old.Extend(newCountry with{Map=new(default,default,V.One)},crossing),"off the drawing");
        Invalid(()=>old.Extend(newCountry with{High=new(-125,127)},crossing),"collides with lower level");
        static bool Original(V p)
        {
            bool bounds=p.X<Bellvale.Join?Bellvale.Outline.Contains(p) || p.Y>77 && Bellvale.OnPier(p):
                p.X<=Province.End && Abs(p.Y-Province.Trail(p.X))<=Province.Margin(p.X);
            return bounds && !Province.Water(p) && !Province.Chasm(p) && !Province.Rock(p) &&
                !(p.X<33 && Bellvale.Rampart(p)) && !Bellhouse.Obstructed(p) && !Bellvale.Built(p);
        }
        int oldFloor=0;
        for(int x=-130;x<=Province.End;x++)
        for(int y=-110;y<=96;y++)
        {
            var q=new V(x,y);
            if(old.Open(q)!=Original(q))throw new InvalidOperationException("legacy terrain differs "+q);
            if(!old.Open(q))continue;
            if(!island.Open(q) || !ReferenceEquals(old.At(q),island.At(q)))throw new InvalidOperationException("old route moved "+q);
            oldFloor++;
        }

        // Start on the current edition. Save a pin, a personal discovery
        // and a real position. Reload under the enlarged atlas, cross the
        // seam along a computed path, then reboot on the other side.
        using var store=new Archive(":memory:");
        var key=Identity();
        var realm=new Realm(store);
        var guest=realm.Enter(key,"Kael",Kind.Kael);
        var note=Bellwalk.Leaves[0];
        guest.Body.At=guest.Body.Prev=note.Site.At;
        void Input(V move,Request r=default)
        {
            realm.Submit(guest,new(new(move,guest.Body.At+move,Number:guest.Ack+1),r));realm.Step();
        }
        Input(default,new(Verb.Pin,Aim:Bellvale.Press));
        Test(note.Known(guest.Data) && guest.Data.Pins is [var pin] && pin==Bellvale.Press,"old save");
        var id=guest.Data.Id;
        void Reopen()
        {
            V place=guest.Body.At;
            realm.Leave(guest);realm.Save();
            realm=new Realm(store,surface:island);
            guest=realm.Enter(key,"Kael",Kind.Kael);
            Test(guest.Data.Id==id && guest.Body.At==place && note.Known(guest.Data) &&
                guest.Data.Pins.Contains(Bellvale.Press),"same character and position after reload");
        }
        Reopen();
        var mouse=new ClickRoute();
        foreach(var road in island.Roads)
        foreach(var dir in new[]{1,-1})
        {
            V start=dir==1?road.A:road.B,end=dir==1?road.B:road.A;
            var actor=new Unit(0,Kind.Sera,1,start,Loadout.Template(1));
            Test(mouse.Plan(realm.Terrain,actor,end) && !mouse.Adjusted && mouse.End==end,"mouse crosses "+road.Id);
            Test(realm.Terrain.Visible(start,end) && island.At(start)!.Map.Valid(island.At(start)!.Map.Plot(start),start,realm.Terrain),
                "visibility and pin from "+start);
        }
        Test(!new Footpath().Plan(guest.Body.At,lodge),"original pathfinder stays closed");
        var path=new Footpath(island);
        int steps=0,trips=0;
        void Walk(V aim)
        {
            if(!path.Plan(guest.Body.At,aim))throw new InvalidOperationException("no path "+aim);
            foreach(var end in path.Steps)
            {
                V from=guest.Body.At;
                Test(island.Clear(from,end),"route bends "+from+" to "+end);
                int budget=40+(int)(V.Distance(from,end)*21);
                while(V.DistanceSquared(guest.Body.At,end)>.0032f && --budget>0)
                {
                    Input(V.Normalize(end-guest.Body.At));
                    if(!island.Open(guest.Body.At))throw new InvalidOperationException("left the land");
                    steps++;
                }
                Test(budget>0,"walked to "+end+" from "+from+" now "+guest.Body.At);
            }
            Input(default);trips++;
        }
        Walk(lodge);
        Input(default,new(Verb.Pin,Aim:lodge));
        Test(guest.Data.Pins.Contains(lodge),"mark arrival");
        Reopen();
        Test(guest.Data.Pins.Contains(lodge),"new pin survives restart");
        Walk(Bellvale.Press);
        Walk(Bellvale.Forest.B);
        Walk(Province.Place(Stone.Town).At);
        Test(!old.Open(lodge),"live world unaffected");
        Console.WriteLine($"ATLAS_OK sheets={island.Pages.Count} roads={island.Roads.Count} oldFloor={oldFloor} legs={trips} steps={steps} reloads=2 checks={checks-initial}");
    }
}
