// Test doubles for the Unity settings used by the actual startup code.
using System;
namespace UnityEngine
{
    public enum SkinWeights { TwoBones, FourBones }
    public enum AnisotropicFiltering { Enable, ForceEnable }
    public enum ShadowQuality { Disable, All }
    public enum ShadowResolution { Low, High, VeryHigh }
    public enum ShadowProjection { StableFit }
    public enum KeyCode { F1,F2,F3 }
    public enum FindObjectsSortMode { None }
    public enum RuntimeInitializeLoadType { BeforeSceneLoad }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { }
    }
    public class DisallowMultipleComponent : Attribute { }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public class Display
    {
        public static Display main=new Display();
        public int systemWidth=2400, systemHeight=1080;
    }
    public static class PlayerPrefs
    {
        public static int saved=-1;
        public static int GetInt(string k,int d) => saved<0?d:saved;
        public static void SetInt(string k,int n)=>saved=n;
        public static void Save(){}
    }
    public static class Input { public static bool GetKeyDown(KeyCode k)=>false; }
    public static class QualitySettings
    {
        public static float lodBias,shadowDistance,streamingMipmapsMemoryBudget;
        public static int maximumLODLevel,streamingMipmapsMaxLevelReduction,globalTextureMipmapLimit,
            vSyncCount,shadowCascades,antiAliasing,pixelLightCount;
        public static bool realtimeReflectionProbes,softParticles,streamingMipmapsActive;
        public static SkinWeights skinWeights;
        public static AnisotropicFiltering anisotropicFiltering;
        public static ShadowQuality shadows;
        public static ShadowResolution shadowResolution;
        public static ShadowProjection shadowProjection;
    }
}
