using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void FootfallChecks()
    {
        int initial=checks;
        var walk=new Footfall();
        int frames=0;
        foreach(int hz in new[]{60,75,90,120,143,144,165,240})
        {
            V stride=new(.085f,-.054f);
            V start=new(6,7);
            walk.Place(start);
            int tick=0;
            V last=start;
            float worst=0;
            for(int i=1;i<=hz*4;i++)
            {
                double position=i*60.0/hz;
                while(tick<position)
                {
                    tick++;
                    walk.Advance(start+tick*stride,stride,true);
                }
                V point=walk.Between((float)(position-tick+1));
                worst=Math.Max(worst,V.Distance(point-last,stride*(60f/hz)));
                frames++;
                last=point;
            }
            Test(worst<.00001f,$"camera-independent visual stride {hz}Hz {worst}");
        }
        foreach(var direction in new[]{V.UnitX,V.UnitY,-V.UnitX,-V.UnitY})
        {
            V stride=direction*.106f;
            walk.Place(default);
            float min=1;
            for(int n=1;n<80;n++)
            {
                int offset=(n%14) switch { 2=>1,3=>-2,4=>-2,5=>1,8=>3,9=>-1,_=>0 };
                V at=(n+offset)*stride;
                walk.Advance(at,stride,true);
                min=Math.Min(min,V.Dot(walk.Current-walk.Previous,direction));
            }
            Test(min>=.066f,"ordinary correction must not reverse the walk");
            V stop=stride*80;
            walk.Advance(stop,default,true);
            Test(walk.Current==stop && walk.Between(2)==stop,"stop at true end");
            walk.Advance(Lake.Landing,default,true);
            Test(walk.Between(.5f)==Lake.Landing,"no interpolation across portals");
            walk.Advance(Lake.Landing+stride,stride,false);
            Test(walk.Between(-1)==Lake.Landing+stride,"scene cut forgets previous placement");
        }
        Console.WriteLine($"FOOTFALL_OK rates=8 frames={frames} checks={checks-initial}");
    }
}
