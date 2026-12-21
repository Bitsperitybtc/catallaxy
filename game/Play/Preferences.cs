using Godot;
namespace Catallaxy.Play;

internal sealed partial class Preferences
{
    internal static string Folder=>ProjectSettings.GlobalizePath("user://");
    internal static Preferences Load(string? slot=null)
    {
        if(Options.Has("--stride-check") || Options.Has("--tech-check") || Options.Has("--drill-check") || Options.Has("--ui-test") ||
            Options.Has("--proof") || Options.Has("--reel") || Options.Has("--imprint") ||
            Options.Has("--menu-gallery") || Options.Has("--ui-scale-check"))return new();
        return LoadAt(Folder,slot??Options.Value("--profile","Profil"),Playfield.ValidKey,Playfield.Keycap,
            !Options.Has("--series") && !Options.Has("--menu-check"));
    }
}
