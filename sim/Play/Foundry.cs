#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum BellPhase:byte { Entry, Ready, Waves, Cool, Strike, Storm, Last, Won, Wipe }
public enum Handle:byte { Begin, Copper, Jade, Exit, Encore, Listen }
public record FurnaceView(long Id,BellPhase Phase,int Boss,int Began,int End,int People,int Valve,int Count,
    int Required,int LockedUntil,int TurnedBy,int Started,int Complete,int[] Actors,bool Clean,int Waves);

public sealed class Foundry
{
    // One local expedition for 1–4 characters. The lift and the old
    // maintenance gallery lead to a circular chamber under the village.
    public static readonly V Cage=new(-34,190),Threshold=new(-3.5f,190),Anvil=new(8,190),
        Hidden=new(-25,182.7f),West=new(4,184.4f),East=new(10,195.6f);
    public static V Valve(int index)=>index==0?West:East;
    public static readonly V[] Nests=[new(-21,190.5f),new(-10,189.5f)];
    public static bool Floor(V at)
    {
        if(at.X is >=-38 and <=-1 && Abs(at.Y-190)<=8.45f)return true;
        V offset=at-Anvil;
        return offset.LengthSquared()<=14.91f*14.91f;
    }
    public static float Canal(float x)
    {
        float d=x+17;
        return 190+2.34f*Sin(d*.46f)+.94f*Sin(d*.81f)+.62f*Sin(d*.21f);
    }
    public static float Breadth(float x)=>1.13f+.217f*Cos(x*.47f);
    public static bool Wet(V at)=>at.Y is >175 and <206 && at.X< -5 && Abs(at.Y-Canal(at.X))<Breadth(at.X);
    public static bool AtGate(V at)=>V.DistanceSquared(at,Threshold)<10;
    public static bool Approach(V at)=>V.DistanceSquared(at,Cage)<10;
    public static bool Turnable(int index,V at)=>V.DistanceSquared(at,Valve(index))<2.24f*2.24f;
    public static bool Testing(BellPhase phase)=>phase is >=BellPhase.Waves and <=BellPhase.Last;
    public static bool NeedsValve(BellPhase phase)=>phase is BellPhase.Cool or BellPhase.Storm;
    public static string Name(BellPhase phase)=>phase switch {
        BellPhase.Entry=>"Den Schlot räumen",BellPhase.Ready=>"Zur großen Glocke",
        BellPhase.Waves=>"Durch die Schallwellen",BellPhase.Cool=>"Die Form kühlen",
        BellPhase.Strike=>"Der Kern liegt frei",BellPhase.Storm=>"Gegen den Klang",
        BellPhase.Last=>"Letzter Schlag",BellPhase.Won=>"Das Lied der Glocke",_=>"Neuer Versuch"
    };
    public static int TurnTicks(int n)=>27+3*n;
    public static int Turns(int n)=>n+1;
    public static int WaveInterval(int n)=>Math.Max(128,172-9*n);
    public static int TimeLimit(int n)=>60*(101+n*13);
    public readonly List<Player> Party=[];
    public readonly long Id;
    public readonly Unit Founder;
    public readonly Unit[] Lizards;
    public BellPhase Phase;
    public int Began,End,ValveIndex,Count,Required,LockedUntil,TurnedBy=-1,Started,Complete,
        NextWave,Waves,NextHammer,People,Until,Vacant,Attempt;
    public bool Clean=true;
    public bool Active=>Testing(Phase);
    public Foundry(long id,Unit founder,Unit[] newts){Id=id;Founder=founder;Lizards=newts;}
    public FurnaceView View()=>new(Id,Phase,Founder.Id,Began,End,People,ValveIndex,Count,Required,LockedUntil,TurnedBy,
        Started,Complete,Party.Select(p=>p.Body.Id).ToArray(),Clean,Waves);
    public void Cancel(){TurnedBy=-1;Started=Complete=0;}
}
