#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Visibility graph for Grauwacht. The four versions only depend on the open
// gates. A running client needs neither a baked navigation map nor an editor.
public static class CourtPath
{
    static readonly Lazy<Network>[] graphs=[
        new(()=>new Network(Access.None)),new(()=>new Network(Access.Gate)),
        new(()=>new Network(Access.Locks)),new(()=>new Network(Access.All))];
    sealed class Network
    {
        public readonly Access Open;
        public readonly V[] Points;
        public readonly float[,] Length;
        public Network(Access doors)
        {
            Open=doors;
            var nodes=new List<V>();
            void Put(float x,float y)
            {
                V q=new(x,y);
                if(Citadel.Floor(q,doors) && !nodes.Contains(q))nodes.Add(q);
            }
            foreach(float y in new[]{0,Citadel.Stream,-Citadel.Stream})
            {
                float width=y==0?5.3f:3.43f;
                foreach(float d in new[]{-width,0,width})
                {
                    Put(-43.8f,y+d);Put(-30.4f,y+d);Put(-25.58f,y+d);Put(-20.4f,y+d);
                }
            }
            foreach(var house in Citadel.Homes)
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    Put(house.Center.X+x*(house.Half.X+.86f),house.Center.Y+z*(house.Half.Y+.86f));
            foreach(int i in new[]{0,1,2})
            {
                V center=i==2?Citadel.Bell-new V(0,5.27f):Citadel.Tower(i);
                float r=i==2?4.21f:3.04f;
                for(int d=0;d<6;d++)Put(center.X+r*Cos(d*Tau/6),center.Y+r*Sin(d*Tau/6));
            }
            Points=nodes.ToArray();
            int size=nodes.Count;
            Length=new float[size,size];
            for(int i=1;i<size;i++)for(int j=0;j<i;j++)
            {
                V a=Points[i],b=Points[j];
                Length[i,j]=Length[j,i]=Clear(a,b,doors)?V.Distance(a,b):float.PositiveInfinity;
            }
            for(int k=0;k<size;k++)for(int i=0;i<size;i++)for(int j=0;j<size;j++)
                Length[i,j]=Min(Length[i,j],Length[i,k]+Length[k,j]);
        }
    }

    static bool Clear(V a,V b,Access doors)
    {
        int n=(int)Ceiling(V.Distance(a,b)*4);
        for(int i=1;i<n;i++)
            if(!Citadel.Floor(V.Lerp(a,b,i/(float)n),doors))return false;
        return true;
    }

    public static void WarmUp()
    {
        foreach(var g in graphs)_=g.Value;
    }

    public static bool Next(V from,V goal,Access doors,out V step)
    {
        step=from;
        V a=from-War.Center,b=goal-War.Center;
        if(!Citadel.Floor(a,doors) || !Citadel.Floor(b,doors))return false;
        if(doors==Access.None && (a.X<Citadel.Gate)!=(b.X<Citadel.Gate))return false;
        if(Clear(a,b,doors)){step=goal;return true;}
        var graph=graphs[(byte)doors].Value;
        int n=graph.Points.Length;
        Span<float> tail=stackalloc float[n];
        for(int j=0;j<n;j++)
        {
            V next=graph.Points[j];
            tail[j]=Clear(b,next,doors)?V.Distance(b,next):float.PositiveInfinity;
        }
        float shortest=float.PositiveInfinity;
        for(int i=0;i<n;i++)
        {
            V next=graph.Points[i];
            float dist=V.Distance(a,next);
            if(dist<.22f || dist+V.Distance(b,next)>=shortest)continue;
            float best=float.PositiveInfinity;
            for(int j=0;j<n;j++)best=Min(best,graph.Length[i,j]+tail[j]);
            // Near ties favour a farther visible step. This avoids oscillation
            // between collinear nodes on a bridge.
            float cost=dist+best-.001f*dist;
            if(cost>=shortest || !Clear(a,next,doors))continue;
            shortest=cost;step=War.Center+next;
        }
        return float.IsFinite(shortest);
    }
}
