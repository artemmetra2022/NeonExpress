using System;
using UnityEngine;
namespace NeonExpress {
    // This preference is independent of visuals/MSAA and physics. The panel reading is NOT a frame measurement.
    public static class FrameRatePolicy {
        public const int Default=60;
        internal const string Setting="nx.presentRate.v1";
        public static int Target {get;private set;}=Default;
        public static int Normalize(int n)=>n==30||n==60||n==120?n:Default;
        public static int Next(int n)=>Normalize(n)==30?60:Normalize(n)==60?120:30;
        public static double Hertz(uint numerator,uint denominator)=>numerator==0||denominator==0?0:(double)numerator/denominator;
        public static double ReadPanelHz(){
            RefreshRate r=Screen.currentResolution.refreshRateRatio;
            return Hertz(r.numerator,r.denominator);
        }
        // Unity's Android Frame Pacing (Swappy) submits a compatible display/cadence request for
        // this target; don't clamp it to a boot-time 60Hz reading before Android can switch.
        // The Android driver, thermal policy and battery mode remain in control. No forced resolution,
        // Java plugin, unbounded render loop or physics time-step adjustment.
        static void Apply(){
#if UNITY_STANDALONE && !UNITY_EDITOR
            QualitySettings.vSyncCount=0; // otherwise a desktop VSync setting can mask targetFrameRate
#endif
            Application.targetFrameRate=Target;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Restore(){Target=Normalize(PlayerPrefs.GetInt(Setting,Default));Apply();}
        public static void Reapply(){Apply();}
        public static void Set(int n){
            Target=Normalize(n);PlayerPrefs.SetInt(Setting,Target);PlayerPrefs.Save();Apply();
        }
    }
}
