using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public static partial class Bellvale
{
    // One source for clearance, the cartographer and the painter.
    public static LandSurvey Map=>Atlas.Value;
    static class Atlas
    {
        public static readonly LandSurvey Value=new("bellvale","Glockenauen",Outline,Routes(),Places,Bridges);
    }
    static Trail[] Routes()
    {
        var east=new List<V>{new(West,0),V.Zero};
        for(int i=23;i<=Join;i++)east.Add(Province.OnRoad(i));
        List<Trail> ways=[
            new("market",1.33f,east.ToArray()),
            new("canal",1.31f,new(0,-35),new(0,0),new(0,32)),
            new("floodmarks",.69f,new(-23,-14),new(-17,-16.3f),new(-3,-16.3f),new(1,-17.5f),
                new(13,-18),new(14,-12),new(15,-9),new(19,-8),new(22,-6),new(22,0)),
            new("mills",.65f,new(-23,0),new(-22,-7),new(-24,-12),new(-23,-14),
                new(-20,-18),new(-15,-18)),
            new("inn",.69f,new(0,21),new(8,21.6f),new(14,20),new(18,18),new(22,18),new(24.6f,16),new(25,11),new(24,4),new(22,0)),
            new("store",.74f,new(-23,0),new(-24,7),new(-23,15),new(-18,17),new(-13,15),new(-11,10),new(-5,10),new(0,5)),
            new("herbs",.65f,new(-19,17),new(-15,20),new(-11,20),new(-11,10)),
            new("port",.63f,new(18,18),new(14,19),new(13.9f,12),new(9,10.5f),new(4.5f,11),new(.84f,9)),
            new("press",1.12f,new(West,0),new(-42,0),new(-53,-3),new(-66,-4),new(-79,1),
                new(-88,1),new(-97,-3),Press),
            new("ridge",.8f,new(-107,-6),new(-102,-19),new(-94,-27),new(-85,-28),new(-77,-41),
                new(-73,-50),new(-56,-55),new(-46,-55),new(-31,-61),new(-15,-60),new(-4,-60),new(5,-57)),
            new("orchard",.91f,new(-66,-4),new(-60,-14),new(-60,-24),new(-66,-36),new(-77,-41)),
            new("furrow",.73f,new(-106,-6),new(-97,13),new(-93,25),new(-84,33),new(-74,34),
                new(-62,35),new(-55,47),new(-45,51),new(-42,65)),
            new("apple",.93f,new(-53,-3),new(-49,11),new(-53,23),new(-62,35)),
            new("weir",1.16f,new(0,-35),new(3,-43),new(5,-57),new(3,-72),new(7,-79),Mouth),
            new("spring",.71f,new(-34,-78),new(-31,-72),new(-31,-61)),
            new("siphon",.82f,new(4,-69),new(16,-76),new(26,-75),new(29,-65),new(31,-61),new(42,-61),
                new(51,-59),new(66,-53),new(82,-48),new(88,-39),new(81,-27),new(72,-22),new(66,-9),Province.OnRoad(68)),
            new("clay",.84f,new(5,-57),new(13,-53),new(21,-54),new(31,-61)),
            new("fern",.75f,new(51,-59),new(51,-45),new(58,-33),new(56,-24),new(45,-15),new(43,-5),Province.OnRoad(42)),
            new("night",1.06f,new(0,32),new(4,43),new(14,50),new(17,58),new(12,72),Jetty),
            new("jetty",.764f,Jetty,Pontoon),
            new("silk",.79f,new(-62,35),new(-40,39),new(-26,46),new(-25,56),new(-18,59),
                new(-4,59),new(5,57),new(17,58)),
            new("summer",.68f,new(-42,65),new(-38,72),new(-26,73),new(-18,59)),
            new("rushes",.87f,new(17,58),new(21,54),new(42,54),new(54,58),new(67,50),
                new(78,39),new(88,38),new(99,28),new(105,18),Province.OnRoad(110)),
            new("dam",.87f,new(54,58),new(51,48),new(56,33),new(66,25),new(70,13),Province.OnRoad(68)),
            new("whisker",.748f,Province.OnRoad(142),new(141,15.2f),new(137.38f,23),new(137.217f,31.41f),Sill(1)),
            new("riverstone",.78f,Province.OnRoad(147),new(146,3),new(147,-7),new(147.5f,-17),new(155,-18)),
            new("bank",.692f,Province.OnRoad(111),new(119,-5),Province.Crossings[0].Left,new(122,-14),Province.Crossings[1].Left),
            new("falls",.65f,new(105,18),new(115,24),new(121,31.41f),Sill(-1),new(121.041f,31.41f),new(121,18),Province.OnRoad(120))
        ];
        foreach(var house in Bellhouse.All)
            ways.Add(new("step-"+house.Id,.58f,house.Apron,house.Lane));
        return ways.ToArray();
    }
}
