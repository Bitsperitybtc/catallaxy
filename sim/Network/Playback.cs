#nullable enable
using System;
using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Keep the latest full authority packet and render it locally. Interpolate remote
// bodies by one snapshot. Replay only the unacknowledged movement of this client.
// Neither health nor a remote hit is ever awarded by this code.
public sealed class Playback
{
    // Do not predict a whole path during a stalled world tick. The host
    // coalesces old movement orders on the next packet. Local input edges
    // still go to the server even when the feet have reached this limit.
    const int Horizon=9;
    readonly Queue<Order> history=new(Horizon+1);
    V[] starts=[],targets=[];
    public Snapshot? Frame {get;private set;}
    int tick,step,spacing=Wire.Interval;
    public int LastServerTick=>tick;
    public V Authoritative {get;private set;}
    public V LocalStride {get;private set;}
    public float Correction {get;private set;}
    public int Acknowledged=>Frame?.You.Ack??0;

    static V Walk(Snapshot s,V position,Order cmd)
    {
        Unit u=s.Me;
        if(s.People.Whale is {Notes:>0,Launch:0} && CloudSong.Ridge(position))
        {
            var push=CloudSong.Wind(position,s.Sim.Now);
            if(push!=default)position=s.Sim.Ground.Path(u,position,position+push);
        }
        bool cancel=Battle.InterruptsBasic(u,cmd,s.Sim.Now) && u.Stunned<=s.Sim.Now && u.Rooted<=s.Sim.Now;
        if(!cancel && !Battle.FreeFeet(u,s.Sim.Now) || s.You.Casting!=null || cmd.Cast!=Slot.None ||
            cmd.Move==default && u.Drift==default)return position;
        var walk=Battle.Normal(cmd.Move,default);
        // Skid reads the ground below the figure and keeps its slide in Me.
        u.At=position;
        return s.Sim.Walk(u,position,position+s.Sim.Skid(u,walk*(Battle.StepPace(u,walk,s.Sim.Now)/60)));
    }
    public void Receive(Snapshot next)
    {
        var old=Frame;
        bool transfer=old!=null && (next.Arena!=old.Arena || next.Me.Side!=old.Me.Side ||
            Lake.Below(Authoritative)!=Lake.Below(next.Me.At));
        if(transfer)history.Clear();
        int n=next.Sim.Actors.Count;
        if(targets.Length!=n){starts=new V[n];targets=new V[n];}
        for(int i=0;i<n;i++)
        {
            var u=next.Sim.Actors[i];
            var prior=old?.Sim.At(i);
            targets[i]=u.At;
            starts[i]=transfer || prior==null || prior.Side!=u.Side || prior.Hidden || V.DistanceSquared(prior.At,u.At)>9?u.At:prior.At;
        }
        Authoritative=next.Me.At;
        while(history.TryPeek(out var order) && order.Number<=next.You.Ack)history.Dequeue();
        var prediction=Authoritative;
        foreach(var cmd in history)prediction=Walk(next,prediction,cmd);
        Correction=old==null?0:V.Distance(prediction,old.Me.At);
        next.Me.At=!transfer && old!=null && Correction is >.0001f and <.38f?
            V.Lerp(old.Me.At,prediction,.76f):prediction;
        spacing=old==null || transfer?Wire.Interval:Math.Clamp(next.Sim.Now-tick,1,Wire.Interval);
        Frame=next;tick=next.Sim.Now;step=0;
    }
    public void Step(Order cmd,bool fresh)
    {
        if(Frame==null)return;
        history.Enqueue(cmd);
        bool predict=history.Count<=Horizon;
        if(!predict)history.Dequeue();
        var sim=Frame.Sim;
        if(!fresh)
        {
            sim.Events.Clear();
            if(sim.Now<tick+Wire.Interval+2)
            {
                sim.VisualTick();
                foreach(var shot in sim.Shots)shot.At+=shot.Velocity;
                foreach(var field in sim.Fields)
                {
                    if(!field.Active(sim.Now))continue;
                    if(field.Kind==FieldKind.Feather)continue;
                    if(field.Kind==FieldKind.Harmonic)field.Radius+=field.Move.X;
                    else {field.A+=field.Move;field.B+=field.Move;}
                }
            }
        }
        var u=Frame.Me;
        var moved=predict?Walk(Frame,u.At,cmd):u.At;
        if((u.Kind==Kind.Liora || u.Holding!=Slot.None) && cmd.Drawing && u.DrawFrom>0)
            u.Face=Battle.Normal(cmd.Aim-moved,u.Face);
        else if(moved!=u.At && u.DrawFrom<=0)u.Face=Battle.Normal(moved-u.At,u.Face);
        LocalStride=moved-u.At;
        u.At=moved;
        step++;
        for(int i=0;i<targets.Length;i++)
            if(i!=u.Id)sim.Actors[i].At=step>=spacing || starts[i]==targets[i]?
                targets[i]:V.Lerp(starts[i],targets[i],step/(float)spacing);
    }
}

public sealed partial class Battle
{
    internal void VisualTick()=>Now++;
}
