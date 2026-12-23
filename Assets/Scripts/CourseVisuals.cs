using UnityEngine;
namespace NeonExpress {
    // Fixed pickup/branch/dash/shard pools. No per-frame object allocation or material clones.
    public sealed class CourseVisuals:MonoBehaviour{
        const int Capacity=HazardCourse.Capacity;
        readonly GameObject[,] cells=new GameObject[Capacity,EncounterPlan.ChargeSlots];
        readonly GameObject[] gates=new GameObject[2],shards=new GameObject[8];
        readonly Vector3[] shardVel=new Vector3[8];
        Mesh chargeMesh,leftMesh,rightMesh,dashMesh,shardMesh;
        RunnerMotor runner;GameObject dash;float burst;
        public void Initialize(RunnerMotor motor,Material city){
            runner=motor;chargeMesh=SignalGeometry.Charge().Mesh("NX energy cell");leftMesh=SignalGeometry.Gate(false).Mesh("NX safe lane");rightMesh=SignalGeometry.Gate(true).Mesh("NX risk lane");dashMesh=SignalGeometry.Dash().Mesh("NX ion trail");shardMesh=SignalGeometry.Burst().Mesh("NX shattered plate");
            for(int i=0;i<Capacity;i++)for(int j=0;j<EncounterPlan.ChargeSlots;j++)cells[i,j]=Visual("Charge "+i+" / "+j,chargeMesh,city);
            gates[0]=Visual("Left: safe",leftMesh,city);gates[1]=Visual("Right: risk",rightMesh,city);
            dash=Visual("Dash ion ribbons",dashMesh,city);
            for(int i=0;i<shards.Length;i++)shards[i]=Visual("Shattered block shard "+i,shardMesh,city);
            runner.BlockBroken+=OnBroken;runner.Rebased+=Rebase;Refresh();
        }
        GameObject Visual(string name,Mesh mesh,Material mat){
            var obj=new GameObject(name);obj.SetActive(false);obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var rnd=obj.AddComponent<MeshRenderer>();rnd.sharedMaterial=mat;
            rnd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rnd.receiveShadows=false;
            return obj;
        }
        void SetVisible(GameObject g,bool value){if(g.activeSelf!=value)g.SetActive(value);}
        void OnBroken(HazardMarker marker){
            burst=.48f;Vector3 p=marker.transform.position;
            for(int i=0;i<shards.Length;i++){
                float sign=i%2==0?-1:1,band=i/2;
                var obj=shards[i];obj.transform.position=p+new Vector3(sign*(.28f+.13f*band),.65f+.81f*band,0);
                obj.transform.localScale=Vector3.one*(1.15f+.13f*band);obj.transform.rotation=Quaternion.Euler(35*i,29*i,13*i);
                shardVel[i]=new Vector3(sign*(2.9f+.38f*band),1.2f+.38f*band,2.4f+.55f*band);SetVisible(obj,true);
            }
        }
        void Rebase(float shift){for(int i=0;i<shards.Length;i++)if(shards[i].activeSelf)shards[i].transform.position-=Vector3.forward*shift;}
        public void Refresh(){
            var session=RunSession.Current;if(!runner||!session)return;
            double distance=runner.Distance,offset=distance-runner.transform.position.z;
            int first=HazardCourse.FirstPooledRow(distance);
            for(int i=0;i<Capacity;i++){
                int row=first+i,slot=row%Capacity;RouteKind route=session.RouteForRow(row);
                for(int j=0;j<EncounterPlan.ChargeSlots;j++){
                    ChargeSpec charge;bool present=EncounterPlan.TryCharge(row,j,route,out charge)&&!session.IsChargeCollected(row,j)&&charge.Z>distance-2;
                    GameObject obj=cells[slot,j];SetVisible(obj,present);if(!present)continue;
                    float phase=row*.71f+j*1.7f;
                    obj.transform.position=RouteRibbon.ToWorld(charge.Lane*RunnerMotor.LaneWidth,.88f+.075f*Mathf.Sin(Time.time*3.1f+phase),(float)(charge.Z-offset));
                    obj.transform.rotation=Quaternion.Euler(0,Time.time*95+phase*41,8*Mathf.Sin(Time.time*2+phase));
                }
            }
            float fork=EncounterPlan.ForkZ(session.NextForkIndex);
            for(int i=0;i<2;i++){
                bool show=fork-distance<=115&&fork-distance>=-2;SetVisible(gates[i],show);
                if(show)gates[i].transform.position=RouteRibbon.ToWorld((i*2-1)*RunnerMotor.LaneWidth,0,(float)(fork-offset));
            }
            bool showDash=session.Dashing&&session.Phase!=RunPhase.Crashed;SetVisible(dash,showDash);
            if(showDash){dash.transform.position=runner.transform.position;dash.transform.rotation=runner.transform.rotation;dash.transform.localScale=new Vector3(1,runner.IsSliding?.6f:1,1+.6f*(1-session.Dash01));}
            if(burst>0){float dt=Time.deltaTime;burst=Mathf.Max(0,burst-dt);
                for(int i=0;i<shards.Length;i++){
                    var g=shards[i];g.transform.position+=shardVel[i]*dt;shardVel[i]+=Vector3.down*(9*dt);
                    g.transform.Rotate(260*dt,190*dt,310*dt);g.transform.localScale=Vector3.one*Mathf.Max(.08f,(burst/.48f)*(1.15f+.13f*(i/2)));
                    if(burst<=0)SetVisible(g,false);
                }
            }
        }
        void OnDestroy(){
            if(runner){runner.BlockBroken-=OnBroken;runner.Rebased-=Rebase;}
            if(chargeMesh)Destroy(chargeMesh);if(leftMesh)Destroy(leftMesh);if(rightMesh)Destroy(rightMesh);if(dashMesh)Destroy(dashMesh);if(shardMesh)Destroy(shardMesh);
        }
    }
}
