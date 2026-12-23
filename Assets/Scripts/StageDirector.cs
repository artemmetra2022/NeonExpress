using UnityEngine;
namespace NeonExpress {
    [DefaultExecutionOrder(10)]
    public sealed class StageDirector:MonoBehaviour{
        [SerializeField] RunnerMotor runner;
        [SerializeField] Transform[] sections;
        [SerializeField] Material skyline;
        HazardCourse course;CourseVisuals visuals;
        void Awake(){if(skyline)RenderSettings.skybox=skyline;Application.targetFrameRate=60;
            // Keep the existing continuous physics floor underneath the entire bending ribbon.
            foreach(var ground in GetComponentsInChildren<BoxCollider>(true)){
                Vector3 size=ground.size;if(size.z>=RunnerMotor.Cycle*2&&size.y<1f){size.x=RouteRibbon.GroundWidth;ground.size=size;break;}
            }
            PositionSections();
            Material material=sections[0].GetComponent<MeshRenderer>().sharedMaterial;
            course=gameObject.AddComponent<HazardCourse>();course.Initialize(runner,material);
            visuals=gameObject.AddComponent<CourseVisuals>();visuals.Initialize(runner,material);}
        static readonly int RunnerUniform=Shader.PropertyToID("_NXRunner");
        void LateUpdate(){var p=runner.transform.position;Shader.SetGlobalVector(RunnerUniform,new Vector4(p.x,p.y,p.z,runner.IsSliding?1f:0f));PositionSections();if(course!=null)course.Refresh();if(visuals!=null)visuals.Refresh();}
        void PositionSections(){
            if(sections==null||sections.Length==0)return;
            int first=Mathf.FloorToInt((runner.transform.position.z-48f)/32f),n=sections.Length;
            for(int i=0;i<n;i++){
                int k=first+((i-first)%n+n)%n;float z=k*32;
                Transform s=sections[i];if(s.localPosition.z!=z)s.localPosition=Vector3.forward*z;
            }
        }
    }
}
