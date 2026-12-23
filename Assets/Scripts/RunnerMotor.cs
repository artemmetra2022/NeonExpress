using UnityEngine;
namespace NeonExpress {
    [RequireComponent(typeof(CharacterController),typeof(RunnerInput))]
    public sealed class RunnerMotor : MonoBehaviour {
        [Header("Motion / metres and seconds")]
        [SerializeField,Range(3,30)] float forwardSpeed=13;
        [SerializeField,Range(4,30)] float laneResponse=13;
        [SerializeField,Range(.5f,4)] float jumpHeight=2.05f;
        [SerializeField,Range(8,50)] float gravity=24;
        [SerializeField,Range(.25f,1.5f)] float slideSeconds=.72f;
        public const float Standing=1.94f, Sliding=.82f, LaneWidth=2.25f, Cycle=384;
        readonly RunnerKinematics model=new RunnerKinematics();
        CharacterController cc; RunnerInput input;
        public float ForwardSpeed=>RunSession.Current?RunSession.Current.RunSpeed(forwardSpeed):forwardSpeed;
        public int Lane=>model.Lane;
        public double Distance=>model.Distance;
        public bool IsSliding=>model.Sliding;
        public bool IsGrounded=>model.Grounded;
        public float LaneVelocity{get;private set;}
        public float VerticalSpeed=>model.VerticalSpeed;
        public event System.Action<float> Rebased;
        public event System.Action<HazardMarker> BlockBroken;
        HazardMarker pendingHit;
        readonly HazardMarker[] neutralized=new HazardMarker[3];int neutralizedCount;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        // The real-player CI harness supplies the same one-shot movement gesture as hardware input.
        // Entirely absent from Android/editor; even a Linux player must opt in with --nx-proof.
        Gesture queuedProofCommand;
        public bool ProofCommand(Gesture action){
            if(!ProofCapture.Enabled||!RunSession.Current||!RunSession.Current.Live||action==Gesture.None||queuedProofCommand!=Gesture.None)return false;
            queuedProofCommand=action;return true;
        }
#endif
        void Awake(){cc=GetComponent<CharacterController>();input=GetComponent<RunnerInput>();ResetStance(false);}
        void Start(){var flags=cc.Move(Vector3.down*.065f);model.Contact((flags&CollisionFlags.Below)!=0,false,0);}
        void OnControllerColliderHit(ControllerColliderHit hit){
            var session=RunSession.Current;if(session==null||!session.Live)return;
            var mark=hit.collider.GetComponentInParent<HazardMarker>();
            if(mark==null||pendingHit!=null)return;
            for(int i=0;i<neutralizedCount;i++)if(neutralized[i]==mark)return;
            if(neutralizedCount<neutralized.Length&&session.TrySurviveHazard(mark)){neutralized[neutralizedCount++]=mark;return;}
            pendingHit=mark;
        }
        readonly Collider[] headroom=new Collider[12];
        HazardMarker BlockedWhenStanding(){
            float r=cc.radius*.96f;var foot=transform.position;
            int count=Physics.OverlapCapsuleNonAlloc(foot+Vector3.up*(r+.035f),foot+Vector3.up*(Standing-r-.015f),r,
                                                  headroom,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){var mark=headroom[i].GetComponentInParent<HazardMarker>();if(mark!=null)return mark;}
            return null;
        }
        void ResetStance(bool low){float h=low?Sliding:Standing;cc.height=h;cc.center=Vector3.up*(h*.5f);cc.stepOffset=low?.12f:.22f;}
        void DestroyBlock(HazardMarker mark){
            // Disable after CharacterController.Move returns instead of mutating the collision collection during callbacks.
            if(!mark)return;BlockBroken?.Invoke(mark);mark.gameObject.SetActive(false);Physics.SyncTransforms();
        }
        void Update(){
            var session=RunSession.Current;if(session==null||!session.Live)return;
            pendingHit=null;neutralizedCount=0;RunnerInputFrame command=input.Sample();float dt=Time.deltaTime;if(dt<=0)return;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            if(queuedProofCommand!=Gesture.None){command.Add(queuedProofCommand);queuedProofCommand=Gesture.None;}
#endif

            bool previous=model.Sliding;bool wasGrounded=cc.isGrounded||model.Grounded;float speed=ForwardSpeed;
            var step=model.Advance(command,RouteRibbon.ToTrack(transform.position).x,dt,cc.isGrounded,speed,LaneWidth,laneResponse,session.GadgetJumpHeight(jumpHeight),gravity,slideSeconds);
            bool boostedJump=wasGrounded&&command.Jump&&step.Y>0;
            if(previous&&!model.Sliding){
                HazardMarker obstruction=BlockedWhenStanding();
                if(obstruction!=null){
                    if(session.TrySurviveHazard(obstruction))DestroyBlock(obstruction);
                    else {session.EndRun(obstruction.Kind,model.Distance);return;}
                }
            }
            if(previous!=model.Sliding)ResetStance(model.Sliding);
            Vector3 start=transform.position;double before=model.Distance;
            float lateralStep=step.X;
            step.X+=RouteRibbon.Center(start.z+step.Z)-RouteRibbon.Center(start.z);
            CollisionFlags flags=cc.Move(new Vector3(step.X,step.Y,step.Z));
            Vector3 end=transform.position;
            model.Contact((flags&CollisionFlags.Below)!=0,(flags&CollisionFlags.Above)!=0,end.z-start.z);
            LaneVelocity=lateralStep/dt;
            transform.rotation=Quaternion.Euler(0,RouteRibbon.Yaw(end.z),0);
            session.ObserveGadgetJump(boostedJump,model.Grounded);
            for(int i=0;i<neutralizedCount;i++){DestroyBlock(neutralized[i]);neutralized[i]=null;}
            session.Advance(before,model.Distance,start,end,model.Sliding?Sliding:Standing,dt,pendingHit!=null);
            if(pendingHit!=null){session.EndRun(pendingHit.Kind,model.Distance);return;}
            if(session.Phase==RunPhase.Crashed&&session.HitKind==HazardKind.Lava){
                // Freeze the player on the same centreline segment at the fatal contact, not
                // beyond the pool. Reposition disabled (same safe mechanism as origin rebase).
                float t=model.Distance>before?Mathf.Clamp01((float)((session.EndDistance-before)/(model.Distance-before))):0;
                model.ClampFatalTravel(session.EndDistance);
                cc.enabled=false;transform.position=Vector3.LerpUnclamped(start,end,t);cc.enabled=true;
                transform.rotation=Quaternion.Euler(0,RouteRibbon.Yaw(transform.position.z),0);
                LaneVelocity=0;Physics.SyncTransforms();return;
            }
            if(transform.position.z>=Cycle){
                cc.enabled=false;transform.position-=Vector3.forward*Cycle;cc.enabled=true;
                Rebased?.Invoke(Cycle);
            }
        }
    }
}
