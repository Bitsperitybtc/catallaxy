using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum HomeId:byte { Mill, Guild, Inn, Herbalist, Lodge, Gauges, Kiln, Boats }
public sealed partial record Bellhouse(HomeId Id,string Name,Barrier Shell,int Yaw,float Scale,V Lane)
{
    public readonly V Front=new(Sin(Yaw*PI/180),Cos(Yaw*PI/180));
    public V Right=>new(Front.Y,-Front.X);
    public V At=>Shell.Center;
    public V Point(float x,float y)=>At+x*Right+y*Front;
    public V Local(V p)=>new(V.Dot(p-At,Right),V.Dot(p-At,Front));
    public V Apron=>Point(0,Shell.Half.Y+1.15f);
    public static readonly Bellhouse[] All=[
        new(HomeId.Mill,"Mahlwerk am Rad",new(new(-14,-9),new(4.5f,3.8f)),8,1.55f,new(-13,0)),
        new(HomeId.Guild,"Blaue Wegwarte",new(new(7.5f,-10.7f),new(4.2f,3.35f)),-14,1.55f,new(7,0)),
        new(HomeId.Inn,"Zum roten Kranich",new(new(19,12.95f),new(4.3f,3.6f)),-21,1.55f,new(17,18.4f)),
        new(HomeId.Herbalist,"Glashaus",new(new(-17.5f,11.8f),new(4.3f,3)),23,1.55f,new(-16,16)),
        new(HomeId.Lodge,"Forsthaus",new(new(78,-10.1f),new(3.35f,2.7f)),-23,1.22f,Province.OnRoad(76)),
        new(HomeId.Gauges,"Haus der Pegel",new(new(-15.7f,-22),new(4.15f,3.4f)),6,1.57f,new(-16,-16.3f)),
        new(HomeId.Kiln,"Ofen der Scherben",new(new(20.3f,-13.7f),new(4.19f,3.61f)),-14,1.62f,new(19,-8)),
        new(HomeId.Boats,"Bootshaus",new(new(8.7f,16.3f),new(4.21f,3.58f)),9,1.63f,new(9.2f,21.6f))
    ];
    public static readonly Barrier[] Footprints=Array.ConvertAll(All,h=>h.Shell);
}
