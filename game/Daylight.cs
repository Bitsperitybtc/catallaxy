#nullable enable
using Godot;

namespace Catallaxy;

// Sky, haze, contact shadows and tone of one scene, shared by the world and
// the practice yard.
sealed class Daylight
{
    internal readonly Godot.Environment Air;
    internal readonly ShaderMaterial Heaven=new();
    readonly Forest forest;
    internal Daylight(Node3D root,Forest growth)
    {
        forest=growth;
        Heaven.Shader=ResourceLoader.Load<Shader>("res://Play/heaven.gdshader");
        Air=new Godot.Environment{
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("cbd8ff"),AmbientLightEnergy=.54f,
            AdjustmentEnabled=true,AdjustmentSaturation=1.05f,AdjustmentContrast=1.12f,
            Sky=new Sky{SkyMaterial=Heaven,RadianceSize=Sky.RadianceSizeEnum.Size32},BackgroundMode=Godot.Environment.BGMode.Sky,
            TonemapMode=Godot.Environment.ToneMapper.Agx,TonemapExposure=1.25f,
            FogEnabled=true,FogMode=Godot.Environment.FogModeEnum.Depth,FogDensity=.8f,FogDepthCurve=1.15f,FogSkyAffect=0,FogLightEnergy=1,
            SsaoRadius=1.6f,SsaoIntensity=3,
            GlowIntensity=.5f,GlowBloom=.06f,GlowBlendMode=Godot.Environment.GlowBlendModeEnum.Softlight
        };
        root.AddChild(new WorldEnvironment{Environment=Air});
    }
    // Haze starts behind the fight, whatever the distance of the eye.
    internal void Haze(float eye,Color tone,float darkness)
    {
        Air.FogDepthBegin=eye+12;Air.FogDepthEnd=eye+105;Air.FogLightColor=tone;
        Heaven.SetShaderParameter("haze",tone);Heaven.SetShaderParameter("darkness",darkness);
    }
    internal void Detail(int quality)
    {
        Air.SsaoEnabled=quality>0;Air.SsilEnabled=quality>1;Air.GlowEnabled=quality>0;
        forest.Detail(quality);
    }
}
