#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Thessa's plan for companions and rivals. Stone and wind keep people away,
// water prepares, and the long charges are saved for somebody who is held or
// too far away to punish them.
public static class ElementPath
{
    public static Order? Next(Battle sim,Unit u,NightPath.Prey foe,Func<Slot,bool> free)
    {
        int now=sim.Now,held=u.DrawFrom>0?now-u.DrawFrom:0,full=Battle.FullAt(u);
        float range=V.Distance(u.At,foe.At),hp=u.Hp/(float)u.MaxHp;
        V axis=Battle.Normal(foe.At-u.At,u.Face),edge=Battle.Side(axis)*(((now>>6)&1)==0?1:-1);
        V away=range<7?-axis+edge*.35f:range>9.5f?axis:edge;
        var body=sim.At(foe.Id);
        bool wet=body!=null && sim.Soaked(body),ripe=body!=null && sim.Ripe(body),dodge=free(Slot.Dodge) && u.Rooted<=now;
        bool Holds(Art art,out Slot slot)
        {
            slot=u.Build.Key(art);
            return slot!=Slot.None && u.Build.Rank(art)>0 && free(slot) && u.Gauge>=sim.Price(u,slot);
        }
        Order Cast(Slot slot,V at,int target=-2)=>new(slot==Slot.Dodge?default:away,at,slot,Selected:target==-2?foe.Id:target);
        Order Hold(Slot slot,V at)=>new(away,at,Held:slot);
        float Reach(Slot slot)=>sim.Description(u,slot,ActionStep.First).Reach;
        V Lead(float ticks)=>foe.At+(foe.Late-foe.At)*Min(1,ticks/Max(8,Min(34,9+range*3)));

        // The wind answers whoever arrives. A boulder in the way goes along.
        // The current strikes when it rests on somebody or crosses the prey.
        if(sim.Owned(u,FieldKind.Current) is {} current && u.Build.Key(Art.Bolt) is not Slot.None and var trigger)
        {
            bool there=V.Distance(current.A,foe.At)<Battle.ShockRadius(false,false)-.3f;
            if(there && (wet || current.Health==0) || V.Distance(current.A,u.At)<.2f && range<2.2f)return Cast(trigger,foe.At);
        }
        // Whoever is soaked gets the wind, if it can reach.
        if(dodge && ripe && !foe.Held && range<Battle.GustReach-.2f)return Cast(Slot.Dodge,foe.At) with {Held=u.Holding};
        if(dodge && range<(ripe || !Holds(Art.Flood,out _)?3.1f:2.2f))return Cast(Slot.Dodge,foe.At) with {Held=u.Holding};
        if(dodge && range<9)
            foreach(var f in sim.Fields)
                if(f.Kind==FieldKind.Boulder && f.Owner==u.Id && f.Move==default && f.Active(now) && V.Distance(f.A,u.At)<3.4f &&
                    Battle.LineDistance(f.A,u.At,foe.Soon)<.7f && V.Distance(f.A,foe.At)<range)
                    return Cast(Slot.Dodge,foe.Soon) with {Held=u.Holding};
        if(u.Holding!=Slot.None)
        {
            var key=u.Holding;
            switch(Battle.Skilled(u,key))
            {
                case Art.Orbs:return held>=Battle.TapTime?Cast(key,foe.At):Hold(key,foe.At);
                case Art.Ember:
                    float flight=range/.52f;
                    return held>=full+1 || range<3.4f && held>=Battle.TapTime+4 || foe.Life<.12f?Cast(key,Lead(5+flight)):Hold(key,foe.Late);
                case Art.Flood:
                    // Let the water wait until they are still, but not for long.
                    return held>=full && (foe.Held || held>=full+14) || range<2.4f && held>=Battle.TapTime+2?Cast(key,Lead(Battle.JetDelay*.6f)):Hold(key,foe.Soon);
                case Art.Rock:return held>=full || range<2.6f && held>=Battle.TapTime?Cast(key,foe.At):Hold(key,foe.At);
                default:
                    V place=u.At+axis*Math.Clamp(range-1.4f,1.6f,5);
                    return held>=Battle.TapTime+8?Cast(key,place):Hold(key,place);
            }
        }
        if(hp<.3f && range<4.5f && Holds(Art.Shell,out var shell))return Cast(shell,u.At,-1);
        bool stone=Holds(Art.Rock,out var rock);
        // The ring breaks as soon as somebody stands in it.
        if(u.Stones>0 && stone && range<Battle.SunderReach-.2f && !foe.Held)return Cast(rock,foe.At);
        if(u.Stones==0 && stone && range>6.2f)return Hold(rock,foe.At);
        if(u.Stones==0 && stone && range is >1 and <5.2f)return Cast(rock,Lead((5+Battle.StoneDelay)*(foe.Held?0:.55f))-axis*.3f);
        if(range<3.4f && u.Rooted<=now && Holds(Art.Gale,out var gale))return Cast(gale,u.At-axis*4+edge*1.6f);
        if(hp<.62f && Holds(Art.Spring,out var spring))return Cast(spring,u.At,-1);
        if(sim.Owned(u,FieldKind.Current)==null && Holds(Art.Bolt,out var bolt) && range<Reach(bolt) && (wet && !foe.Held || foe.Life<.15f || range>6))return Cast(bolt,foe.At);
        if(hp<.5f && u.OrbCount>0 && Battle.OrbAt(u,0)==Element.Water && range>3 && Holds(Art.Orbs,out var sip))return Cast(sip,u.At,-1);
        if(Holds(Art.Orbs,out var orbs) && range<Reach(orbs)-.2f && (range>3.4f && u.OrbCount>=4 || u.OrbCount>0 && foe.Life<.08f*u.OrbCount))return Hold(orbs,foe.At) with {Selected=foe.Id};
        bool flood=Holds(Art.Flood,out var water);
        // Creatures are gathered first and struck once.
        if(Holds(Art.Vortex,out var vortex) && range<Reach(vortex) && (foe.Held || Crowd(sim,u,foe.At)>1))return Cast(vortex,foe.Soon);
        if(Holds(Art.Concord,out var chord) && range<Reach(chord))
        {
            // An empty circle is wasted. Two elements are worth it, one if he cannot leave.
            int kinds=Battle.Kinds(sim.Choir(u,foe.Soon,sim.Description(u,chord,ActionStep.First).Width-.6f));
            if(kinds>=2 || kinds==1 && (foe.Held || foe.Life<.4f))return Cast(chord,foe.Soon);
        }
        if(range is >2.2f and <6 && Holds(Art.Blaze,out var blaze))return Hold(blaze,foe.At);
        if(range is >2.2f and <5 && body is {Player:true,Kit.Reach:<4} && Holds(Art.Bulwark,out var wall))return Hold(wall,foe.At);
        // Close by the pool alone has to do, the wind comes next.
        if(flood && range<Reach(water)-.3f)return range<3.6f?Cast(water,foe.Soon):Hold(water,foe.Soon);
        if(Holds(Art.Ember,out var ember))
        {
            if((foe.Held && range>2.5f || range>6.4f) && range<Battle.LanceReach(u.Build.Rank(Art.Ember))-1)return Hold(ember,foe.Late);
            if(range<Reach(ember)-.4f)return Cast(ember,Lead(5+range/Battle.EmberSpeed));
        }
        return null;
    }
    static int Crowd(Battle sim,Unit u,V at)
    {
        int n=0;
        foreach(var v in sim.Actors)if(sim.Enemies(u,v) && V.Distance(v.At,at)<3.2f)n++;
        return n;
    }
}
