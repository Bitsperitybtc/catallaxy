#nullable enable
using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    internal LakeKey Approaching;
    long walkInWater;
    LakeWay waterLevel;
    internal bool TouchLake(LakeKey point)
    {
        if(View==null || !Hero.Alive || InMatch || point==LakeKey.None || !Lake.Near(Hero.At,point))return false;
        if(!Lake.Available(point,View.People.Lake,Time))return false;
        if(point==LakeKey.Wheel && View.You.Data.Bag.Worn!=Trinket.Bell)return false;
        // Feet on screen run ahead of the last world snapshot. Do not spend
        // a click on a request the world will reject as still out of reach.
        if(!WaterReached(point))
        {
            if(Approaching==point)return false;
            V target=Lake.Point(point);
            if(!PlanWalk(target))return false;
            searching=chasing=draggingGround=false;
            Approaching=point;walkInWater=View.You.Data.Sound;
            Destination=PathOrder.End;return true;
        }
        Approaching=LakeKey.None;followingMark=null;
        searching=chasing=draggingGround=false;
        if(Options.Has("--key-check"))GD.Print($"LAKE_TOUCH {point} at={Hero.At} confirmed={playback.Authoritative}");
        Send(Lake.Touch(point,View.People.Lake));
        return true;
    }

    bool WaterReached(LakeKey point)
    {
        if(playback.Frame==null || View!=playback.Frame)return true;
        V at=playback.Authoritative;
        return Lake.Near(at,point) && ((Province)Sim.Ground).Visible(at,Lake.Point(point));
    }

    internal static float HandleHeight(LakeKey k)=>k switch
    {
        LakeKey.Descend=>1.36f,LakeKey.Leave=>1.16f,LakeKey.Rope=>1.378f,LakeKey.Paper=>1.33f,
        LakeKey.Wheel=>.53f,LakeKey.Spill=>1.33f,_=>1.081f
    };

    internal bool Shown(LakeKey k)
    {
        if(View==null || InMatch || !Hero.Alive || V.DistanceSquared(Hero.At,Lake.Point(k))>22*22)return false;
        if(!Lake.Available(k,View.People.Lake,Time))return false;
        if(k==LakeKey.Wheel && (View.You.Data.Bag.Worn!=Trinket.Bell || Land?.Occupied!=null))return false;
        if(View.People.Lake is {} water)
        {
            if(k==LakeKey.Lotus && water.West.Moving || k==LakeKey.Porcelain && water.East.Moving)return false;
            if(k==LakeKey.Rope && water.Iria.Phase==Tide.Lost && Time<water.Iria.Until)return false;
        }
        return true;
    }
    internal bool HoverLake(out LakeKey handle)
    {
        handle=LakeKey.None;
        if(Land==null || View==null || InMatch || Focus>=0 && Sim.At(Focus) is {} target && Sim.Enemies(Hero,target) ||
           Pad.Panel!=Layer.Game || Pad.Aiming!=Slot.None || Input.IsKeyPressed(Key.Ctrl))return false;
        foreach(var k in Lake.Handles)
        {
            if(!Shown(k))continue;
            var gap=(Pointer-Screen(Lake.Point(k),HandleHeight(k)))/ScaleAt(Lake.Point(k));
            float radius=k switch
            {
                LakeKey.Descend or LakeKey.Leave=>1.867f,LakeKey.Spill=>1.275f,
                LakeKey.Wheel=>.644f,LakeKey.Paper=>1.16f,LakeKey.Rope=>.733f,_=>.913f
            };
            if(Abs(gap.X)>radius || gap.Y>HandleHeight(k)*.83f+.362f)continue;
            float top=k==LakeKey.Rope?4.12f:k is LakeKey.Descend or LakeKey.Leave?2.36f:1.04f;
            if(gap.Y< -top)continue;
            handle=k;return true;
        }
        return false;
    }

    bool ArriveAtLakeHandle(V target)
    {
        var k=Approaching;
        if(k==LakeKey.None)return false;
        if(View==null || chasing || !Shown(k) || target!=PathOrder.End || !Lake.Near(target,k) ||
           walkInWater!=View.You.Data.Sound)
        {
            Approaching=LakeKey.None;return false;
        }
        if(!Lake.Near(Hero.At,k) || !WaterReached(k) || !((Province)Sim.Ground).Visible(Hero.At,Lake.Point(k)))return false;
        if(!TouchLake(k))return false;
        AcknowledgedClick=-1000;
        return true;
    }

    int waterTrace=-2;
    bool lastFold;
    (Bowl West,Bowl East,Waterworks? Water,Tide Phase,int HP) previousSound;
    void LakeTrace()
    {
        if(View==null || InMatch)return;
        var now=View.People.Lake;
        var snapshot=(now?.West??default,now?.East??default,now?.Water,now?.Iria.Phase??Tide.Rest,
            now is {Iria.Active:true}?Sim.At(now.Iria.Actor)?.Hp??0:0);
        int under=Lake.Below(Hero.At)?1:0;
        bool first=waterTrace!=under;
        if(first || previousSound!=snapshot || now!=null && lastFold!=View.You.Data.Memories.Contains(Lake.Fold))
        {
            previousSound=snapshot;waterTrace=under;
            lastFold=View.You.Data.Memories.Contains(Lake.Fold);
            GD.Print($"WATER t={Time} below={under} at={Hero.At} {snapshot} fold={View.You.Data.Memories.Contains(Lake.Fold)} bell={View.You.Data.Bag.Has(Trinket.Bell)}");
        }
        if(!first && Clock%15!=0)return;
        foreach(var k in Lake.Handles)
        {
            if(!Shown(k))continue;
            var p=Screen(Lake.Point(k),HandleHeight(k));
            if(p.X is >=0 and <=1440 && p.Y is >=0 and <=810)
                GD.Print($"LAKE_AT {k} {p.X:F0} {p.Y:F0} reach={Lake.Near(Hero.At,k)}");
        }
    }
}
