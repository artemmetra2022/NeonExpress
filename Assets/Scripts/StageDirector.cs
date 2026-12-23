using UnityEngine;
namespace NeonExpress {
    // Pure policy, shared by runtime and numerical route audit. Longitudinal distance is
    // measured to the nearest end of the actual recycled section, not its original index.
    public static class RegionalLodPolicy {
        public const float Enter=70f,Exit=92f;
        public static bool IsRegional(RouteTheme theme)=>theme==RouteTheme.Snow||theme==RouteTheme.Canyon;
        public static int FirstSection(float runnerZ)=>Mathf.FloorToInt((runnerZ-48f)/32f);
        public static float SectionStart(int index,int first,int count)=>(first+((index-first)%count+count)%count)*32f;
        public static float Distance(float runnerZ,float sectionZ)=>Mathf.Max(0f,Mathf.Max(sectionZ-runnerZ,runnerZ-(sectionZ+32f)));
        public static bool High(RouteTheme theme,bool ultra,bool initialized,bool previousHigh,float runnerZ,float sectionZ){
            if(!IsRegional(theme))return ultra;
            if(!ultra)return false;
            float d=Distance(runnerZ,sectionZ);
            return initialized&&previousHigh?d<Exit:d<=Enter;
        }
    }
    [DefaultExecutionOrder(10)]
    public sealed class StageDirector:MonoBehaviour{
        [SerializeField] RunnerMotor runner;
        [SerializeField] Transform[] sections;
        [SerializeField] Material skyline;
        HazardCourse course;CourseVisuals visuals;LavaCourse lava;CitySection[] regionalSections;
        void Awake(){if(skyline)RenderSettings.skybox=skyline;FrameRatePolicy.Reapply();
            // Keep the existing continuous physics floor underneath the entire bending ribbon.
            foreach(var ground in GetComponentsInChildren<BoxCollider>(true)){
                Vector3 size=ground.size;if(size.z>=RunnerMotor.Cycle*2&&size.y<1f){size.x=RouteRibbon.GroundWidth;ground.size=size;break;}
            }
            regionalSections=new CitySection[sections.Length];
            for(int i=0;i<sections.Length;i++)regionalSections[i]=sections[i].GetComponent<CitySection>();
            PositionSections();
            Material material=sections[0].GetComponent<MeshRenderer>().sharedMaterial;
            course=gameObject.AddComponent<HazardCourse>();course.Initialize(runner,material);
            visuals=gameObject.AddComponent<CourseVisuals>();visuals.Initialize(runner,material);
            lava=gameObject.AddComponent<LavaCourse>();lava.Initialize(runner);}
        void OnApplicationPause(bool paused){if(!paused)FrameRatePolicy.Reapply();}
        void OnApplicationFocus(bool focused){if(focused)FrameRatePolicy.Reapply();}
        static readonly int RunnerUniform=Shader.PropertyToID("_NXRunner");
        void LateUpdate(){var p=runner.transform.position;Shader.SetGlobalVector(RunnerUniform,new Vector4(p.x,p.y,p.z,runner.IsSliding?1f:0f));PositionSections();if(course!=null)course.Refresh();if(visuals!=null)visuals.Refresh();if(lava!=null)lava.Refresh();}
        void PositionSections(){
            if(sections==null||sections.Length==0)return;
            float runnerZ=runner.transform.position.z;int first=RegionalLodPolicy.FirstSection(runnerZ),n=sections.Length;
            for(int i=0;i<n;i++){
                float z=RegionalLodPolicy.SectionStart(i,first,n);
                Transform s=sections[i];if(s.localPosition.z!=z)s.localPosition=Vector3.forward*z;
                // After recycling, so a section moved from behind to far ahead selects the
                // low mesh in the same LateUpdate. Origin rebase preserves this distance.
                if(regionalSections!=null&&regionalSections[i])regionalSections[i].UpdateRegionalLod(runnerZ,z);
            }
        }
    }
}
