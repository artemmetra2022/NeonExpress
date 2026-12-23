using UnityEngine;
namespace NeonExpress {
    public static class VisualProfile {
        public static bool Ultra{get;private set;}=true;
        static readonly int Flag=Shader.PropertyToID("_NXUltra");
        const string Pref="nx.graphics.v3";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void SetInitial(){Ultra=PlayerPrefs.GetInt(Pref,1)!=0;}
        public static void Toggle(){Ultra=!Ultra;PlayerPrefs.SetInt(Pref,Ultra?1:0);PlayerPrefs.Save();Apply();}
        public static void Apply(){
            Shader.SetGlobalFloat(Flag,Ultra?1:0);
            QualitySettings.antiAliasing=Ultra?4:2;
            QualitySettings.anisotropicFiltering=Ultra?AnisotropicFiltering.ForceEnable:AnisotropicFiltering.Enable;
            QualitySettings.globalTextureMipmapLimit=Ultra?0:1;
            var cam=Camera.main;if(!cam)cam=Object.FindFirstObjectByType<Camera>();
            if(cam){cam.allowMSAA=true;cam.farClipPlane=Ultra?270:145;}
            // SceneStyle commits the same theme to both procedural shading and the
            // single realtime key, including the effective Ultra-only shadow preference.
            SceneStyle.Apply(SceneStyle.Theme);
        }
    }

}
