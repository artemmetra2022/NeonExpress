using UnityEngine;
using UnityEngine.SceneManagement;
namespace NeonExpress{
    [DefaultExecutionOrder(-100)]
    public sealed class RunSession:MonoBehaviour{
        public static RunSession Current{get;private set;}
        static bool startNextScene;
        static int sessionBest;
        readonly RunRules rules=new RunRules();
        readonly RunProgress progress=new RunProgress();
        bool loading;RunnerInput input;
        public RunPhase Phase=>rules.Phase;
        public double EndDistance=>rules.EndDistance;
        public HazardKind HitKind=>rules.HitKind;
        public bool Live=>!loading && rules.Phase==RunPhase.Running;
        public float Energy01=>progress.Energy01;
        public int Score=>progress.Score;
        public int BestScore=>System.Math.Max(sessionBest,Score);
        public int Combo=>progress.Combo;
        public bool Dashing=>progress.Dashing;
        public float Dash01=>progress.Dash01;
        public bool CanDash=>Live&&progress.CanDash;
        public int ChargesCollected=>progress.ChargesCollected;
        public int NearMissCount=>progress.NearMissCount;
        public int BlocksBroken=>progress.BlocksBroken;
        public string RouteName=>progress.RouteName;
        public bool UpcomingFork=>progress.UpcomingFork;
        public float ForkDistance=>progress.ForkDistance;
        public int ForkChoice=>progress.ForkChoice;
        public bool ShowForkChoice=>progress.ShowForkChoice;
        public int NextForkIndex=>progress.ForkIndex+1;
        public RouteKind RouteForRow(int row)=>progress.RouteForRow(row);
        public HazardKind HazardAt(int row,int lane)=>progress.HazardAt(row,lane);
        public bool IsBroken(int row,int lane)=>progress.IsBroken(row,lane);
        public bool IsChargeCollected(int row,int slot)=>progress.IsChargeCollected(row,slot);
        public float RunSpeed(float baseSpeed)=>progress.Speed(baseSpeed);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics(){Current=null;startNextScene=false;sessionBest=0;Time.timeScale=1;}
        void Awake(){
            Current=this;Time.timeScale=0;input=GetComponentInChildren<RunnerInput>(true);
            if(startNextScene){startNextScene=false;BeginRun();}
        }
        void OnDestroy(){if(Current==this){Current=null;Time.timeScale=1;}}
        void Update(){
            if(loading)return;
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(Phase==RunPhase.Running)PauseRun();else if(Phase==RunPhase.Paused)ResumeRun();
            }else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){
                if(Phase==RunPhase.Ready&&!TransitHud.GuideOpen)BeginRun();else if(Phase==RunPhase.Crashed)RestartRun();else if(Phase==RunPhase.Paused)ResumeRun();
            }
            if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))TryDash();
        }
        void OnApplicationPause(bool paused){if(paused)PauseRun();}
        void OnApplicationFocus(bool focused){if(!focused)PauseRun();}
        void Flush(){if(input)input.Flush();}
        void RecordBest(){sessionBest=System.Math.Max(sessionBest,Score);}
        public void BeginRun(){if(!loading&&rules.Begin()){Flush();Time.timeScale=1;}}
        public void PauseRun(){if(!loading&&rules.Pause()){Time.timeScale=0;Flush();}}
        public void ResumeRun(){if(!loading&&rules.Resume()){Flush();Time.timeScale=1;}}
        public bool TryDash(){return Live&&progress.TryDash();}
        public bool TryBreakBlock(HazardMarker marker){
            if(!Live||marker==null)return false;
            bool broken=progress.TryBreak(marker.Kind,marker.Row,marker.Lane);if(broken)RecordBest();return broken;
        }
        public void Advance(double before,double after,Vector3 start,Vector3 finish,float height,float dt,bool struck){
            if(!Live||dt<=0)return;
            Vector3 worldStart=start,worldEnd=finish;
            start=RouteRibbon.ToTrack(start);finish=RouteRibbon.ToTrack(finish);
            progress.Advance(before,after,start.x,finish.x,dt);
            if(after>before){
                // Charges are tested against the swept actual travelled segment; no trigger can be
                // skipped at 30m/s, and rebase coordinates never determine score or collected state.
                int first=System.Math.Max(0,(int)System.Math.Floor((before-EncounterPlan.First)/EncounterPlan.Spacing)-1);
                int last=EncounterPlan.Upcoming(after+40);
                for(int row=first;row<=last;row++){
                    RouteKind route=progress.RouteForRow(row);
                    for(int slot=0;slot<EncounterPlan.ChargeSlots;slot++){
                        if(progress.IsChargeCollected(row,slot))continue;
                        ChargeSpec charge;if(EncounterPlan.TryCharge(row,slot,route,out charge)&&RunProgress.SweepCharge(before,after,start.x,finish.x,start.y,finish.y,height,charge))progress.TryCollect(row,slot);
                    }
                    double z=EncounterPlan.Z(row);
                    if(before>z+2 || after<z-2)continue;
                    for(int lane=-1;lane<=1;lane++){
                        HazardKind kind=progress.HazardAt(row,lane);if(kind==HazardKind.None||progress.IsBroken(row,lane))continue;
                        Vector3 sz=HazardGeometry.ColliderSize(kind),center=HazardGeometry.ColliderCenter(kind);
                        // Same yaw and centre as the pooled BoxCollider, even during origin rebases.
                        float zWorld=worldStart.z+(float)(z-before);
                        float yaw=RouteRibbon.Yaw(zWorld);
                        float extent=HazardFrame.DepthExtent(yaw,sz.x*.5f,sz.z*.5f);
                        if(before>z+extent||after<z-extent)continue;
                        Vector3 anchor=RouteRibbon.ToWorld(lane*RunnerMotor.LaneWidth,0,zWorld);
                        HazardFrame.Sample sa=HazardFrame.FromWorld(worldStart.x-anchor.x,worldStart.z-anchor.z,yaw);
                        HazardFrame.Sample sb=HazardFrame.FromWorld(worldEnd.x-anchor.x,worldEnd.z-anchor.z,yaw);
                        float lo,hi,mid;
                        if(HazardFrame.Sweep(sa,sb,sz.z*.5f,out lo,out hi,out mid)){
                            // Also check both slab boundaries to observe the curved corner of a fast, diagonal dodge.
                            for(int sample=0;sample<3;sample++){
                                float t=sample==0?lo:sample==1?mid:hi;
                                float x=lane*RunnerMotor.LaneWidth+Mathf.Lerp(sa.X,sb.X,t);
                                float y=Mathf.Lerp(start.y,finish.y,t);
                                float gap=RunProgress.Clearance(x,y,height,lane,sz.x*.5f,center.y-sz.y*.5f,center.y+sz.y*.5f);
                                progress.ObserveNear(row,lane,gap);
                                progress.ObservePrecision(row,lane,kind,x,y,height,sz.x*.5f,center.y-sz.y*.5f,center.y+sz.y*.5f);
                            }
                        }
                        if(!struck&&after>z+extent)progress.FinishNear(row,lane);
                    }
                }
            }
            RecordBest();
        }
        public void EndRun(HazardKind kind,double distance){if(!loading&&rules.Crash(kind,distance)){RecordBest();Time.timeScale=0;Flush();}}
        public void RestartRun(){ReloadRun(true);}
        public void ToDepot(){ReloadRun(false);}
        void ReloadRun(bool retry){
            if(loading || (Phase!=RunPhase.Crashed && Phase!=RunPhase.Paused))return;
            RecordBest();Flush();loading=true;startNextScene=retry;Time.timeScale=1;var scene=SceneManager.GetActiveScene();
            // Fresh scene resets all per-run state. Only the session best and selected art style survive.
            if(scene.buildIndex>=0)SceneManager.LoadScene(scene.buildIndex,LoadSceneMode.Single);
            else SceneManager.LoadScene(scene.name,LoadSceneMode.Single);
        }
    }
}
