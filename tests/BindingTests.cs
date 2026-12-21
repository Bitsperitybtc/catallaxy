#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void BindingTests()
    {
        int start=checks;
        var hero=Catalog.Get(Kind.Kael);
        var build=Loadout.Template(0);
        foreach(var profile in Enum.GetValues<Profile>())
        foreach(var layout in Enum.GetValues<Layout>())
        {
            var map=new Keymap(profile,layout);
            var pad=new Controls(map);
            var copy=map.Keys.ToDictionary();
            var guard=map.Keys[Button.W];
            var book=map.Keys[Button.Book];
            foreach(string reserved in new[]{"","Shift","Escape","Enter","KpEnter","None","Unknown","MouseWheelUp","MouseWheelLeft","MouseXbutton3","0","A/B","F\n"})
                Test(!map.TrySet(Button.W,new(reserved),out _) && map.Keys[Button.W]==guard,"non-actionable key");
            for(int i=1;i<=9;i++)
            {
                string key="F"+i;
                Test(map.TrainingKey(key,false,false),"default shortcut "+i);
                Test(map.TrySet(Button.W,new(key),out _) && !map.TrainingKey(key,false,false) &&
                    map.TrainingKey(key,false,true) && !map.TrainingKey(key,true,false) &&
                    map.Shortcut(key)=="Strg+"+key,"custom shortcut "+i);
                var press=pad.Down(new(key),V.One,i,hero,build);
                var cmd=pad.Next(default,-V.One);
                pad.Up(key,V.One,i+1);
                Test(press.Button==Button.W && cmd.Cast==Slot.W && cmd.Number==i,"guard over default");
            }
            Test(!map.TrainingKey("F10",false,false) && !map.TrainingKey("Q",false,false),"no generic shortcuts");
            Test(map.Restore(copy) && map.Keys[Button.W]==guard,"recover presets");
            foreach(var b in Enum.GetValues<Button>())
            {
                bool optional=b is >=Button.Service1 and <=Button.Service3;
                bool allowed=copy.ContainsKey(b) || optional;
                Test(map.TrySet(b,new("F11"),out _)==allowed,"assigned "+b);
                if(allowed)
                {
                    Test(map.Find(new("F11"))==b && new Keymap(profile,layout).Restore(map.Keys),"stored "+b);
                    Test(map.Unbind(b)==optional,"only extra world keys are optional");
                    if(optional)Test(map.Find(new("F11"))==Button.None,"remove quick key");
                    Test(map.Restore(copy),"normal map");
                }
            }
            // Restore a legal direct exchange, even when both positions were occupied.
            var swapped=new Dictionary<Button,Binding>(copy){[Button.W]=book,[Button.Book]=guard};
            Test(map.Restore(swapped) && map.Find(guard)==Button.Book && map.Find(book)==Button.W,"exchange");
            bool Preserved()=>map.Keys.Count==swapped.Count && swapped.All(pair=>map.Keys[pair.Key]==pair.Value);
            Test(!map.Restore(null) && Preserved(),"empty file");
            foreach(var pair in new Dictionary<Button,Binding>{
                [Button.Use]=book,[Button.Guide]=new("KpEnter"),[Button.Travel]=default,
                [(Button)213]=new("Z"),[Button.None]=new("Y"),[Button.Map]=new("Unsupported")})
                Test(!map.Restore(new Dictionary<Button,Binding>{{pair.Key,pair.Value}},k=>k!="Unsupported") &&
                    Preserved(),"atomic failure "+pair.Key);
            if(layout==Layout.Reference)
                Test(!map.Restore(new Dictionary<Button,Binding>{{Button.D,new("F1")}}),"reference techniques");
            Test(map.Restore(copy),"default");
            pad.Down(guard,V.One,50,hero,build);
            pad.Clear();pad.ReleaseMissing(s=>true);
            Test(pad.Down(guard,V.One,51,hero,build)==default,"still physically held");
            pad.ReleaseMissing(s=>false);
            Test(pad.Down(guard,V.One,52,hero,build).Started,"released outside window");
            pad.Up(guard.Code,V.One,53);
            int n=pad.Sequence;
            Test(pad.Next(default,V.Zero).Cast==Slot.W,"new press works");
            pad.Open(Layer.Menu);
            Test(map.Restore(copy) && pad.Panel==Layer.Menu && pad.Sequence==n+1,"reset keeps sequence");
            pad.Open(Layer.Game);
            Test(pad.Next(default,V.Zero).Number==n+2,"next accepted");
        }
        Console.WriteLine($"BINDINGS_OK checks={checks-start} profiles=2 layouts=3");
    }
}
