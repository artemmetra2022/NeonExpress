using UnityEngine;
namespace NeonExpress {
    [DefaultExecutionOrder(30)]
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera:MonoBehaviour{
        [SerializeField] RunnerMotor runner;
        [SerializeField, Range(.04f,.6f)] float damping=.16f;
        Vector3 velocity; Camera lens;
        void Awake(){lens=GetComponent<Camera>();}
        void OnEnable(){runner.Rebased+=Rebase;}
        void OnDisable(){runner.Rebased-=Rebase;}
        void Rebase(float shift){transform.position-=Vector3.forward*shift;}
        Vector3 Desired(Vector3 p) {return RouteRibbon.ToWorld(RouteRibbon.ToTrack(p).x*.36f,3.05f+p.y*.25f,p.z-5.05f);}
        void Start(){transform.position=Desired(runner.transform.position);Aim();}
        void Aim(){
            Vector3 p=runner.transform.position;
            Vector3 look=RouteRibbon.ToWorld(RouteRibbon.ToTrack(p).x*.24f,1.34f+p.y*.20f,p.z+7.7f);
            transform.rotation=Quaternion.LookRotation(look-transform.position,Vector3.up);
            // Keep both outer lanes visible on tall phones.
            float minFov=2*Mathf.Atan(Mathf.Tan(24.5f*Mathf.Deg2Rad)/Mathf.Max(.42f,lens.aspect))*Mathf.Rad2Deg;
            lens.fieldOfView=Mathf.Clamp(minFov,53,89);
        }
        bool modelling;
        void Showcase(){
            Vector3 p=runner.transform.position;
            float theta=(PresentationSelection.Sun?.43f:-.36f)+Mathf.Sin(Time.unscaledTime*.20f)*.16f;
            transform.position=p+new Vector3(Mathf.Sin(theta)*4.0f,1.30f,Mathf.Cos(theta)*4.0f);
            transform.rotation=Quaternion.LookRotation(p+Vector3.up*.60f-transform.position,Vector3.up);
            lens.fieldOfView=Mathf.Clamp(39f/Mathf.Max(.72f,lens.aspect),42,53);modelling=true;
        }
        void LateUpdate(){
            var session=RunSession.Current;
            if(session!=null && session.Phase==RunPhase.Ready){Showcase();return;}
            if(modelling){modelling=false;velocity=Vector3.zero;transform.position=Desired(runner.transform.position);Aim();}

            if(Time.deltaTime<=0)return;
            Vector3 want=Desired(runner.transform.position);
            transform.position=Vector3.SmoothDamp(transform.position,want,ref velocity,damping,Mathf.Infinity,Time.deltaTime);
            Aim();
        }
    }
}
