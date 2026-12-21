using System.Collections.Generic;
using V=System.Numerics.Vector2;
namespace Catallaxy.World;
public static partial class Bellvale
{
    // Use properties for positions also referenced by static plan data.
    public static V Wreck=>new(54,58);
    public static V Lily=>new(-42,65);
    public static V Pontoon=>new(13,91.25f);
    public static V Crane=>new(16.093f,82.061f);
    public static V Paddle=>new(48.85f,62.844f);
    public static V Anemone=>new(-45.794f,65.667f);
    static partial class Plan
    {
        static void Marshworks(List<Pitch> all)
        {
            all.Add(new(Work.Derrick,Crane,new(1.256f,1.371f),-.114f));
            all.Add(new(Work.Drum,Paddle,new(4.024f,1.647f),-.207f));
            all.Add(new(Work.Tree,Anemone,new(1.238f,1.281f),.191f));
            all.Add(new(Work.Nets,new(9.02f,80.34f),new(1.753f,2.104f),.132f,1));
            all.Add(new(Work.Nets,new(10.24f,85.44f),new(1.095f,.741f),.182f));
            all.Add(new(Work.Nets,new(-6.472f,36.191f),new(1.218f,.811f),-.534f));
            all.Add(new(Work.Nets,new(27.994f,50.299f),new(1.242f,.732f),.469f));
            all.Add(new(Work.Nets,new(-17.593f,65.234f),new(1.17f,.836f),.377f));
            all.Add(new(Work.Nets,new(56.282f,65.993f),new(1.334f,.924f),-.831f,2));
        }
    }
}
