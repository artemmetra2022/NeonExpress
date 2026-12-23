using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
namespace NeonExpress {
    // Pure policy, shared by runtime and replay/numerical checks. Directions are
    // surface-to-key (not light forward), in real world coordinates.
    public static class RealtimeShadowPolicy {
        public struct Plan {
            public bool Active;
            public int Resolution,Cascades;
            public float Distance,Split;
        }
        public const int MobileResolution=1024, DesktopResolution=2048;
        public const float MobileDistance=48f, DesktopDistance=64f, DesktopSplit=.34f;
        public const float Bias=.055f, NormalBias=.22f, NearPlane=.15f;
        public static Plan Choose(bool ultra,bool wanted,bool supported,bool directSampling){
            bool active=ultra&&wanted&&supported;
            return new Plan{Active=active,Resolution=directSampling?MobileResolution:DesktopResolution,
                Cascades=active&&!directSampling?2:0,
                Distance=directSampling?MobileDistance:DesktopDistance,Split=DesktopSplit};
        }
        public static Vector3 Direction(RouteTheme theme){
            switch(theme){
                case RouteTheme.Night:return new Vector3(-.63f,.69f,-.35f).normalized;
                case RouteTheme.Snow:return new Vector3(-.47f,.72f,-.38f).normalized;
                case RouteTheme.Canyon:return new Vector3(.63f,.66f,-.41f).normalized;
                default:return new Vector3(-.64f,.52f,.56f).normalized;
            }
        }
        public static float Strength(RouteTheme theme){
            switch(theme){case RouteTheme.Night:return .55f;case RouteTheme.Snow:return .72f;case RouteTheme.Canyon:return .80f;default:return .78f;}
        }
    }
    public static class RealtimeShadowRig {
        public const string Preference="nx.realtimeShadows.v1";
        public static bool Wanted{get;private set;}=true;
        public static bool Active{get;private set;}
        static readonly int Flag=Shader.PropertyToID("_NXRealShadows"),DirectionID=Shader.PropertyToID("_NXKeyDir"),DirectTexel=Shader.PropertyToID("_NXDirectShadowTexelSize");
        static Light key;
        static int sceneHandle=int.MinValue;
        // Do not touch the user's colour, emission, ambient or procedural sky lighting.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){
            Wanted=PlayerPrefs.GetInt(Preference,1)!=0;Active=false;key=null;sceneHandle=int.MinValue;
            Shader.SetGlobalFloat(Flag,0);
        }
        public static void SetWanted(bool value){
            Wanted=value;PlayerPrefs.SetInt(Preference,value?1:0);PlayerPrefs.Save();
            Apply(SceneStyle.Theme);
        }
        // Built-in Forward mobile shadow sampling uses a single direct shadow map
        // (UNITY_NO_SCREENSPACE_SHADOWS); desktop gets two stable screen-space cascades.
        static bool DirectSampling()=>Application.isMobilePlatform||SystemInfo.graphicsDeviceType==GraphicsDeviceType.OpenGLES3;
        static bool Supported()=>SystemInfo.supportsShadows&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null;
        static void EnableSolidRenderer(Renderer r){
            if(!r)return;
            r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
        }
        static void MarkSceneSolids(){
            // Original scene mesh renderers started with both flags off. This single
            // scene-load scan is intentionally scoped to the legacy suit and city meshes.
            // New/dynamic real renderers opt in where they are created. No VFX/contact layer scan.
            var pose=Object.FindFirstObjectByType<RunnerPose>();
            if(pose)foreach(var r in pose.GetComponentsInChildren<Renderer>(true))EnableSolidRenderer(r);
            foreach(var section in SceneStyle.SnapshotSections())if(section)EnableSolidRenderer(section.GetComponent<MeshRenderer>());
        }
        static bool EnsureKey(){
            Scene scene=SceneManager.GetActiveScene();
            if(!scene.IsValid()||!scene.isLoaded)return false;
            if(key&&sceneHandle==scene.handle)return true;
            if(key){key.enabled=false;if(RenderSettings.sun==key)RenderSettings.sun=null;Object.Destroy(key.gameObject);key=null;}
            sceneHandle=scene.handle;
            // Do not create a new light on every quality or theme reapplication.
            var holder=new GameObject("NX realtime directional key");holder.hideFlags=HideFlags.DontSave;
            SceneManager.MoveGameObjectToScene(holder,scene);
            key=holder.AddComponent<Light>();key.enabled=false;key.type=LightType.Directional;
            key.renderMode=LightRenderMode.ForcePixel;key.color=Color.white;key.intensity=1f;
            key.shadowBias=RealtimeShadowPolicy.Bias;key.shadowNormalBias=RealtimeShadowPolicy.NormalBias;
            key.shadowNearPlane=RealtimeShadowPolicy.NearPlane;
            MarkSceneSolids();
            return true;
        }
        public static void Apply(RouteTheme theme){
            Vector3 direction=RealtimeShadowPolicy.Direction(theme);
            Shader.SetGlobalVector(DirectionID,new Vector4(direction.x,direction.y,direction.z,0));
            if(!Application.isPlaying){Active=false;Shader.SetGlobalFloat(Flag,0);return;}
            var plan=RealtimeShadowPolicy.Choose(VisualProfile.Ultra,Wanted,Supported(),DirectSampling());
            Shader.SetGlobalFloat(DirectTexel,1f/plan.Resolution);
            Active=EnsureKey()&&plan.Active;
            QualitySettings.shadows=Active?ShadowQuality.All:ShadowQuality.Disable;
            QualitySettings.shadowCascades=Active?plan.Cascades:0;
            QualitySettings.shadowDistance=plan.Distance;
            QualitySettings.shadowCascade2Split=plan.Split;
            QualitySettings.shadowProjection=ShadowProjection.StableFit;
            QualitySettings.shadowResolution=ShadowResolution.Medium;
            if(key){
                key.transform.rotation=Quaternion.LookRotation(-direction,Vector3.up);
                key.shadowCustomResolution=plan.Resolution;
                key.shadowStrength=RealtimeShadowPolicy.Strength(theme);
                key.shadows=Active?LightShadows.Soft:LightShadows.None;
                key.enabled=Active;
                if(Active)RenderSettings.sun=key;
                else if(RenderSettings.sun==key)RenderSettings.sun=null;
            }
            Shader.SetGlobalFloat(Flag,Active?1:0);
        }
    }
}
