using UnityEngine;
namespace NeonExpress {
    // Fixed-size pool. Course rows live in absolute run distance, while the player and city
    // are periodically moved back by Cycle. There is no Instantiate/Destroy during the run.
    public sealed class HazardCourse : MonoBehaviour{
        public const int Capacity=6;
        const int Lanes=3;
        public static int FirstPooledRow(double distance)=>System.Math.Max(0,(int)System.Math.Floor((distance-EncounterPlan.First)/EncounterPlan.Spacing)-1);
        public static float LocalZ(int row,double worldOffset)=>(float)(EncounterPlan.Z(row)-worldOffset);
        readonly GameObject[,] objects=new GameObject[Capacity,Lanes];
        readonly MeshFilter[,] filters=new MeshFilter[Capacity,Lanes];
        readonly BoxCollider[,] solids=new BoxCollider[Capacity,Lanes];
        readonly HazardMarker[,] markers=new HazardMarker[Capacity,Lanes];
        readonly int[] tags=new int[Capacity];
        readonly RouteKind[] routeTags=new RouteKind[Capacity];
        readonly Mesh[] meshes=new Mesh[4];
        RunnerMotor runner;
        
        bool initialized;
        double worldOffset;
        public void Initialize(RunnerMotor runner,Material sharedCityMaterial){
            if(initialized)return;
            this.runner=runner;
            foreach(HazardKind k in new[]{HazardKind.Barrier,HazardKind.Beam,HazardKind.Block}){
                var draft=new HazardGeometry(k);
                Mesh mesh=new Mesh{name="Maintenance "+k,hideFlags=HideFlags.DontSave};
                mesh.SetVertices(draft.pos);mesh.SetNormals(draft.norm);mesh.SetColors(draft.colors);
                mesh.SetTriangles(draft.indices,0);mesh.RecalculateBounds();mesh.UploadMeshData(true);meshes[(int)k]=mesh;
            }
            for(int i=0;i<Capacity;i++){
                tags[i]=int.MinValue;
                for(int c=0;c<Lanes;c++){
                    var obj=new GameObject("Course module "+i+" / "+(c-1));
                    obj.SetActive(false);obj.transform.SetParent(transform,false);objects[i,c]=obj;
                    filters[i,c]=obj.AddComponent<MeshFilter>();
                    var rend=obj.AddComponent<MeshRenderer>();rend.sharedMaterial=sharedCityMaterial;
                    rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rend.receiveShadows=false;
                    var solid=obj.AddComponent<BoxCollider>();solid.isTrigger=false;solids[i,c]=solid;
                    markers[i,c]=obj.AddComponent<HazardMarker>();
                }
            }
            initialized=true;
            worldOffset=runner.Distance-runner.transform.position.z;
            runner.Rebased+=OnRebase;
            Refresh();
        }
        static void Pose(GameObject obj,int lane,float z){
            obj.transform.SetPositionAndRotation(RouteRibbon.ToWorld(lane*RunnerMotor.LaneWidth,0,z),
                Quaternion.Euler(0,RouteRibbon.Yaw(z),0));
        }
        void Position(int slot,int row){
            float z=LocalZ(row,worldOffset);
            for(int c=0;c<Lanes;c++)
                if(objects[slot,c].activeSelf)Pose(objects[slot,c],c-1,z);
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
            if(System.Math.Abs(offset-worldOffset)>.10){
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
                    for(int c=0;c<Lanes;c++){
                        GameObject obj=objects[slot,c];obj.SetActive(false);
                        HazardKind k=EncounterPlan.At(row,c-1,route);
                        if(k==HazardKind.None||(session&&session.IsBroken(row,c-1)))continue;
                        markers[slot,c].Set(k,row,c-1);
                        filters[slot,c].sharedMesh=meshes[(int)k];
                        solids[slot,c].center=HazardGeometry.ColliderCenter(k);
                        solids[slot,c].size=HazardGeometry.ColliderSize(k);
                        Pose(obj,c-1,LocalZ(row,worldOffset));
                        obj.SetActive(true);
                    }
                }
            }
            if(changed)Physics.SyncTransforms();
        }
        void OnDestroy(){
            if(initialized&&runner)runner.Rebased-=OnRebase;
            for(int i=0;i<meshes.Length;i++)if(meshes[i])Destroy(meshes[i]);
        }
    }
}
