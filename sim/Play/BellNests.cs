using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public readonly record struct Den(Kind Animal,V At,bool Grazing=false,V Roam=default);
public static partial class Bellvale
{
    // An encounter belongs to a place, not to the existing road through the
    // province. Grazing animals defend themselves. A patrol is a full segment
    // either side of the nest, kept free of obstacles by the survey.
    public static IReadOnlyList<Den> Dens=>Wilds.Data;
    static class Wilds
    {
        public static readonly Den[] Data=[
            // One curious bee along the wheel rut, a quiet first burrow.
            new(Kind.Bumble,new(-42.5f,-3.3f),false,new(1.33f,-.21f)),
            new(Kind.Bumble,Observation.Nest(Kind.Bumble)),
            new(Kind.Moss,new(-59,5.25f),true),
            new(Kind.Bumble,new(-63,-14),false,new(.47f,1.73f)),
            new(Kind.Boar,new(-73,-6.5f)),
            new(Kind.Boar,Observation.Nest(Kind.Boar)),
            new(Kind.Moss,new(-76,14.4f),true),
            new(Kind.Bumble,new(-66,-35),false,new(.811f,.39f)),
            new(Kind.Bumble,new(-69,-41),true),
            new(Kind.Bumble,new(-78,-43)),
            new(Kind.Boar,new(-86,-27),false,new(2.07f,-.04f)),
            new(Kind.Bumble,new(-90,-28.3f)),
            new(Kind.Boar,new(-100,-18)),
            new(Kind.Bumble,new(-105,3),true),
            new(Kind.Boar,new(-96,12)),
            new(Kind.Boar,new(-95,18.3f)),
            new(Kind.Boar,new(-85,32),true,new(1.11f,1.13f)),
            new(Kind.Moss,new(-61,33)),
            new(Kind.Bumble,new(-54,24)),
            // A short central run to the mouth. The shelving courts and
            // the chambers between the pillars are the hunting grounds.
            new(Kind.Crab,new(4.5f,-39)),
            new(Kind.Heron,new(-18.69f,-45.51f),true),
            new(Kind.Crab,new(-27.6f,-62)),
            new(Kind.Crab,new(-33,-70),true,new(.59f,-1.47f)),
            new(Kind.Heron,new(-37,-75)),
            new(Kind.Otter,new(-14.6f,-61)),
            new(Kind.Crab,new(13,-52)),
            new(Kind.Crab,new(23,-55.2f)),
            new(Kind.Heron,new(26.4f,-72)),
            new(Kind.Crab,new(27.7f,-64)),
            new(Kind.Crab,Observation.Nest(Kind.Crab)),
            new(Kind.Crab,new(47.7f,-61.2f),true),
            new(Kind.Heron,new(54.683f,-63.64f)),
            new(Kind.Root,new(62,-51),true),
            new(Kind.Crab,new(52,-49)),
            new(Kind.Otter,new(43.2f,-23),false,new(.55f,1.11f)),
            // Reed beds, the old wheel, ponds below the long field.
            new(Kind.Heron,new(5.2f,40.5f)),
            new(Kind.Heron,Observation.Nest(Kind.Heron)),
            new(Kind.Bumble,new(-25,45),true),
            new(Kind.Otter,new(-26,56)),
            new(Kind.Heron,new(-23,66),true),
            new(Kind.Otter,new(-28,71),true),
            new(Kind.Otter,new(19.2f,57)),
            new(Kind.Heron,new(17,63)),
            new(Kind.Crab,new(8.7f,75.2f),true),
            new(Kind.Heron,new(31,53.9f),true,new(1.404f,.06f)),
            new(Kind.Crab,new(43.19f,53.8f)),
            new(Kind.Heron,new(54.82f,58.2f)),
            new(Kind.Otter,new(66,49),true),
            // Forest floor under the old trees, beyond the training road.
            new(Kind.Root,new(62,23.5f)),
            new(Kind.Moss,new(67.13f,24.4f)),
            new(Kind.Moss,new(74,41),true),
            new(Kind.Root,new(93,33.6f)),
            new(Kind.Root,new(114,25.9f),true),
            new(Kind.Boar,new(140,20.2f)),
            new(Kind.Moss,new(143.1f,19),true),
            new(Kind.Root,new(83.8f,-37)),
            new(Kind.Boar,new(72.5f,-22.3f),true),
            new(Kind.Moss,new(54,-30.6f)),
        ];
    }
}
