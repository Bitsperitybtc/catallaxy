using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Runs on the GLBs loaded through the game, including the rig, hand sockets,
// clip selection and transitions. This is separate from the combat tests.
internal sealed partial class Body
{
    internal void SampleMotions()
    {
        var battle=new Battle();
        var u=new Unit(1,kind,1,default,Loadout.Template(0)){Face=V.UnitY};
        int t=1000,frames=0;
        var seen=new HashSet<string>();
        Vector3 Bone(int i)=>rig.ToGlobal(rig.GetBoneGlobalPose(i).Origin);
        int right=rig.FindBone("FootR"),left=rig.FindBone("FootL");
        void Require(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException($"{kind} {clip} @ {t} · {reason}");
        }
        void Frame(string? expect=null,string request="",int contact=0)
        {
            Pose(u,t,gesture:request,gestureTick:contact);
            seen.Add(clip);frames++;
            if(expect!=null)Require(clip==expect,"Erwartet "+expect);
            Require(Grip.IsFinite() && Tip.IsFinite() && Hand.IsFinite(),"Hand oder Waffe ungültig");
            for(int i=0;i<rig.GetBoneCount();i++)
            {
                var joint=rig.GetBonePose(i);
                Require(joint.IsFinite() && joint.Basis.Determinant()>.001f,"Knochen "+rig.GetBoneName(i));
            }
        }
        double Sweep(Slot slot,string? want=null,ActionStep phase=ActionStep.First,bool rush=false,int charge=0,bool self=false)
        {
            u.Action=default;
            for(int k=0;k<8;k++){++t;Frame("Idle");}
            var skill=battle.Description(u,slot,phase);
            if(rush)skill=skill with {Impact=skill.Impact-4,Duration=skill.Duration-4};
            int start=++t;
            u.Action=new() {Start=start,Step=phase,Slot=slot,Direction=u.Face,Charge=rush?100:charge,Target=self?u.Id:-1,
                Impact=start+skill.Impact,End=start+skill.Duration};
            var startHand=Grip;var startTool=Tip;var startArm=Hand;
            float span=0;
            for(t=start;t<start+skill.Duration;t++)
            {
                Frame(want);
                if((kind==Kind.Nyra || kind==Kind.Thessa && Release(clip)>0) && skill.Impact>0 && t==u.Action.Impact)
                    Require(Math.Abs(player.CurrentAnimationPosition*60-(kind==Kind.Thessa?Release(clip):Contact(clip)))<=.25,
                        $"{skill.Name} · Klinge bei {player.CurrentAnimationPosition*60:0.00} statt {(kind==Kind.Thessa?Release(clip):Contact(clip))}");
                else if(kind!=Kind.Thessa && (slot is Slot.Basic or Slot.D or Slot.F || kind is Kind.Iven or Kind.Sera || kind==Kind.Kael && want is "Rush" or "Reply" or "Verdict") && t==u.Action.Impact)
                    Require(Math.Abs(player.CurrentAnimationPosition*60-skill.Impact)
                        <=.25,
                        $"{skill.Name} · Kontakt bei {player.CurrentAnimationPosition*60:0.00} statt {skill.Impact}");
                span=Math.Max(span,Math.Max(Math.Max(Grip.DistanceTo(startHand),Tip.DistanceTo(startTool)),Hand.DistanceTo(startArm)));
            }
            Require(span>.06f,$"{skill.Name} bleibt stehen");
            return span;
        }
        Require(right>=0 && left>=0,"Fuß fehlt");
        Frame("Idle");
        float slide=0,minFoot=10,maxFoot=-10;
        int contacts=0;
        for(int i=0;i<73;i++)
        {
            var a=Bone(right);var b=Bone(left);
            u.At+=V.UnitY*(2.32f/24);
            t++;Frame("Run");
            if(i<=13)continue;
            float Age(bool l)=>(gait+(l?.5f:0))%1;
            foreach(var (foot,prev,phase) in new[]{(left,b,Age(true)),(right,a,Age(false))})
            {
                if(phase<.052f || phase>.354f)continue;
                var position=Bone(foot);
                var delta=position-prev;
                slide=Math.Max(slide,new Vector2(delta.X,delta.Z).Length());
                minFoot=Math.Min(minFoot,position.Y);maxFoot=Math.Max(maxFoot,position.Y);contacts++;
            }
        }
        GD.Print($"STANCE {kind} steps={contacts} driftMm={slide*1000:0.00} ankleMm={minFoot*1000:0.0}..{maxFoot*1000:0.0}");
        Require(contacts>=30 && slide<.001f && maxFoot-minFoot<.001f && minFoot>.12f && maxFoot<.18f,"Laufkontakt");
        ++t;Frame("BrakeR");
        for(int i=0;i<16;i++){t++;Frame();}
        for(int i=0;i<12;i++)
        {
            u.At+=V.UnitY*(2.32f/24);t++;Frame("Run");
        }
        ++t;Frame("BrakeL");
        for(int i=0;i<16;i++){t++;Frame();}
        // Real speed does not generally land on exact baked frames.
        foreach(bool vary in new[]{false,true})
        {
            float drift=0;
            int samples=0;
            for(int i=0;i<240;i++)
            {
                float old=gait;
                var a=Bone(right);var b=Bone(left);
                float pace=u.Kit!.Speed*(vary?.88f+.44f*MathF.Sin(i*.115f):1);
                u.At+=V.UnitY*(pace/60);++t;Frame("Run");
                if(i<=13)continue;
                foreach(var (foot,prev,offset) in new[]{(left,b,.5f),(right,a,0f)})
                {
                    float from=(old+offset)%1,to=(gait+offset)%1;
                    if(to<from || from<.007f || to>.367f)continue;
                    var delta=Bone(foot)-prev;
                    drift=Math.Max(drift,delta.Length());samples++;
                }
            }
            GD.Print($"STRIDE {kind} varied={vary} measurements={samples} maxMm={drift*1000:0.000}");
            Require(samples>=110 && drift<.006f,"Schrittlänge bei wechselndem Tempo");
            for(int i=0;i<16;i++){++t;Frame();}
        }
        // Plant against the same physical speed as in the battle. Liora's
        // arms stay fully drawn through a full cycle in every direction.
        if(kind==Kind.Liora)
        {
            int stringHand=rig.FindBone("HandR");
            foreach(var dir in new[]{V.UnitY,-V.UnitY,V.UnitX,-V.UnitX,V.Normalize(new V(.53f,-1)),V.Normalize(new V(-1,.74f))})
            {
                u.DrawFrom=t;u.Gauge=100;
                for(int k=0;k<14;k++){++t;Frame("Draw");}
                var aim=Hand-Bone(stringHand);
                var arc=Tip-Grip;
                Require(Nock.DistanceTo(Bone(stringHand))<.035f && PointOfArrow.DistanceTo(Grip)>.19f,"Pfeil sitzt an der Sehne");
                float drift=0,bow=0;
                int count=0;
                for(int k=0;k<164;k++)
                {
                    float old=gait;
                    var a=Bone(right);var b=Bone(left);
                    u.At+=dir*(u.Pace(t)/60);++t;Frame("Draw");
                    if(k<12)continue;
                    bow=Math.Max(bow,Math.Max((Hand-Bone(stringHand)).DistanceTo(aim),(Tip-Grip).DistanceTo(arc)));
                    foreach(var (foot,prev,offset) in new[]{(left,b,.5f),(right,a,0f)})
                    {
                        float from=(old+offset)%1,to=(gait+offset)%1;
                        if(Math.Min(from,to)<.024f || Math.Max(from,to)>.36f)continue;
                        drift=Math.Max(drift,Bone(foot).DistanceTo(prev));count++;
                    }
                }
                GD.Print($"HYBRID {kind} along={dir} back={reverseStride} measurements={count} slipMm={drift*1000:0.000} handsMm={bow*1000:0.000}");
                Require(count>=77 && drift<.006f && bow<.001f,"Gang mit gespannter Sehne");
                foreach(int fire in new[]{1,7,12,15})
                {
                    u.DrawFrom=t;u.Gauge=100;
                    for(int k=0;k<9;k++){t++;Frame("Draw");}
                    var start=u.At;var front=Grip-Nock;
                    int firstTick=t+1;
                    u.Action=new() {Start=firstTick,Slot=Slot.E,Direction=dir,Origin=start,To=start+dir*4.42f,
                        Impact=firstTick+13,End=firstTick+16};
                    float peak=0,gap=0;
                    for(int k=0;k<16;k++)
                    {
                        t++;
                        u.At=start+dir*(4.42f*Mathf.SmoothStep(0,13,k));
                        if(k==fire){u.DrawFrom=0;u.Action.Step=ActionStep.Airshot;}
                        Frame(k<fire?"Draw":"Q");
                        if(k<fire)gap=Math.Max(gap,(Grip-Nock).DistanceTo(front));
                        else Require(Math.Abs(ClipTime-(6+k-fire))<.01,"Luftschuss löst genau einmal");
                        peak=Math.Max(peak,Math.Min(Bone(right).Y,Bone(left).Y));
                    }
                    Require(peak>.54f && gap<.001f,$"Absprung und Griff {peak:0.00}m {gap*1000:0.00}mm");
                    u.Action=default;
                }
                u.DrawFrom=0;
                for(int k=0;k<15;k++){t++;Frame();}
            }
        }
        double first=Sweep(Slot.Basic,kind==Kind.Kael?"Nick":"Basic");
        if(kind==Kind.Thessa)u.Swing=1;
        double back=Sweep(Slot.Basic,kind==Kind.Kael?"Rake":"Reverse",ActionStep.Second);
        Sweep(Slot.Dodge,"Dash");
        if(Catalog.Sheeted(kind))
        {
            // Every active art, one key at a time.
            var full=Sheet.Veteran(kind);
            for(int i=0;i<Sheet.Count(full);i++)
            {
                var art=(Art)i;
                if(Sheet.Of(kind).Arts[i].Passive)continue;
                u.Build=full.With(art,10).Put(Slot.Q,art);
                Sweep(Slot.Q,Clipped(kind,art));
                if(kind==Kind.Thessa)
                {
                    if(art==Art.Ember)Sweep(Slot.Q,"Lance",charge:100);
                    if(art==Art.Flood)Sweep(Slot.Q,"Jet",charge:100);
                    if(art==Art.Rock){Sweep(Slot.Q,"Gird",charge:100);Sweep(Slot.Q,"Sunder",ActionStep.Follow);}
                    if(art==Art.Orbs)Sweep(Slot.Q,"Drink",self:true);
                    if(!(art is Art.Ember or Art.Flood or Art.Rock or Art.Orbs or Art.Bulwark or Art.Blaze))continue;
                    u.Action=default;u.Holding=Slot.Q;u.DrawFrom=t+1;
                    for(int k=0;k<130;k++){t++;Frame(Gathered(kind,art));}
                    u.Holding=Slot.None;u.DrawFrom=0;
                }
                if(kind!=Kind.Nyra)continue;
                if(art is Art.Cut or Art.Shade)
                {
                    Sweep(Slot.Q,art==Art.Cut?"Arc":"Mirror",charge:30);
                    u.Action=default;u.Holding=Slot.Q;u.DrawFrom=t+1;
                    for(int k=0;k<90;k++){t++;Frame(Gathered(kind,art));}
                    u.Holding=Slot.None;u.DrawFrom=0;
                }
                if(art==Art.Cut)Sweep(Slot.Q,"Recall",ActionStep.Follow);
                if(art==Art.Shade)Sweep(Slot.Q,"Swap",ActionStep.Follow);
                if(art==Art.Parry)Sweep(Slot.Q,"Riposte",ActionStep.Counter);
                if(art!=Art.Hook)continue;
                Sweep(Slot.Q,"Zip",ActionStep.Swat);Sweep(Slot.Q,"Fetch",ActionStep.Lunge);Sweep(Slot.Q,"Sling",ActionStep.Retreat);
            }
        }
        else for(int i=0;i<3;i++)
        {
            u.Build=Loadout.Template(i);
            foreach(var slot in new[]{Slot.Q,Slot.W,Slot.E,Slot.R})Sweep(slot);
            Sweep(Slot.D,"Art"+u.Build.First);
            Sweep(Slot.F,"Art"+u.Build.Second);
        }
        if(kind==Kind.Kael)
        {
            Sweep(Slot.Q,"Reverse",ActionStep.Second);
            Sweep(Slot.Q,"Lift",ActionStep.Third);
            Sweep(Slot.Q,"Thrust",ActionStep.Follow);
            Sweep(Slot.E,"Reel",ActionStep.Follow);
            Sweep(Slot.Q,"Rush",ActionStep.First,true);
            Sweep(Slot.W,"Counter",ActionStep.Counter);
            Sweep(Slot.W,"Reply",ActionStep.Follow);
            Sweep(Slot.R,"Verdict",ActionStep.Follow);
            u.Build=Loadout.Template(1);Sweep(Slot.D,"Return",ActionStep.Follow);
            u.Build=Loadout.Template(0);Sweep(Slot.F,"Reply",ActionStep.Follow);
            float worst=0,height=0,baseHeight=0,impactHeight=0;
            foreach(var face in new[]{V.UnitY,-V.UnitY,V.UnitX,-V.UnitX})
            {
                u.Action=default;u.Face=face;
                for(int k=0;k<14;k++){++t;u.At+=face*.085f;Frame("Run");}
                baseHeight=Bone(rig.FindBone("Hips")).Y;
                u.Action=new(){Slot=Slot.R,Step=ActionStep.Follow,Start=t+1,Impact=t+27,End=t+48,Direction=face};
                for(int k=0;k<47;k++)
                {
                    ++t;Frame("Verdict");
                    if(k is >=12 and <=35)
                        worst=Math.Max(worst,Hand.DistanceTo(Grip-Tool.Basis.Y*.204f));
                    if(k==17)height=Math.Max(height,Bone(rig.FindBone("Hips")).Y-baseHeight);
                    if(k==26)impactHeight=Tip.Y;
                }
            }
            GD.Print($"SWORD_GRIP mm={1000*worst:0.000} rise={height:0.00} tip={impactHeight:0.00}");
            Require(worst<.025 && height>.54f && impactHeight<.64f,"Griff und Boden bei Urteil");
        }
        if(kind==Kind.Iven)
        {
            Sweep(Slot.Q,"Echo",ActionStep.Follow);
            Sweep(Slot.E,"Rewind",ActionStep.Follow);
            Sweep(Slot.R,"Collapse",ActionStep.Follow);
            u.Build=Loadout.Template(1);Sweep(Slot.R,"Tide");
            u.Build=Loadout.Template(2);Sweep(Slot.R,"Shelter");
            u.Build=Loadout.Template(0);
            float worst=0,height=0,baseHeight=0,impactHeight=0;
            int quartz=rig.FindBone("Northstar");
            Require(quartz>=0,"Astrolabium fehlt");
            foreach(var face in new[]{V.UnitY,-V.UnitY,V.UnitX,-V.UnitX})
            {
                u.Action=default;u.Face=face;
                for(int k=0;k<14;k++){++t;u.At+=face*.085f;Frame("Run");}
                baseHeight=Bone(rig.FindBone("Hips")).Y;
                u.Action=new(){Slot=Slot.R,Start=t+1,Impact=t+49,End=t+65,Direction=face};
                for(int k=0;k<64;k++)
                {
                    ++t;Frame("R");
                    worst=Math.Max(worst,Bone(quartz).DistanceTo(Quartz));
                    if(k==34)height=Math.Max(height,Bone(rig.FindBone("Hips")).Y-baseHeight);
                    if(k==48)impactHeight=Heel.Y;
                }
            }
            GD.Print($"LOOM_GRIP mm={1000*worst:0.000} rise={height:0.00} heel={impactHeight:0.00}");
            Require(worst<.006 && height>.83f && Math.Abs(impactHeight)<.138f,"Hebung, Drehpunkt oder Aufsetzen des Stabs");
        }
        if(kind==Kind.Sera)
        {
            u.Build=new(0,0,0,0,1);Sweep(Slot.R,"R");
            Sweep(Slot.E,"Recall",ActionStep.Follow);
            int[] wrists=[rig.FindBone("HandR"),rig.FindBone("HandL")];
            int[] tongues=[rig.FindBone("TongueR0"),rig.FindBone("TongueR1"),rig.FindBone("TongueL0"),rig.FindBone("TongueL1")];
            foreach(int id in tongues)Require(id>=0,"Klöppel fehlt");
            float worst=0,height=0,baseHeight=0,descent=0,spread=0,angle=0;
            int beats=0;
            foreach(var face in new[]{V.UnitY,-V.UnitY,V.UnitX,-V.UnitX})
            foreach(int plan in new[]{0,1,2})
            {
                u.Action=default;u.Face=face;u.Build=Loadout.Template(plan);
                for(int k=0;k<14;k++){++t;u.At+=face*.085f;Frame("Run");}
                baseHeight=Bone(rig.FindBone("Hips")).Y;
                u.Action=new(){Slot=Slot.R,Start=t+1,Impact=t+(plan==0?64:37),End=t+143,Direction=face};
                float before=0;
                for(int k=0;k<142;k++)
                {
                    ++t;
                    if(plan==2)u.At+=face*.071f;
                    Frame(plan==0?"Dawn":plan==1?"Silence":"Pilgrim");
                    for(int i=0;i<2;++i)worst=Math.Max(worst,Baton(i).Origin.DistanceTo(Bone(wrists[i])));
                    for(int i=0;i<4;i++)angle=Math.Max(angle,rig.GetBonePoseRotation(tongues[i]).GetAngle());
                    float h=Bone(rig.FindBone("Hips")).Y;
                    if(plan==0)
                    {
                        height=Math.Max(height,h-baseHeight);spread=Math.Max(spread,Chime(0).DistanceTo(Chime(2)));
                        if(k==48)before=h;
                        if(k==63)descent=Math.Max(descent,before-h);
                    }
                    if(Battle.NextPulse(u,t)!=t)continue;
                    Require(Math.Abs(player.CurrentAnimationPosition*60-k)<.26,"Geste außerhalb des Schlags");
                    beats++;
                }
            }
            GD.Print($"CANTOR_GRIP mm={1000*worst:0.000} rise={height:0.00} down={descent:0.00} spread={spread:0.00} tongue={angle:0.00} beats={beats}");
            Require(worst<.006 && height>.83 && descent>.49 && spread>3 && angle>.32 && beats==32,
                "Hände, Höhe, Abschlag und Glocken beim Chor");
        }
        if(kind==Kind.Nyra)
        {
            Sweep(Slot.Basic,"Critical",ActionStep.Third);
            Sweep(Slot.Basic,"Pounce",ActionStep.Lunge);
        }
        u.Action=default;
        if(kind==Kind.Liora){u.DrawFrom=++t;u.Gauge=95;Frame("Draw");u.DrawFrom=0;}
        foreach(var name in new[]{"Work0","Work1","Work2","Sit","Wave","Pose","Point"})
            for(int k=0;k<=60;k++){++t;Frame(name,name,k);}
        // The entire bar, its loop boundary, and a second downbeat.
        int wrist=rig.FindBone("HandL");
        Vector3 l0=default,r0=default,h0=default;
        float lift=0,driftSong=0,seam=0;
        for(int k=0;k<=Realm.Bar+14;k++)
        {
            ++t;Frame("Song","Song",k);
            if(k<14)continue;
            var l=Bone(left);var r=Bone(right);var h=Bone(wrist);
            if(k==14){l0=l;r0=r;h0=h;}
            lift=Math.Max(lift,h.DistanceTo(h0));
            driftSong=Math.Max(driftSong,Math.Max(l.DistanceTo(l0),r.DistanceTo(r0)));
            if(k==Realm.Bar+14)seam=h.DistanceTo(h0);
        }
        GD.Print($"BAR {kind} gesture={lift:0.000}m driftMm={driftSong*1000:0.00} loopMm={seam*1000:0.00}");
        Require(lift>.06f && driftSong<.002f && seam<.001f,"Handbewegung, Füße oder Taktanschluss beim Singen");
        u.LastHit=++t;Frame("Flinch");
        u.Stunned=t+30;t++;Frame("Hurt");
        Interrupt(++t);Frame("Break");
        t=u.Stunned;Frame("Idle");
        u.Hp=0;u.LostAt=++t;
        for(int i=0;i<=42;i++){++t;Frame("Fall");}
        GD.Print($"MOTION_OK {kind} clips={seen.Count} bones={rig.GetBoneCount()} samples={frames} "
            +$"reach={first:0.00}/{back:0.00} {string.Join(" ",seen)}");
    }
}
