using System;
using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public readonly record struct Conduit(V A,V B,float Height,bool Broken)
{
    public float Length=>V.Distance(A,B);
    public V Center=>(A+B)*.5f;
    public float Angle=>MathF.Atan2(A.Y-B.Y,B.X-A.X);
}
public static partial class Bellvale
{
    // One long branch climbs the left bank. At the shattered span the
    // stream crosses in mid-air. The sluice lies behind the final steps.
    public static V Lintel=>Mouth-new V(0,3.55f);
    public static readonly V Cascade=new(-36.27f,-84.913f);
    public static readonly V Porcelain=new(51,-59);
    public static Conduit[] Flumes=>FlumeSurvey.Channels;
    static class FlumeSurvey { internal static readonly Conduit[] Channels=Plan.SurveyFlumes(); }
    static partial class Plan
    {
        internal static Conduit[] SurveyFlumes()
        {
            List<Conduit> arcs=[];
            void Run(float h,int breach,params V[] line)
            {
                for(int i=1;i<line.Length;i++)arcs.Add(new(line[i-1],line[i],h,i==breach));
            }
            Run(7.43f,3,new(-4.313f,-36.4f),new(6.582f,-36.4f),new(17.16f,-36.4f),new(27.27f,-36.4f));
            Run(7.846f,4,new(-4.313f,-36.4f),new(-4.111f,-46.1f),new(-3.167f,-55.174f),
                new(-2.78f,-65.94f),new(-2.902f,-77.26f),new(-2.16f,-87.77f),new(-2.642f,-97.42f));
            Run(7.846f,0,new(-2.78f,-65.94f),new(8.497f,-65.94f),new(19.2f,-65.94f));
            Run(8.456f,1,new(-2.16f,-87.77f),new(16.963f,-87.77f),new(22.84f,-87.77f));
            Run(7.46f,1,new(45.904f,-65.135f),new(57.114f,-65.516f),new(67.59f,-65.534f));
            return arcs.ToArray();
        }
        static void Aqueduct(List<Pitch> all)
        {
            var columns=new Dictionary<V,int>();
            foreach(var a in Flumes)
            foreach(var q in new[]{a.A,a.B})
            {
                int mm=(int)MathF.Round(1000*a.Height);
                if(!columns.TryGetValue(q,out int old) || old<mm)columns[q]=mm;
            }
            foreach(var (position,mm) in columns)all.Add(new(Work.Pillar,position,new V(1.377f),0,mm));
            all.Add(new(Work.Abutment,Lintel+new V(0,-2.17f),new(2.849f,2.073f),0,0));
            foreach(int s in new[]{-1,1})
                all.Add(new(Work.Abutment,Lintel+new V(s*5.841f,-1.127f),new(3.045f,3.017f),0,s));
            all.Add(new(Work.Cascade,Cascade+new V(0,-2.54f),new(6.263f,2.381f),0));
            all.Add(new(Work.Shard,new(46.353f,-54.39f),new(2.371f,1.121f),.624f));
            all.Add(new(Work.Shard,new(56.446f,-61.329f),new(1.635f,1.241f),-.714f,1));
            all.Add(new(Work.Shard,new(62.378f,-48.982f),new(2.091f,1.267f),.293f));
            all.Add(new(Work.Shard,new(22.094f,-39.355f),new(1.997f,1.189f),-.482f,1));
            all.Add(new(Work.Shard,new(-24.4f,-69.161f),new(1.944f,1.142f),.641f));
        }
    }
}
