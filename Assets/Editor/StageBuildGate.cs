using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NeonExpress.EditorChecks {
    public sealed class StageBuildGate:IProcessSceneWithReport {
        public int callbackOrder => 0;
        public void OnProcessScene(Scene scene,BuildReport report){
            if(report!=null && report.summary.platform==BuildTarget.Android && !PlayerSettings.Android.optimizedFramePacing)
                throw new BuildFailedException("Android Optimized Frame Pacing must be enabled for 30/60/120 targets.");
            if(scene.path!="Assets/Scenes/NeonExpress.unity")return;
            int runners=0,sections=0,cameras=0,huds=0,sessions=0;
            foreach(var root in scene.GetRootGameObjects()){
                sessions+=root.GetComponentsInChildren<RunSession>(true).Length;
                runners+=root.GetComponentsInChildren<RunnerMotor>(true).Length;
                cameras+=root.GetComponentsInChildren<FollowCamera>(true).Length;
                huds+=root.GetComponentsInChildren<TransitHud>(true).Length;
                sections+=root.GetComponentsInChildren<CitySection>(true).Length;
                foreach(var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true)){
                    if(!behaviour)throw new BuildFailedException("Missing behaviour in NeonExpress.unity");
                    var o=new SerializedObject(behaviour);var p=o.GetIterator();
                    while(p.NextVisible(true)){
                        if(p.propertyType==SerializedPropertyType.ObjectReference&&p.name!="m_Script"
                            &&p.objectReferenceValue==null&&p.type.StartsWith("PPtr",StringComparison.Ordinal))
                            throw new BuildFailedException("Unassigned "+behaviour.GetType().Name+"."+p.propertyPath);
                    }
                }
            }
            if(runners!=1||cameras!=1||huds!=1||sessions!=1||sections!=12)throw new BuildFailedException("Stage 3 hierarchy is incomplete");
            Debug.Log("[Neon Express] Stage 3: scene, components and serialized references verified.");
        }
    }
}
