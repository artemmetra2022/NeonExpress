#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
namespace NeonExpress {
    // Opt-in Linux visual QA only. No component is created unless explicitly launched with --nx-proof.
    public sealed class ProofCapture:MonoBehaviour{
        const string Switch="--nx-proof";
        public static readonly bool Enabled=System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s==Switch);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Attach(){
            if(!Enabled)return;
            var x=new GameObject("Neon Express visual QA");DontDestroyOnLoad(x);x.AddComponent<ProofCapture>();
        }
        void Fail(string cause){Debug.LogError("[NX proof] "+cause);Application.Quit(12);}
        IEnumerator Start(){
            Application.runInBackground=true;
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null){Fail("No graphics device");yield break;}
            // Deterministic simulation cadence for the opt-in software-rendered CI player.
            // Every image still comes from a real graphics device/CharacterController, not offline art.
            // This is NOT a frame-rate benchmark; slow renders simply take longer in real time.
            Time.captureDeltaTime=1f/24f;
            var output=Path.Combine(Directory.GetCurrentDirectory(),"proof");Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"capture-manifest.tsv"),"file\tmap\thero\tphase\tdistance_m\tlane\tchapter_0_to_2\tscore\tquality\tgraphics_device\n");
            yield return null;yield return new WaitForEndOfFrame();
            RunSession session=RunSession.Current;RunnerMotor runner=FindFirstObjectByType<RunnerMotor>();
            if(!session||!runner||session.Phase!=RunPhase.Ready){Fail("Ready scene was not loaded");yield break;}
            var select=FindFirstObjectByType<PresentationSelection>();
            if(!select){Fail("No selection component");yield break;}
            if(!VisualProfile.Ultra)VisualProfile.Toggle(); // Only this explicit Linux proof process selects Ultra.
            TransitHud.SetDiagnostics(false); // clean screenshots except explicit diagnostic proof
            select.Select(true,1);yield return null;yield return new WaitForEndOfFrame();
            if(!Save(output,"00-solar-aurora.png"))yield break;
            yield return MiniRun(output,"00-run-aurora.png",true,1);if(!miniRunOK)yield break;
            session=RunSession.Current;runner=FindFirstObjectByType<RunnerMotor>();select=FindFirstObjectByType<PresentationSelection>();
            if(!session||!runner||!select){Fail("Aurora depot reload missing components");yield break;}
            select.Select(true,2);yield return null;yield return new WaitForEndOfFrame();
            if(!Save(output,"00-solar-helios.png"))yield break;
            yield return MiniRun(output,"00-run-helios.png",true,2);if(!miniRunOK)yield break;
            session=RunSession.Current;runner=FindFirstObjectByType<RunnerMotor>();select=FindFirstObjectByType<PresentationSelection>();
            if(!session||!runner||!select){Fail("Helios depot reload missing components");yield break;}
            select.Select(false,0);yield return null;yield return new WaitForEndOfFrame();
            if(!Save(output,"00-night-courier.png"))yield break;
            select.Select(true,1);yield return null;yield return new WaitForEndOfFrame();
            if(!Save(output,"01-ready.png"))yield break;
            // Sample real player update cadence, not fixed capture simulation time. Otherwise a fast host
            // could cover 44 simulated metres before the wall-clock observation window exists.
            Time.captureDeltaTime=0;TransitHud.SetDiagnostics(true);session.BeginRun();float limit=Time.realtimeSinceStartup+65;
            while(session.Phase!=RunPhase.Crashed&&runner.Distance<44&&Time.realtimeSinceStartup<limit){
                if(session.Phase==RunPhase.Paused)session.ResumeRun();yield return null;
            }
            if(runner.Distance<44 || session.Phase!=RunPhase.Running){Fail("Could not reach first obstacle");yield break;}
            yield return new WaitForEndOfFrame();
            var hud=FindFirstObjectByType<TransitHud>();
            if(!hud||!TransitHud.DiagnosticsEnabled||hud.FrameReading.Width!=Screen.width||hud.FrameReading.Height!=Screen.height||!hud.FrameReading.Ultra||hud.FrameReading.SampleCount<1||!hud.FrameReading.HasReading||
                !(hud.FrameReading.Fps>0)||double.IsInfinity(hud.FrameReading.Fps)||
                !(hud.FrameReading.P95Milliseconds>0)||double.IsInfinity(hud.FrameReading.P95Milliseconds)){
                Fail("Real frame diagnostic did not gather finite FPS/p95 on first run");yield break;
            }
            Time.captureDeltaTime=1f/24f; // restore deterministic cadence for the remaining proof run
            if(!Save(output,"02-first-barrier.png"))yield break;
            session.PauseRun();double pausedDistance=runner.Distance;yield return new WaitForSecondsRealtime(.32f);
            if(session.Phase!=RunPhase.Paused || System.Math.Abs(runner.Distance-pausedDistance)>.001){Fail("Pause did not freeze distance");yield break;}
            yield return new WaitForEndOfFrame();
            if(hud.FrameReading.HasReading||hud.FrameReading.SampleCount!=0){Fail("Frame sampler did not reset on pause");yield break;}
            if(!Save(output,"03-pause.png"))yield break;
            VisualProfile.Toggle();yield return null;yield return new WaitForEndOfFrame();
            if(VisualProfile.Ultra||QualitySettings.antiAliasing!=2||Mathf.Abs(Camera.main.farClipPlane-145)>.01f){Fail("Balanced switch did not apply actual render settings");yield break;}
            if(!Save(output,"03-balanced-pause.png"))yield break;
            VisualProfile.Toggle();yield return null;
            if(!VisualProfile.Ultra||QualitySettings.antiAliasing!=4||Mathf.Abs(Camera.main.farClipPlane-270)>.01f){Fail("Ultra switch did not reapply actual render settings");yield break;}
            double resumedAt=Time.realtimeSinceStartupAsDouble;
            session.ResumeRun();yield return null;yield return new WaitForEndOfFrame();
            if(hud.FrameReading.SampleCount>2||
                (hud.FrameReading.HasReading&&hud.FrameReading.P95Milliseconds>(Time.realtimeSinceStartupAsDouble-resumedAt)*1000+1)){
                Fail("Frame sample included pause interval");yield break;
            }
            TransitHud.SetDiagnostics(false);
            Debug.Log("[NX proof] Real elapsed-frame sampling, pause reset, Balanced/Ultra and resumed cohort verified (not an FPS benchmark).");
            while(session.Phase!=RunPhase.Crashed&&Time.realtimeSinceStartup<limit){if(session.Phase==RunPhase.Paused)session.ResumeRun();yield return null;}
            if(session.Phase!=RunPhase.Crashed||session.HitKind!=HazardKind.Barrier||session.EndDistance<52||session.EndDistance>56){Fail("First physical barrier did not stop the run");yield break;}
            yield return new WaitForEndOfFrame();if(!Save(output,"04-result.png"))yield break;
            int record=session.BestScore;int hero=PresentationSelection.Hero;bool sun=PresentationSelection.Sun;session.RestartRun();yield return null;yield return null;
            var fresh=RunSession.Current;runner=FindFirstObjectByType<RunnerMotor>();
            if(!fresh||!runner||fresh==session||fresh.Phase!=RunPhase.Running||runner.Distance>12||fresh.Score!=(int)System.Math.Floor(runner.Distance)||fresh.BestScore<record||fresh.Energy01!=0||fresh.Combo!=0||PresentationSelection.Hero!=hero||PresentationSelection.Sun!=sun){Fail("Restart did not reset the run");yield break;}
            Debug.Log("[NX proof] Actual rendered player: ready, 44m, pause, barrier, restart OK.");
            // Retry is already genuinely Running (checked above). Now supply timed ordinary
            // movement commands through the same RunnerMotor path, without teleport or fake score.
            bool jumpSent=false,slideSent=false,slideSeen=false,dashSent=false,dashFrame=false;
            float peak=0;limit=Time.realtimeSinceStartup+135;
            while(fresh.Phase!=RunPhase.Crashed&&runner.Distance<176&&Time.realtimeSinceStartup<limit){
                if(fresh.Phase==RunPhase.Paused)fresh.ResumeRun();
                peak=Mathf.Max(peak,runner.transform.position.y);
                if(runner.IsSliding&&runner.GetComponent<CharacterController>().height<=RunnerMotor.Sliding+.01f)slideSeen=true;
                if(!jumpSent&&runner.Distance>=EncounterPlan.Z(0)-runner.ForwardSpeed*.40f){
                    if(!runner.ProofCommand(Gesture.Jump)){Fail("Could not queue actual jump input");yield break;}
                    jumpSent=true;
                }
                if(!slideSent&&runner.Distance>=EncounterPlan.Z(1)-runner.ForwardSpeed*.29f){
                    if(!runner.ProofCommand(Gesture.Slide)){Fail("Could not queue actual slide input");yield break;}
                    slideSent=true;
                }
                if(!dashSent&&runner.Distance>=EncounterPlan.Z(2)-11){
                    if(fresh.ChargesCollected!=4||!fresh.CanDash||!fresh.TryDash()||fresh.Energy01!=0){Fail("Four real pickups did not charge/activate dash");yield break;}
                    dashSent=true;
                }
                if(!dashFrame&&fresh.BlocksBroken==1&&fresh.Dashing){
                    yield return new WaitForEndOfFrame();
                    if(!Save(output,"05-dash-block.png"))yield break;
                    dashFrame=true;
                }
                yield return null;
            }
            if(fresh.Phase!=RunPhase.Running||runner.Distance<176||!jumpSent||peak<1.2f||!slideSent||!slideSeen||!dashSent||!dashFrame||fresh.BlocksBroken!=1||fresh.ChargesCollected!=4||fresh.NearMissCount<2||fresh.Score<=runner.Distance){
                Fail("Stage3 physical challenge failed: distance="+runner.Distance+", jump peak="+peak+", slide="+slideSeen+", pickups="+fresh.ChargesCollected+", broken="+fresh.BlocksBroken+", near="+fresh.NearMissCount+", phase="+fresh.Phase);yield break;
            }
            Debug.Log("[NX proof] Real movement: jump, reduced-height slide, 4 pickups, single shattered block, near miss, distance and score OK. Distance="+runner.Distance+", score="+fresh.Score);
            // Keep the original result/Retry/dash proof above. The additional route tours start
            // normally from the depot, cross real obstacles, and never write position/score directly.
            int tourRecord=fresh.BestScore;fresh.PauseRun();fresh.ToDepot();yield return null;yield return null;
            if(!RunSession.Current||RunSession.Current.Phase!=RunPhase.Ready||RunSession.Current.Score!=0||RunSession.Current.BestScore<tourRecord){Fail("Depot before route tours did not retain the session record");yield break;}
            // Fixed proof simulation step; slower software rendering is not reported as FPS.
            Time.captureDeltaTime=1f/20f;
            yield return ZoneTour(output,true,1,new float[]{40,152,268},new string[]{"06-solar-marina.png","07-solar-greenhouses.png","08-solar-viaduct.png"});if(!tourOK)yield break;
            yield return ZoneTour(output,false,2,new float[]{6,134,263},new string[]{"09-night-station.png","10-night-plaza.png","11-night-port.png"});if(!tourOK)yield break;
            Debug.Log("[NX proof] Real route tours: day marina / greenhouses / viaduct and night station / plaza / port all reached in the chosen heroes' actual runs.");
            Time.captureDeltaTime=0;Application.Quit(0);
        }
        // Pure route-choice part of the opt-in proof driver. Used by the numerical QA trace below
        // the licensed real-player gate. -2 means an invalid encounter with no free lane.
        public static int SelectTourLane(int lane,double distance,float forkDistance,System.Func<int,int,HazardKind> hazardAt){
            int row=EncounterPlan.Upcoming(distance-1.60),target=lane;
            double ahead=EncounterPlan.Z(row)-distance;
            if(forkDistance<22f)return -1;
            if(ahead>30)return 0;
            if(hazardAt(row,lane)!=HazardKind.None){
                int best=99;for(int l=-1;l<=1;l++)if(hazardAt(row,l)==HazardKind.None&&System.Math.Abs(l-lane)<best){best=System.Math.Abs(l-lane);target=l;}
                if(best==99)return -2;
            }
            return target;
        }
        bool tourOK;
        IEnumerator ZoneTour(string folder,bool sun,int hero,float[] distances,string[] names){
            tourOK=false;var run=RunSession.Current;var motor=FindFirstObjectByType<RunnerMotor>();var selection=FindFirstObjectByType<PresentationSelection>();
            if(!run||!motor||!selection||run.Phase!=RunPhase.Ready||distances.Length!=names.Length){Fail("Route tour could not start from depot");yield break;}
            selection.Select(sun,hero);yield return null;yield return new WaitForEndOfFrame();
            if(PresentationSelection.Sun!=sun||PresentationSelection.Hero!=hero||!VisualProfile.Ultra){Fail("Wrong tour map/hero/quality");yield break;}
            run.BeginRun();int next=0;float limit=Time.realtimeSinceStartup+325;
            while(next<distances.Length&&run.Phase!=RunPhase.Crashed&&Time.realtimeSinceStartup<limit){
                if(run.Phase==RunPhase.Paused)run.ResumeRun();
                if(run.Phase!=RunPhase.Running){Fail("Unexpected tour phase");yield break;}
                // Actual one-step lane commands, preferring the centre when obstacles are distant;
                // otherwise use the nearest genuinely open lane from the current branch plan.
                int lane=motor.Lane,target=SelectTourLane(lane,motor.Distance,run.ForkDistance,run.HazardAt);
                if(target==-2){Fail("Tour encountered row without a free lane "+EncounterPlan.Upcoming(motor.Distance));yield break;}
                if(target!=lane)motor.ProofCommand(target<lane?Gesture.Left:Gesture.Right);
                if(motor.Distance>=distances[next]){
                    yield return new WaitForEndOfFrame();
                    if(run.Phase!=RunPhase.Running||motor.Distance-distances[next]>4){Fail("Tour capture missed running checkpoint "+names[next]);yield break;}
                    if(RouteRibbon.Section(motor.transform.position.z)/4!=next){Fail("Tour is not in the authored chapter "+names[next]);yield break;}
                    if(!Save(folder,names[next]))yield break;
                    Debug.Log("[NX proof] Actual running zone "+names[next]+" at "+motor.Distance.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+"m (lane "+motor.Lane+").");next++;
                }
                yield return null;
            }
            if(next!=distances.Length||run.Phase!=RunPhase.Running){Fail("Route tour incomplete: "+next+"/"+distances.Length+", distance="+motor.Distance+", phase="+run.Phase);yield break;}
            // Reach and pass the first branch's real obstacle; merely showing its sign
            // would not demonstrate that a swept collision and selected route agree.
            float afterFork=EncounterPlan.Z(EncounterPlan.FirstForkRow)+5;
            while(motor.Distance<afterFork&&run.Phase==RunPhase.Running&&Time.realtimeSinceStartup<limit){
                int lane=motor.Lane,target=SelectTourLane(lane,motor.Distance,run.ForkDistance,run.HazardAt);
                if(target==-2){Fail("No open lane after fork");yield break;}
                if(target!=lane)motor.ProofCommand(target<lane?Gesture.Left:Gesture.Right);
                yield return null;
            }
            if(run.Phase!=RunPhase.Running||motor.Distance<afterFork||run.ForkChoice!=-1||
                run.RouteForRow(EncounterPlan.FirstForkRow)!=RouteKind.Safe){
                Fail("Actual safe fork/physical obstacle crossing did not complete");yield break;
            }
            Debug.Log("[NX proof] Crossed safe fork and real branch obstacle at "+motor.Distance.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+"m ("+(sun?"day":"night")+").");
            int record=run.BestScore;run.PauseRun();run.ToDepot();yield return null;yield return null;
            var fresh=RunSession.Current;
            if(!fresh||fresh==run||fresh.Phase!=RunPhase.Ready||fresh.Score!=0||fresh.BestScore<record||fresh.Energy01!=0||PresentationSelection.Sun!=sun||PresentationSelection.Hero!=hero){Fail("Tour depot return failed");yield break;}
            tourOK=true;
        }
        bool miniRunOK;
        IEnumerator MiniRun(string folder,string name,bool sun,int hero){
            miniRunOK=false;var run=RunSession.Current;var motor=FindFirstObjectByType<RunnerMotor>();
            if(!run||!motor||run.Phase!=RunPhase.Ready||PresentationSelection.Sun!=sun||PresentationSelection.Hero!=hero){Fail("Hero run initial selection invalid "+name);yield break;}
            run.BeginRun();float limit=Time.realtimeSinceStartup+35;
            while(motor.Distance<8&&run.Phase!=RunPhase.Crashed&&Time.realtimeSinceStartup<limit){if(run.Phase==RunPhase.Paused)run.ResumeRun();yield return null;}
            if(run.Phase!=RunPhase.Running||motor.Distance<8){Fail("Hero did not run "+name);yield break;}
            yield return new WaitForEndOfFrame();if(!Save(folder,name))yield break;
            int record=run.BestScore;run.PauseRun();run.ToDepot();yield return null;yield return null;
            var fresh=RunSession.Current;
            if(!fresh||fresh==run||fresh.Phase!=RunPhase.Ready||fresh.BestScore<record||fresh.Score!=0||fresh.Energy01!=0||PresentationSelection.Sun!=sun||PresentationSelection.Hero!=hero){Fail("Hero depot return invalid "+name);yield break;}
            miniRunOK=true;
        }
        bool Save(string folder,string name){
            Texture2D image=null;
            try {
                image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);image.Apply(false,false);
                var bytes=image.EncodeToPNG();if(bytes==null||bytes.Length<8192){Fail("Capture empty");return false;}
                File.WriteAllBytes(Path.Combine(folder,name),bytes);
                var run=RunSession.Current;var motor=FindFirstObjectByType<RunnerMotor>();
                string row=name+"\t"+PresentationSelection.MapName+"\t"+PresentationSelection.HeroName+"\t"+(run?run.Phase.ToString():"?")+"\t"+(motor?motor.Distance.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture):"?")+"\t"+(motor?motor.Lane.ToString():"?")+"\t"+(motor?(RouteRibbon.Section(motor.transform.position.z)/4).ToString():"?")+"\t"+(run?run.Score.ToString():"?")+"\t"+(VisualProfile.Ultra?"Ultra":"Balanced")+"\t"+SystemInfo.graphicsDeviceType+"\n";
                File.AppendAllText(Path.Combine(folder,"capture-manifest.tsv"),row);return true;
            }catch(System.Exception exc){Fail(exc.Message);return false;}finally{if(image)Destroy(image);}
        }
    }
}
#endif
