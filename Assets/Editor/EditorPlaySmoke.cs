using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NeonExpress.EditorChecks {
    // Explicit entry point only. Hosted gameplay-preview verifies the Linux player separately.
    // Unity can reload the scripting domain on Play/Stop; use SessionState for progress.
    [InitializeOnLoad]
    public static class EditorPlaySmoke {
        const string Prefix="NeonExpress.EditPlay.", Stage=Prefix+"Stage", Deadline=Prefix+"Deadline",
            PauseUntil=Prefix+"PauseUntil", PausedM=Prefix+"PausedM", Prev=Prefix+"Prev", P="Assets/Scenes/NeonExpress.unity";
        static EditorPlaySmoke(){
            EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;
        }
        static float Clock=>(float)EditorApplication.timeSinceStartup;
        [MenuItem("Tools/Neon Express/Play Mode smoke test")]
        public static void Start(){
            if(EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetInt(Stage,0)!=0){Reject("Stop the running session first.");return;}
            if(Application.isBatchMode){
                if(SceneManager.GetActiveScene().path!=P)EditorSceneManager.OpenScene(P,OpenSceneMode.Single);
            }else if(SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().path!=P || SceneManager.GetActiveScene().isDirty){
                Reject("Open the saved NeonExpress scene by itself, then run this command again. No scene was changed.");return;
            }
            SessionState.SetFloat(Deadline,Clock+180);SessionState.SetInt(Stage,1);
            Debug.Log("[NX Editor Smoke] Entering Play Mode with the real bootstrap scene.");EditorApplication.EnterPlaymode();
        }
        static void Reject(string reason){Debug.LogError("[NX Editor Smoke] "+reason);if(Application.isBatchMode)EditorApplication.Exit(12);}
        static void Tick(){
            int s=SessionState.GetInt(Stage,0);if(s==0)return;
            if(s>=8){
                if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isPlaying)Finish(s==8);
                return;
            }
            if(Clock>SessionState.GetFloat(Deadline,0)){Done(false,"Timed out at stage "+s);return;}
            if(!EditorApplication.isPlaying)return;
            try{
                var run=RunSession.Current;var motor=UnityEngine.Object.FindFirstObjectByType<RunnerMotor>();
                if(!run||!motor)return;
                switch(s){
                    case 1:
                        if(run.Phase!=RunPhase.Ready){Done(false,"Expected Ready, got "+run.Phase);return;}
                        if(!run.TrySelectGadget(GadgetKind.None)){Done(false,"Cannot select neutral gear for baseline smoke");return;}
                        run.BeginRun();SessionState.SetInt(Stage,2);break;
                    case 2:
                        if(run.Phase==RunPhase.Paused)run.ResumeRun();
                        if(run.Phase!=RunPhase.Running){Done(false,"Could not run");return;}
                        if(motor.Distance<12)return;
                        run.PauseRun();SessionState.SetFloat(PausedM,(float)motor.Distance);SessionState.SetFloat(PauseUntil,Clock+.35f);
                        SessionState.SetInt(Stage,3);break;
                    case 3:
                        if(run.Phase!=RunPhase.Paused||Math.Abs(motor.Distance-SessionState.GetFloat(PausedM,-99))>.003){Done(false,"Pause did not freeze distance");return;}
                        if(Clock<SessionState.GetFloat(PauseUntil,0))return;run.ResumeRun();SessionState.SetInt(Stage,4);break;
                    case 4:
                        if(run.Phase==RunPhase.Paused)run.ResumeRun();
                        if(run.Phase==RunPhase.Running)return;
                        if(run.Phase!=RunPhase.Crashed||run.HitKind!=HazardKind.Barrier||run.EndDistance<52||run.EndDistance>56){
                            Done(false,"Incorrect first physical barrier: "+run.HitKind+" at "+run.EndDistance);return;
                        }
                        SessionState.SetInt(Prev,run.BestScore);run.RestartRun();SessionState.SetInt(Stage,5);break;
                    case 5:
                        if(run.Phase==RunPhase.Crashed)return; // async scene reload
                        if(run.Phase==RunPhase.Paused)run.ResumeRun();
                        if(run.Phase!=RunPhase.Running||motor.Distance>16||run.Energy01!=0||run.Combo!=0||run.BestScore<SessionState.GetInt(Prev,0)){
                            Done(false,"Reload did not reset the attempt or retain record");return;
                        }
                        if(motor.Distance<1)return;
                        Done(true,"Ready → run → pause/resume → first physical barrier → fresh moving restart");break;
                }
            }catch(Exception e){Done(false,e.ToString());}
        }
        static void Done(bool ok,string detail){
            int s=SessionState.GetInt(Stage,0);if(s==0||s>=8)return;
            SessionState.SetInt(Stage,ok?8:9);
            if(ok)Debug.Log("[NX Editor Smoke] PASS: "+detail);else Debug.LogError("[NX Editor Smoke] FAIL: "+detail);
            if(EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();
            else Finish(ok);
        }
        static void Changed(PlayModeStateChange change){
            int s=SessionState.GetInt(Stage,0);if(s==0)return;
            if(change==PlayModeStateChange.ExitingPlayMode&&s<8){
                SessionState.SetInt(Stage,9);Debug.LogError("[NX Editor Smoke] Test interrupted before completion.");
            }
            if(change==PlayModeStateChange.EnteredEditMode)Finish(SessionState.GetInt(Stage,0)==8);
        }
        static void Finish(bool ok){SessionState.EraseInt(Stage);if(Application.isBatchMode)EditorApplication.Exit(ok?0:12);}
    }
}
