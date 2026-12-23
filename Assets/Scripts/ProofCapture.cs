#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
namespace NeonExpress {
    // Opt-in Linux visual QA only. No component is created unless explicitly launched with --nx-proof.
    public sealed partial class ProofCapture:MonoBehaviour{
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
            // Confirm the real engine accepts each selected target; a target is not a measured FPS.
            int restoreRate=FrameRatePolicy.Target;float oldPhysics=Time.fixedDeltaTime;
            foreach(int target in new[]{30,60,120}){
                FrameRatePolicy.Set(target);
                if(PlayerPrefs.GetInt(FrameRatePolicy.Setting,-1)!=target){Fail("Frame target not saved");yield break;}
                Application.targetFrameRate=37; // deliberate transient: no-op Restore now fails this proof
                FrameRatePolicy.Restore();yield return null;
                if(Application.targetFrameRate!=target || FrameRatePolicy.Target!=target ||
                   Time.fixedDeltaTime!=oldPhysics || !VisualProfile.Ultra || QualitySettings.antiAliasing!=4){
                    Fail("Frame target persistence/MSAA/timestep check failed: "+target);yield break;
                }
            }
            FrameRatePolicy.Set(restoreRate);
            yield return RoutePreparationProof(select,session);if(!routePreparationOK)yield break;
            Debug.Log("[NX proof] 30/60/120 target requests and preference reload + fixed timestep and Ultra MSAA verified; actual FPS not asserted.");
            if(!session.TrySelectGadget(GadgetKind.None)){Fail("Cannot reset proof loadout");yield break;} PlayerPrefs.SetInt("nx.runner.gadget.v4",0);PlayerPrefs.Save();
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
            yield return FrontierProof(output,RouteTheme.Snow,GadgetKind.Magnet,1,"12-polar-magnet.png");
            if(!frontierOK)yield break;
            yield return FrontierProof(output,RouteTheme.Canyon,GadgetKind.Shield,2,"13-canyon-shield.png");
            if(!frontierOK)yield break;
            yield return FrontierProof(output,RouteTheme.Snow,GadgetKind.JetShoes,0,"14-polar-boots.png");
            if(!frontierOK)yield break;
            yield return FrontierProof(output,RouteTheme.Canyon,GadgetKind.JetShoes,3,"15-vector-canyon.png");
            if(!frontierOK)yield break;
            Debug.Log("[NX proof] Skinned CC0 Vector / two real feet / actual jump passed in Player.");
            Debug.Log("[NX proof] New routes and magnet/one-hit shield/boosted jump verified in actual Player.");
            try{ProofNativeShadows.Verify(output);}
            catch(System.Exception error){Fail("Native shadow visibility test failed: "+error);yield break;}
            Debug.Log("[NX proof] Eight invisible-caster probes confirmed real shadow maps across four routes and two receiver shaders.");
            yield return LavaProof(output);if(!lavaProofOK)yield break;
            Time.captureDeltaTime=0;Application.Quit(0);
        }
        bool routePreparationOK;
        IEnumerator RoutePreparationProof(PresentationSelection select,RunSession session){
            routePreparationOK=false;RouteTheme boot=PresentationSelection.Theme;
            bool hadSaved=PlayerPrefs.HasKey(RouteCatalog.ThemePref);int saved=PlayerPrefs.GetInt(RouteCatalog.ThemePref,(int)boot);
            RouteTheme target=boot==RouteTheme.Canyon?RouteTheme.Snow:RouteTheme.Canyon;
            select.Select(RouteTheme.Coast,PresentationSelection.Hero);yield return null;yield return new WaitForEndOfFrame();
            var sections=SceneStyle.SnapshotSections();var original=new Mesh[sections.Length];
            for(int i=0;i<sections.Length;i++)original[i]=sections[i].GetComponent<MeshFilter>().sharedMesh;
            float oldCurve=RouteRibbon.Center(133f);
            select.ChooseMap(target);
            if(!PresentationSelection.Preparing||select.PreparationTotal!=sections.Length*2||select.Prepared!=0){Fail("ChooseMap did not stage both regional LODs");yield break;}
            select.ChooseMap(RouteTheme.Night); // repeat choice is rejected, not a second partial map
            int frames=0,last=0,previousBuilt=0;
            while(PresentationSelection.Preparing){
                session.BeginRun(); // bypass HUD to test the actual central game guard
                if(session.Phase!=RunPhase.Ready||PresentationSelection.Theme!=RouteTheme.Coast||SceneStyle.Theme!=RouteTheme.Coast||select.PendingMap!=target||Mathf.Abs(RouteRibbon.Center(133f)-oldCurve)>.0001f||PlayerPrefs.GetInt(RouteCatalog.ThemePref,saved)!=saved){Fail("ChooseMap exposed a partial map, changed save, or allowed premature start");yield break;}
                for(int i=0;i<sections.Length;i++)if(sections[i].GetComponent<MeshFilter>().sharedMesh!=original[i]){Fail("Prewarm replaced a visible section before commit");yield break;}
                if(select.Prepared<last||select.Prepared>select.PreparationTotal||select.BuiltThisSelection<previousBuilt||select.BuiltThisSelection-previousBuilt>1||++frames>70){Fail("Route preparation is not one step per frame");yield break;}
                last=select.Prepared;previousBuilt=select.BuiltThisSelection;yield return null;
            }
            yield return new WaitForEndOfFrame();
            if(select.Prepared!=select.PreparationTotal||PresentationSelection.Theme!=target||SceneStyle.Theme!=target||PlayerPrefs.GetInt(RouteCatalog.ThemePref,-1)!=(int)target||session.Phase!=RunPhase.Ready){Fail("Route preparation did not commit and persist atomically");yield break;}
            for(int i=0;i<sections.Length;i++)if(!sections[i].IsPrepared(target,false)||!sections[i].IsPrepared(target,true)||sections[i].GetComponent<MeshFilter>().sharedMesh==original[i]){Fail("Completed route lacks a cached variant or did not replace every visible mesh");yield break;}
            select.Select(RouteTheme.Coast,PresentationSelection.Hero);yield return null;
            select.ChooseMap(target);int cachedFrames=0;
            while(PresentationSelection.Preparing){if(++cachedFrames>2){Fail("Fully cached route still yielded artificial no-op frames");yield break;}yield return null;}
            if(select.Prepared!=select.PreparationTotal||PresentationSelection.Theme!=target||session.Phase!=RunPhase.Ready){Fail("Fully cached return did not commit");yield break;}
            if(hadSaved)PlayerPrefs.SetInt(RouteCatalog.ThemePref,saved);else PlayerPrefs.DeleteKey(RouteCatalog.ThemePref);PlayerPrefs.Save();
            select.Select(RouteTheme.Coast,PresentationSelection.Hero);yield return null;
            Debug.Log("[NX proof] Actual depot ChooseMap held all original visible meshes and blocked BeginRun/repeated selection for "+frames+" frames, then switched and persisted all "+select.PreparationTotal+" cached variants together; fully cached return took "+cachedFrames+" frame(s).");
            routePreparationOK=true;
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
        bool frontierOK;
        IEnumerator FrontierProof(string folder,RouteTheme theme,GadgetKind gadget,int hero,string image){
            frontierOK=false;var run=RunSession.Current;var motor=FindFirstObjectByType<RunnerMotor>();var select=FindFirstObjectByType<PresentationSelection>();
            if(!run||!motor||!select||run.Phase!=RunPhase.Ready||!run.TrySelectGadget(gadget)){Fail("Frontier loadout not ready");yield break;}
            select.Select(theme,hero);yield return null;yield return new WaitForEndOfFrame();
            if(PresentationSelection.Theme!=theme||PresentationSelection.Hero!=hero||SceneStyle.Theme!=theme||run.Gadget!=gadget){Fail("Frontier selection lost");yield break;}
            if(hero==3){
                int firstFrame,nextFrame;float firstPhase,nextPhase;
                if(!CC0Courier.Playback(motor,out firstPhase,out firstFrame)){Fail("External idle not initialized");yield break;}
                yield return null;yield return null;yield return new WaitForEndOfFrame();
                if(Time.timeScale!=0 || !CC0Courier.Playback(motor,out nextPhase,out nextFrame) || nextFrame<=firstFrame || nextPhase<=firstPhase){
                    Fail("Depot idle did not advance on unscaled time");yield break;
                }
            }
            run.BeginRun();bool sent=false;bool captured=false;float peak=0;float limit=Time.realtimeSinceStartup+100;
            while(run.Live&&Time.realtimeSinceStartup<limit){
                if(gadget==GadgetKind.Magnet&&!sent){sent=motor.ProofCommand(Gesture.Left);}
                if(gadget==GadgetKind.JetShoes&&!sent&&motor.Distance>=14){sent=motor.ProofCommand(Gesture.Jump);}
                peak=Mathf.Max(peak,motor.transform.position.y);
                bool shot=gadget==GadgetKind.Magnet?run.MagnetCharges>=2&&motor.Distance>=31:
                          gadget==GadgetKind.Shield?run.ShieldBlocks==1&&motor.Distance>=58:
                          run.GadgetActive&&motor.transform.position.y>1.82f;
                if(shot&&!captured){yield return new WaitForEndOfFrame();
                    if(hero==3){
                        var skin=motor.GetComponentInChildren<CC0Courier>();
                        var renderer=skin?skin.GetComponent<SkinnedMeshRenderer>():null;
                        Vector3 lh,lt,rh,rt;
                        if(!renderer||!renderer.enabled||renderer.forceRenderingOff||!renderer.sharedMesh||renderer.sharedMesh.vertexCount<1000||
                           !CC0Courier.Foot(motor,true,out lh,out lt)||!CC0Courier.Foot(motor,false,out rh,out rt)||
                           (lh-lt).sqrMagnitude<.0001f||(rh-rt).sqrMagnitude<.0001f){
                            Fail("CC0 hero lacks a live skinned mesh or foot rig");yield break;
                        }
                    }
                    if(!Save(folder,image))yield break;captured=true;
                    if(hero==3){
                        float scale=Time.timeScale;bool old=RealtimeShadowRig.Wanted;Time.timeScale=0;
                        try{
                            RealtimeShadowRig.SetWanted(false);yield return null;yield return new WaitForEndOfFrame();
                            if(!Save(folder,"16-canyon-shadows-off.png"))yield break;
                            RealtimeShadowRig.SetWanted(true);yield return null;yield return new WaitForEndOfFrame();
                            if(!RealtimeShadowRig.Active){Fail("Ultra realtime shadows unavailable in capture player");yield break;}
                            if(!Save(folder,"17-canyon-shadows-on.png"))yield break;
                        }finally{Time.timeScale=scale;RealtimeShadowRig.SetWanted(old);}
                    }}
                if(gadget==GadgetKind.Magnet&&motor.Distance>=35 || gadget==GadgetKind.JetShoes&&motor.Distance>=33)break;
                if(gadget==GadgetKind.Shield&&motor.Distance>EncounterPlan.Z(1)+3){Fail("Shield incorrectly saved a second hit");yield break;}
                yield return null;
            }
            if(!captured || gadget==GadgetKind.Shield&&(run.Phase!=RunPhase.Crashed||run.HitKind!=HazardKind.Beam||run.BlocksBroken!=0) ||
               gadget==GadgetKind.Magnet&&(run.MagnetCharges<2||run.Dashing||motor.Lane!=-1) ||
               gadget==GadgetKind.JetShoes&&(peak<2.10f||run.Dashing||motor.Distance<33)){
                Fail("Frontier physical gadget proof failed: "+gadget+", distance="+motor.Distance+", peak="+peak+", hits="+run.ShieldBlocks+", magnetic="+run.MagnetCharges);yield break;
            }
            if(run.Live)run.PauseRun();
            if(hero==3){
                yield return new WaitForEndOfFrame();float firstPhase,nextPhase;int firstFrame,nextFrame;
                if(!CC0Courier.Playback(motor,out firstPhase,out firstFrame)){Fail("External pause rig not present");yield break;}
                yield return null;yield return null;yield return new WaitForEndOfFrame();
                if(run.Phase!=RunPhase.Paused||!CC0Courier.Playback(motor,out nextPhase,out nextFrame)||nextFrame!=firstFrame||!Mathf.Approximately(firstPhase,nextPhase)){
                    Fail("External rig evaluated while run paused");yield break;
                }
            }
            run.ToDepot();yield return null;yield return null;
            if(!RunSession.Current||RunSession.Current.Phase!=RunPhase.Ready||PresentationSelection.Theme!=theme){Fail("Frontier depot state lost");yield break;}
            frontierOK=true;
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
        bool Save(string folder,string name,System.Func<Texture2D,bool> verifyFrame=null){
            Texture2D image=null;
            try {
                image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);image.Apply(false,false);
                if(verifyFrame!=null&&!verifyFrame(image)){Fail("Framebuffer verification failed for "+name);return false;}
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
