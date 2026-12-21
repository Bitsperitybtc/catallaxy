#nullable enable
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Map coordinates are in the same 1440 × 810 design space as the cursor.
// Underground rooms and the fortress have their own drawings and inverse.
public readonly record struct Chart(V World,V Paper,V Scale)
{
    public static readonly Chart LakeMap=new(Lake.At(0,-6),new V(626,416),new V(2.84f));
    public static readonly Chart Vale=new(new V(-140,-116),new V(149,146),new V(2.4f));
    public static readonly Chart City=new(new V(-40,-45),Vale.Paper,new V(6));
    public V Plot(V x)=>Paper+(x-World)*Scale;
    public V Read(V point)=>World+(point-Paper)/Scale;
    public static Chart Map(V hero,WarMode mode)=>hero.Y switch {
        <-180=>LakeMap,
        <120=>new(default,new(222,357),new(.854f,3.47f)),
        <300=>new(new(-7.5f,190),new(720,394),new(13.71f,11.02f)),
        _ when mode==WarMode.Duel=>new(War.Center,new(720,390),new(19.2f,17.2f)),
        _ when mode==WarMode.Bridge=>new(War.Center,new(720,390),new(18.8f,16.3f)),
        _=>new(hero.Y>462?new(0,540):War.Center,new(720,390),new(5.43f,3.71f))
    };
    public static bool SamePage(V p,V q)=>Lake.Below(p)?Lake.Below(q):p.Y<120?Lake.Surface(q):p.Y<300?q.Y is >120 and <300:p.Y<462?q.Y is >300 and <462:q.Y>462;
    public bool OnPaper(V pointer)=>this==LakeMap?pointer is {X:>303 and <951,Y:>134 and <689}:this==Vale || this==City?pointer is {X:>149 and <917,Y:>146 and <683.6f}:pointer is {X:>179 and <1262,Y:>209 and <576};
    public bool Valid(V pointer,V hero,Province? province)
    {
        if(!OnPaper(pointer))return false;
        var target=Read(pointer);
        return SamePage(hero,target) && (province?.CanStand(target)??Province.Open(target));
    }
}
