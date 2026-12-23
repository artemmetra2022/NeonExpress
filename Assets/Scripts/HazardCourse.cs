using UnityEngine;
namespace NeonExpress {
    // Fixed-size pool. Course rows live in absolute run distance, while the player and city
    // are periodically moved back by Cycle. There is no Instantiate/Destroy during the run.
    [DefaultExecutionOrder(35)] // after FollowCamera (30): use the camera that will actually render this frame
    public sealed class HazardCourse : MonoBehaviour{
        public const int Capacity=6;
        const int Lanes=3;
        public static int FirstPooledRow(double distance)=>System.Math.Max(0,(int)System.Math.Floor((distance-EncounterPlan.First)/EncounterPlan.Spacing)-1);
        public static float LocalZ(int row,double worldOffset)=>(float)(EncounterPlan.Z(row)-worldOffset);
        readonly GameObject[,] objects=new GameObject[Capacity,Lanes];
        readonly MeshRenderer[,] renderers=new MeshRenderer[Capacity,Lanes];
        readonly bool[,] beams=new bool[Capacity,Lanes],shadowOnly=new bool[Capacity,Lanes];
        readonly float[] rowZ=new float[Capacity],beamClearance=new float[Capacity];
        bool canyonWasActive;
        readonly MeshFilter[,] filters=new MeshFilter[Capacity,Lanes];
        readonly BoxCollider[,] solids=new BoxCollider[Capacity,Lanes];
        readonly HazardMarker[,] markers=new HazardMarker[Capacity,Lanes];
        readonly int[] tags=new int[Capacity];
        readonly RouteKind[] routeTags=new RouteKind[Capacity];
        readonly Mesh[] meshes=new Mesh[4];
        RunnerMotor runner;Camera view;float beamHalfWidth,beamHalfDepth;
        // The beam stays completely visible until BOTH the rear visual/collider envelope and
        // full player radius (+ 2.5cm margin from HazardFrame) have passed in world chainage.
        // Camera may still be behind/in the beam due to SmoothDamp. Keep shadow geometry only.
        public static bool PassedBeamOcclusion(RouteTheme theme,HazardKind kind,float yaw,float runnerZ,float cameraZ,float anchorZ,float halfWidth,float halfDepth){
            if(theme!=RouteTheme.Canyon||kind!=HazardKind.Beam)return false;
            return PassedBeamInterval(HazardFrame.DepthExtent(yaw,halfWidth,halfDepth),runnerZ,cameraZ,anchorZ);
        }
        static bool PassedBeamInterval(float clear,float runnerZ,float cameraZ,float anchorZ){
            float rear=clear-HazardFrame.Radius-.025f;
            return runnerZ-anchorZ>clear && cameraZ-anchorZ<rear+.025f;
        }
        
        bool initialized;
        double worldOffset;RouteTheme pooledTheme;
        public void Initialize(RunnerMotor runner,Material sharedCityMaterial){
            if(initialized)return;
            this.runner=runner;
            foreach(HazardKind k in new[]{HazardKind.Barrier,HazardKind.Beam,HazardKind.Block}){
                var draft=new HazardGeometry(k);
                Mesh mesh=new Mesh{name="Maintenance "+k,hideFlags=HideFlags.DontSave};
                mesh.SetVertices(draft.pos);mesh.SetNormals(draft.norm);mesh.SetColors(draft.colors);
                mesh.SetTriangles(draft.indices,0);mesh.RecalculateBounds();
                if(k==HazardKind.Beam){
                    Bounds b=mesh.bounds;Vector3 size=HazardGeometry.ColliderSize(k),center=HazardGeometry.ColliderCenter(k);
                    beamHalfWidth=Mathf.Max(Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x)),Mathf.Abs(center.x)+size.x*.5f);
                    beamHalfDepth=Mathf.Max(Mathf.Max(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z)),Mathf.Abs(center.z)+size.z*.5f);
                }
                mesh.UploadMeshData(true);meshes[(int)k]=mesh;
            }
            for(int i=0;i<Capacity;i++){
                tags[i]=int.MinValue;
                for(int c=0;c<Lanes;c++){
                    var obj=new GameObject("Course module "+i+" / "+(c-1));
                    obj.SetActive(false);obj.transform.SetParent(transform,false);objects[i,c]=obj;
                    filters[i,c]=obj.AddComponent<MeshFilter>();
                    var rend=obj.AddComponent<MeshRenderer>();renderers[i,c]=rend;rend.sharedMaterial=sharedCityMaterial;
                    rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;rend.receiveShadows=true;
                    var solid=obj.AddComponent<BoxCollider>();solid.isTrigger=false;solids[i,c]=solid;
                    markers[i,c]=obj.AddComponent<HazardMarker>();
                }
            }
            initialized=true;
            worldOffset=runner.Distance-runner.transform.position.z;pooledTheme=SceneStyle.Theme;
            runner.Rebased+=OnRebase;
            Refresh();
        }
        static void Pose(GameObject obj,int lane,float z,float yaw){
            obj.transform.SetPositionAndRotation(RouteRibbon.ToWorld(lane*RunnerMotor.LaneWidth,0,z),
                Quaternion.Euler(0,yaw,0));
        }
        float CacheRow(int slot,float z){
            float yaw=RouteRibbon.Yaw(z);rowZ[slot]=z;
            beamClearance[slot]=HazardFrame.DepthExtent(yaw,beamHalfWidth,beamHalfDepth);
            return yaw;
        }
        void SetShadowOnly(int slot,int lane,bool value){
            if(shadowOnly[slot,lane]==value)return;
            shadowOnly[slot,lane]=value;
            renderers[slot,lane].shadowCastingMode=value?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;
        }
        void Position(int slot,int row){
            float z=LocalZ(row,worldOffset),yaw=CacheRow(slot,z);
            for(int c=0;c<Lanes;c++)
                if(objects[slot,c].activeSelf)Pose(objects[slot,c],c-1,z,yaw);
        }
        void OnRebase(float shift){
            if(!initialized)return;
            // Shift every active solid synchronously, not as deferred LateUpdate graphics.
            // Recompute absolute distance mapping to avoid accumulating float error.
            worldOffset=runner.Distance-runner.transform.position.z;
            for(int i=0;i<Capacity;i++)
                if(tags[i]>=0)Position(i,tags[i]);
            Physics.SyncTransforms();
        }
        public void Refresh(){
            if(!initialized)return;
            double offset=runner.Distance-runner.transform.position.z;
            bool changed=false;
            // Safety for scene-local resets or teleports, without repositioning on every tiny roundoff.
            if(pooledTheme!=SceneStyle.Theme || System.Math.Abs(offset-worldOffset)>.10){
                pooledTheme=SceneStyle.Theme;
                worldOffset=offset;
                for(int i=0;i<Capacity;i++)if(tags[i]>=0)Position(i,tags[i]);
                changed=true;
            }
            // Keep at least one previous row, then the current row and 4 future rows.
            // At 13 m/s this is more than enough look-ahead; recycled behind by >58m.
            int first=FirstPooledRow(runner.Distance);
            {
                var session=RunSession.Current;
                for(int n=0;n<Capacity;n++){
                    int row=first+n,slot=row%Capacity;
                    RouteKind route=session?session.RouteForRow(row):RouteKind.Training;
                    if(tags[slot]==row&&routeTags[slot]==route)continue;
                    tags[slot]=row;routeTags[slot]=route;changed=true;
                    float z=LocalZ(row,worldOffset),yaw=CacheRow(slot,z);
                    for(int c=0;c<Lanes;c++){
                        GameObject obj=objects[slot,c];obj.SetActive(false);SetShadowOnly(slot,c,false);beams[slot,c]=false;
                        HazardKind k=EncounterPlan.At(row,c-1,route);
                        if(k==HazardKind.None||(session&&session.IsBroken(row,c-1)))continue;
                        markers[slot,c].Set(k,row,c-1);
                        filters[slot,c].sharedMesh=meshes[(int)k];
                        solids[slot,c].center=HazardGeometry.ColliderCenter(k);
                        solids[slot,c].size=HazardGeometry.ColliderSize(k);
                        Pose(obj,c-1,z,yaw);beams[slot,c]=k==HazardKind.Beam;
                        obj.SetActive(true);
                    }
                }
            }
            if(changed)Physics.SyncTransforms();
        }
        void Start(){view=Camera.main;} // cached once, no per-frame camera lookup
        void LateUpdate(){
            if(!initialized)return;
            if(SceneStyle.Theme!=RouteTheme.Canyon){
                if(canyonWasActive){
                    // Exactly one cached reset on leaving Canyon; no renderer/transform lookups on other maps.
                    canyonWasActive=false;
                    for(int i=0;i<Capacity;i++)for(int c=0;c<Lanes;c++)SetShadowOnly(i,c,false);
                }
                return;
            }
            canyonWasActive=true;
            if(!view||!runner)return;
            float z=runner.transform.position.z,cameraZ=view.transform.position.z;
            for(int i=0;i<Capacity;i++){
                // Yaw/projection are cached at row pose/recycle/rebase; no per-frame maths
                // or native transform lookup for pooled obstacles. The interval is identical
                // to PassedBeamOcclusion, including the rear-camera tolerance.
                bool between=PassedBeamInterval(beamClearance[i],z,cameraZ,rowZ[i]);
                for(int c=0;c<Lanes;c++){
                    if(!beams[i,c])continue;
                    SetShadowOnly(i,c,between&&objects[i,c].activeSelf);
                }
            }
        }
        void OnDestroy(){
            if(initialized&&runner)runner.Rebased-=OnRebase;
            for(int i=0;i<meshes.Length;i++)if(meshes[i])Destroy(meshes[i]);
        }
    }
}
