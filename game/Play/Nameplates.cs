using Catallaxy.World;
using Godot;
using System.Collections.Generic;
using static System.MathF;

namespace Catallaxy.Play;
internal partial class Overlay
{
    readonly List<Rect2> tagPlaces=new(15),silhouettes=new(8);

    // Keep the hero's own bar directly above them. For the other bars,
    // find the nearest gap in each row, keeping the bar on screen.
    Vector2 PlaceTag(Vector2 point,Unit u,float w,Feat title,bool status)
    {
        float half=Max(w/2+14,Min(152,Length(u.Name,15))/2+5);
        if(status)half=Max(half,61);
        if(title!=Feat.None)half=Max(half,81);
        int top=title==Feat.None?31:49,bottom=status?27:9;
        var size=new Vector2(half*2,top+bottom);
        float left=6,right=1434-size.X;
        var start=new Vector2(Mathf.Clamp(point.X-half,left,right),Mathf.Clamp(point.Y-top,4,806-size.Y));
        var best=start;
        // A bar belonging to someone standing in front of the player
        // mustn't move across the player's hands or cover the timing cue.
        var hero=Point(Game.Shown(Me));
        float h=Game.Zoom*(Me.Action.Slot==Slot.R?3.91f:2.83f);
        var body=new Rect2(hero.X-Game.Zoom*.76f,hero.Y-h,Game.Zoom*1.52f,h+Game.Zoom*.56f);
        if(u==Me)silhouettes.Add(body);
        else if((u.Player || u.Id==Game.Focus) && silhouettes.Count<8)
        {
            var foot=Point(Game.Shown(u));
            float peak=Game.Zoom*(u.Action.Slot==Slot.R?3.53f:2.44f);
            silhouettes.Add(new(foot.X-Game.Zoom*.62f,foot.Y-peak,Game.Zoom*1.24f,peak));
        }
        float cost=float.PositiveInfinity;
        for(int row=0;row<8;row++)
        {
            float dy=row switch {0=>0,1=>-16,2=>-42,3=>-62,4=>-106,5=>-164,6=>42,_=>102};
            if(start.Y+dy<4 || start.Y+dy>806-size.Y || dy*dy>=cost)continue;
            for(int j=0;j<2;j++)
            {
                var place=new Rect2(start+Vector2.Down*dy,size);
                // Each collision pushes us past an entire occupied rectangle.
                // Restart the scan so the new position is never used unchecked.
                for(int i=0;i<tagPlaces.Count+(u==Me?0:1);i++)
                {
                    var obstacle=i==tagPlaces.Count?body:tagPlaces[i];
                    if(!place.Intersects(obstacle))continue;
                    float x=j==0?obstacle.End.X+2:obstacle.Position.X-size.X-2;
                    place.Position=new(x,place.Position.Y);
                    i=-1;
                }
                if(place.Position.X<left || place.Position.X>right)continue;
                float score=place.Position.DistanceSquaredTo(start)+(dy>0?4624:0);
                if(score>=cost)continue;
                best=place.Position;
                cost=score;
                if(cost==0)break;
            }
        }
        tagPlaces.Add(new(best,size));
        return best+new Vector2(half,top);
    }
}
