using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public static partial class Bellvale
{
    // At the hollow tree the actual carriageway lies between two lips
    // of bark. Its upper half is a canopy and never blocks ground shots.
    public const float LogHalf=4.039f,LogBore=2.173f,LogShell=.46f;
    public static V LogAxis=>V.Normalize(new(10,-1));
    public static V Hollow=>new(82.731f,38.527f);
    public static V Sill(int side)=>new(129+4.663f*side,31.414f);
    public static V MouthOfWood=>Province.OnRoad(165);
    static partial class Plan
    {
        static void Underwood(List<Pitch> all)
        {
            foreach(int s in new[]{-1,1})
            {
                V q=Hollow+s*Battle.Side(LogAxis)*(LogBore+LogShell*.5f);
                all.Add(new(Work.Root,q,new(LogHalf,.5f*LogShell),Atan2(-LogAxis.Y,LogAxis.X),s));
                foreach(int d in new[]{-1,1})
                    all.Add(new(Work.Newel,Sill(s)+new V(-s*.302f,d*2.317f),new(.824f,.716f),d*s*.083f,s*(d==1?1:2)));
                V turn=MouthOfWood+new V(-1.06f*s,s*4.697f);
                all.Add(new(Work.Newel,turn,new(1.038f,.891f),-.222f,s*3));
            }
            void Fallen(V a,V b,float w,int index)=>Line(all,Work.Bole,a,b,w,index);
            void Ring(V p,int k,float radius)=>all.Add(new(Work.Husk,p,new(radius,radius*.883f),.67f*k,k));
            Fallen(new(51.34f,10.493f),new(57.16f,8.361f),.871f,0);
            Fallen(new(60.03f,-16.5f),new(64.221f,-14.648f),1.019f,2);
            Fallen(new(83.517f,12.918f),new(89.923f,16.71f),1.117f,1);
            Fallen(new(97.287f,-14.736f),new(106.319f,-12.559f),1.161f,0);
            Fallen(new(104.816f,23.217f),new(109.736f,27.327f),.973f,2);
            Fallen(new(66.993f,36.371f),new(72.336f,37.354f),.891f,1);
            Fallen(new(92.138f,-34.24f),new(96.88f,-31.81f),1.033f,0);
            Fallen(new(146.1f,24.7f),new(151.2f,26.883f),1.061f,2);
            Fallen(new(137.34f,-24.331f),new(145.82f,-26.399f),.974f,1);
            Ring(new(45.732f,7.263f),0,1.094f);
            Ring(new(50.523f,-8.993f),1,.79f);
            Ring(new(61.342f,9.816f),4,1.219f);
            Ring(new(91.319f,12.239f),3,1.135f);
            Ring(new(94.814f,-10.844f),1,1.316f);
            Ring(new(113.036f,-10.89f),2,1.215f);
            Ring(new(79.86f,44.987f),3,1.087f);
            Ring(new(112.244f,27.572f),0,1.44f);
            Ring(new(147.76f,17.177f),4,1.143f);
            // Old nailboards stand away from the swing of the door or
            // the running line of an otter. Their painted arrows match M.
            all.Add(new(Work.Readout,new(41.373f,5.121f),new(.63f,.427f),.18f));
            all.Add(new(Work.Readout,new(92.548f,38.438f),new(.574f,.453f),-.126f,1));
            all.Add(new(Work.Readout,new(123.21f,9.25f),new(.63f,.422f),-.351f,2));
        }
    }
}
