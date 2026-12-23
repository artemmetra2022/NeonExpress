using UnityEngine;
namespace NeonExpress {
    // Fixed pickup/branch/dash/shard pools. No per-frame object allocation or material clones.
    public sealed class CourseVisuals:MonoBehaviour{
        const int Capacity=HazardCourse.Capacity;
        readonly GameObject[,] cells=new GameObject[Capacity,EncounterPlan.ChargeSlots];
        readonly GameObject[] gates=new GameObject[2],shards=new GameObject[8];
        readonly Vector3[] shardVel=new Vector3[8];
        Mesh chargeMesh,leftMesh,rightMesh,dashMesh,shardMesh,shieldMesh,shoeMesh;
        RunnerMotor runner;GameObject dash,shieldPulse,shoeJets;float burst,shieldFlash;
        int previousShieldBlocks;
        static Mesh GadgetMesh(bool shield){
            var v=new System.Collections.Generic.List<Vector3>();
            var c=new System.Collections.Generic.List<Color32>();
            var indices=new System.Collections.Generic.List<int>();
            Color32 cyan=new Color32(54,245,219,255),gold=new Color32(255,182,65,255),white=new Color32(212,255,247,255);
            System.Action<Vector3,Vector3,Vector3,Color32> tri=(a,b,d,col)=>{
                int k=v.Count;v.Add(a);v.Add(b);v.Add(d);c.Add(col);c.Add(col);c.Add(col);
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                // Separate vertices for back faces: shared opposing normals cancel.
                v.Add(d);v.Add(b);v.Add(a);c.Add(col);c.Add(col);c.Add(col);
                indices.Add(k+3);indices.Add(k+4);indices.Add(k+5);
            };
            if(shield){
                for(int i=0;i<16;i++){
                    float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;
                    Vector3 p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),q=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                    tri(p*.72f,p*.62f,q*.62f,cyan);tri(p*.72f,q*.62f,q*.72f,cyan);
                    tri(p*.72f+Vector3.up*.38f,q*.72f+Vector3.up*.38f,p*.62f+Vector3.up*.38f,white);
                    tri(q*.72f+Vector3.up*.38f,q*.62f+Vector3.up*.38f,p*.62f+Vector3.up*.38f,white);
                }
            }else{
                for(int side=-1;side<=1;side+=2){
                    float x=side*.19f;
                    Vector3 root=new Vector3(x,.12f,-.08f),tip=new Vector3(x,-.57f,-.27f);
                    tri(root+Vector3.left*.09f,root+Vector3.right*.09f,tip,gold);
                    tri(root+Vector3.forward*.07f,root+Vector3.back*.07f,tip,gold);
                    tri(root+Vector3.left*.04f,root+Vector3.right*.04f,tip+Vector3.up*.22f,white);
                }
            }
            var m=new Mesh{name=shield?"NX shield pulse":"NX shoe thrust",hideFlags=HideFlags.DontSave};
            m.SetVertices(v);m.SetColors(c);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();m.UploadMeshData(true);return m;
        }
        public void Initialize(RunnerMotor motor,Material city){
            runner=motor;chargeMesh=SignalGeometry.Charge().Mesh("NX energy cell");leftMesh=SignalGeometry.Gate(false).Mesh("NX safe lane");rightMesh=SignalGeometry.Gate(true).Mesh("NX risk lane");dashMesh=SignalGeometry.Dash().Mesh("NX ion trail");shardMesh=SignalGeometry.Burst().Mesh("NX shattered plate");
            for(int i=0;i<Capacity;i++)for(int j=0;j<EncounterPlan.ChargeSlots;j++)cells[i,j]=Visual("Charge "+i+" / "+j,chargeMesh,city);
            gates[0]=Visual("Left: safe",leftMesh,city);gates[1]=Visual("Right: risk",rightMesh,city);
            dash=Visual("Dash ion ribbons",dashMesh,city);
            shieldMesh=GadgetMesh(true);shoeMesh=GadgetMesh(false);
            shieldPulse=Visual("Shield impact rings",shieldMesh,city);
            shoeJets=Visual("Jet shoes thrust",shoeMesh,city);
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
            bool magnet=session.Gadget==GadgetKind.Magnet&&session.GadgetActive&&session.Live;
            Vector3 foot=runner.transform.position,track=magnet?RouteRibbon.ToTrack(foot):Vector3.zero;
            int first=HazardCourse.FirstPooledRow(distance);
            for(int i=0;i<Capacity;i++){
                int row=first+i,slot=row%Capacity;RouteKind route=session.RouteForRow(row);
                for(int j=0;j<EncounterPlan.ChargeSlots;j++){
                    ChargeSpec charge;bool present=EncounterPlan.TryCharge(row,j,route,out charge)&&!session.IsChargeCollected(row,j)&&charge.Z>distance-2;
                    GameObject obj=cells[slot,j];SetVisible(obj,present);if(!present)continue;
                    float phase=row*.71f+j*1.7f;
                    Vector3 position=RouteRibbon.ToWorld(charge.Lane*RunnerMotor.LaneWidth,.88f+.075f*Mathf.Sin(Time.time*3.1f+phase),(float)(charge.Z-offset));
                    if(magnet){
                        float ahead=(float)(charge.Z-distance),dx=charge.Lane*RunnerMotor.LaneWidth-track.x;
                        float centreY=foot.y+(runner.IsSliding?RunnerMotor.Sliding:RunnerMotor.Standing)*.5f;
                        float dy=centreY-.88f;
                        if(ahead>=0&&ahead<3.6f&&dx*dx+dy*dy<=GadgetState.MagnetRadius*GadgetState.MagnetRadius){
                            float pull=Mathf.SmoothStep(0,.66f,1-ahead/3.6f);
                            position=Vector3.Lerp(position,foot+Vector3.up*(centreY-foot.y),pull);
                        }
                    }
                    obj.transform.position=position;
                    obj.transform.rotation=Quaternion.Euler(0,Time.time*95+phase*41,8*Mathf.Sin(Time.time*2+phase));
                }
            }
            float fork=EncounterPlan.ForkZ(session.NextForkIndex);
            for(int i=0;i<2;i++){
                bool show=fork-distance<=115&&fork-distance>=-2;SetVisible(gates[i],show);
                if(show)gates[i].transform.position=RouteRibbon.ToWorld((i*2-1)*RunnerMotor.LaneWidth,0,(float)(fork-offset));
            }
            if(session.ShieldBlocks>previousShieldBlocks){previousShieldBlocks=session.ShieldBlocks;shieldFlash=.42f;}
            if(shieldFlash>0)shieldFlash=Mathf.Max(0,shieldFlash-Time.deltaTime);
            bool showShield=shieldFlash>0&&session.Phase!=RunPhase.Crashed;
            SetVisible(shieldPulse,showShield);
            if(showShield){
                float phase=1-shieldFlash/.42f;
                shieldPulse.transform.SetPositionAndRotation(foot+Vector3.up*.50f,runner.transform.rotation);
                shieldPulse.transform.localScale=Vector3.one*(1+phase*.85f);
            }
            bool jets=session.Gadget==GadgetKind.JetShoes&&session.GadgetActive&&session.Phase!=RunPhase.Crashed;
            SetVisible(shoeJets,jets);
            if(jets){
                shoeJets.transform.SetPositionAndRotation(foot,runner.transform.rotation);
                shoeJets.transform.localScale=new Vector3(1,.72f+.25f*Mathf.Sin(Time.time*18),1);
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
            if(shieldMesh)Destroy(shieldMesh);if(shoeMesh)Destroy(shoeMesh);
            if(chargeMesh)Destroy(chargeMesh);if(leftMesh)Destroy(leftMesh);if(rightMesh)Destroy(rightMesh);if(dashMesh)Destroy(dashMesh);if(shardMesh)Destroy(shardMesh);
        }
    }
}
