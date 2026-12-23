using System;
using System.IO;
using System.Text;
using UnityEngine;
namespace NeonExpress {
    // Genuine CC0 Universal Base Characters mesh + retargeted Standard animation samples.
    // The skinned character never owns movement, collision, score or the selected hero.
    [DefaultExecutionOrder(55)]
    public sealed class CC0Courier : MonoBehaviour {
        sealed class Clip {
            public float Duration;public int Frames;public Vector3[] Pos;public Quaternion[] Rot;public float[] Min,Max;
        }
        struct Anchor {
            public int I0,I1,I2,I3;
            public Vector4 P0,P1,P2,P3;
        }
        sealed class Data {
            public string[] Names;public int[] Parent;public Vector3[] RestPos,RestScale;public Quaternion[] RestRot;public Matrix4x4[] Bind;
            public int[] Feet,Contacts;public Vector3[] FootPoint;public Mesh[] Lod;public Clip[] Clips;public Anchor[][] Anchors;
        }
        static Data cached;static bool failed;static CC0Courier lastActive;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){cached=null;failed=false;lastActive=null;}
        static string ReadString(BinaryReader r){
            int n=r.ReadInt32();if(n<1||n>128)throw new InvalidDataException("Vector name");var b=r.ReadBytes(n);if(b.Length!=n)throw new EndOfStreamException();return Encoding.UTF8.GetString(b);
        }
        static float F(BinaryReader r){float x=r.ReadSingle();if(float.IsNaN(x)||float.IsInfinity(x))throw new InvalidDataException("Vector non-finite value");return x;}
        static Vector3 V(BinaryReader r)=>new Vector3(F(r),F(r),F(r));
        static Quaternion Q(BinaryReader r)=>new Quaternion(F(r),F(r),F(r),F(r)).normalized;
        static Data Load(){
            if(cached!=null)return cached;if(failed)return null;
            var asset=Resources.Load<TextAsset>("VectorCourier");if(!asset){failed=true;return null;}
            var d=new Data();Mesh[] made=null;
            try{
                using(var r=new BinaryReader(new MemoryStream(asset.bytes))){
                    if(r.ReadInt32()!=0x56435431)throw new InvalidDataException("Vector magic");
                    int nb=r.ReadInt32();if(nb!=65)throw new InvalidDataException("Vector joint count");
                    d.Names=new string[nb];d.Parent=new int[nb];d.RestPos=new Vector3[nb];d.RestScale=new Vector3[nb];d.RestRot=new Quaternion[nb];d.Bind=new Matrix4x4[nb];
                    for(int i=0;i<nb;i++){
                        d.Names[i]=ReadString(r);int parent=r.ReadInt32();if(parent>=i||parent< -1)throw new InvalidDataException("Vector hierarchy");
                        d.Parent[i]=parent;d.RestPos[i]=V(r);d.RestRot[i]=Q(r);d.RestScale[i]=V(r);
                        var m=new Matrix4x4();for(int y=0;y<4;y++)for(int x=0;x<4;x++)m[y,x]=F(r);d.Bind[i]=m;
                    }
                    string[] contacts={"pelvis","spine_03","neck_01","Head","thigh_l","thigh_r","calf_l","calf_r","foot_l","foot_r","upperarm_l","upperarm_r","lowerarm_l","lowerarm_r","hand_l","hand_r"};
                    d.Contacts=new int[contacts.Length];for(int i=0;i<contacts.Length;i++){d.Contacts[i]=Array.IndexOf(d.Names,contacts[i]);if(d.Contacts[i]<0)throw new InvalidDataException("Vector contact rig");}
                    d.Feet=new int[4];d.FootPoint=new Vector3[4];
                    for(int i=0;i<4;i++){d.Feet[i]=r.ReadInt32();if(d.Feet[i]<0||d.Feet[i]>=nb)throw new InvalidDataException("Vector foot");d.FootPoint[i]=V(r);}
                    if(r.ReadInt32()!=2)throw new InvalidDataException("Vector LOD count");made=d.Lod=new Mesh[2];
                    for(int lod=0;lod<2;lod++){
                        int nv=r.ReadInt32(),ni=r.ReadInt32();
                        if(nv<1000||nv>20000||ni<3000||ni>120000||ni%3!=0)throw new InvalidDataException("Vector mesh bounds");
                        var vertices=new Vector3[nv];var normals=new Vector3[nv];var colors=new Color32[nv];var weights=new BoneWeight[nv];var index=new int[ni];
                        for(int i=0;i<nv;i++){
                            vertices[i]=V(r);normals[i]=V(r);colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                            var b=new BoneWeight{boneIndex0=r.ReadByte(),boneIndex1=r.ReadByte(),boneIndex2=r.ReadByte(),boneIndex3=r.ReadByte(),weight0=F(r),weight1=F(r),weight2=F(r),weight3=F(r)};
                            if(b.boneIndex0>=nb||b.boneIndex1>=nb||b.boneIndex2>=nb||b.boneIndex3>=nb||b.weight0<b.weight1||b.weight1<b.weight2||b.weight2<b.weight3||b.weight3<0||Mathf.Abs(b.weight0+b.weight1+b.weight2+b.weight3-1)>.002f)throw new InvalidDataException("Vector weights");weights[i]=b;
                        }
                        for(int i=0;i<ni;i++){int j=r.ReadInt32();if(j<0||j>=nv)throw new InvalidDataException("Vector index");index[i]=j;}
                        var mesh=new Mesh{name="Vector CC0 / "+(lod==0?"Ultra":"Balanced"),hideFlags=HideFlags.DontSave};
                        made[lod]=mesh;mesh.vertices=vertices;mesh.normals=normals;mesh.colors32=colors;mesh.boneWeights=weights;mesh.bindposes=d.Bind;
                        mesh.SetTriangles(index,0);mesh.bounds=new Bounds(Vector3.up*.90f,new Vector3(2.5f,2.7f,2.8f));mesh.UploadMeshData(true);
                    }
                    string[] expected={"Idle_Loop","Sprint_Loop","Jump_Start","Jump_Loop","Jump_Land","Roll"};
                    if(r.ReadInt32()!=expected.Length)throw new InvalidDataException("Vector clip count");d.Clips=new Clip[expected.Length];
                    for(int k=0;k<expected.Length;k++){
                        if(ReadString(r)!=expected[k])throw new InvalidDataException("Vector clip identity");
                        float dur=F(r);int frames=r.ReadInt32();if(dur<=0||dur>4||frames<2||frames>150)throw new InvalidDataException("Vector animation bounds");
                        var clip=new Clip{Duration=dur,Frames=frames,Pos=new Vector3[frames*nb],Rot=new Quaternion[frames*nb],Min=new float[frames],Max=new float[frames]};
                        for(int j=0;j<clip.Pos.Length;j++){clip.Pos[j]=V(r);clip.Rot[j]=Q(r);}
                        for(int j=0;j<frames;j++){clip.Min[j]=F(r);clip.Max[j]=F(r);if(clip.Max[j]<=clip.Min[j])throw new InvalidDataException("Vector posed bounds");}
                        d.Clips[k]=clip;
                    }
                    if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Vector trailing data");
                }
                LoadAnchors(d);cached=d;return d;
            }catch(Exception e){if(made!=null)foreach(var m in made)if(m)Destroy(m);failed=true;Debug.LogError("Vector CC0 unavailable: "+e.Message);return null;}
        }
        static Vector4 WeightedBind(Matrix4x4 bind,Vector3 position,float weight)
            =>(bind*new Vector4(position.x,position.y,position.z,1))*weight;
        static void LoadAnchors(Data d){
            var asset=Resources.Load<TextAsset>("VectorCourierAnchors");if(!asset)throw new InvalidDataException("Vector control anchors absent");
            using(var r=new BinaryReader(new MemoryStream(asset.bytes))){
                if(r.ReadInt32()!=0x56434131||r.ReadInt32()!=d.Lod.Length)throw new InvalidDataException("Vector anchor header");
                d.Anchors=new Anchor[d.Lod.Length][];
                for(int lod=0;lod<d.Lod.Length;lod++){
                    int nv=r.ReadInt32(),n=r.ReadInt32();if(nv!=d.Lod[lod].vertexCount||n<6||n>500)throw new InvalidDataException("Vector anchor bounds");
                    var a=new Anchor[n];d.Anchors[lod]=a;
                    for(int i=0;i<n;i++){
                        Vector3 p=V(r);int i0=r.ReadByte(),i1=r.ReadByte(),i2=r.ReadByte(),i3=r.ReadByte();
                        float w0=F(r),w1=F(r),w2=F(r),w3=F(r);
                        if(i0>=d.Bind.Length||i1>=d.Bind.Length||i2>=d.Bind.Length||i3>=d.Bind.Length||w0<w1||w1<w2||w2<w3||w3<0||Mathf.Abs(w0+w1+w2+w3-1)>.002f)throw new InvalidDataException("Vector anchor skin");
                        a[i]=new Anchor{I0=i0,I1=i1,I2=i2,I3=i3,P0=WeightedBind(d.Bind[i0],p,w0),P1=WeightedBind(d.Bind[i1],p,w1),P2=WeightedBind(d.Bind[i2],p,w2),P3=WeightedBind(d.Bind[i3],p,w3)};
                    }
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Vector anchor trailing data");
            }
        }
        Matrix4x4[] localSkeleton;
        static float AnchorY(Matrix4x4 m,Vector4 p)=>m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13*p.w;
        void ActualBounds(ref float min,ref float max){
            // Exact skinning on a tiny offline-selected subset of original weighted vertices.
            // Matrix evaluation stays in rig-local space: no world transforms or BakeMesh.
            for(int i=0;i<joints.Length;i++){
                var m=Matrix4x4.TRS(lastPos[i],lastRot[i],data.RestScale[i]);
                localSkeleton[i]=data.Parent[i]<0?m:localSkeleton[data.Parent[i]]*m;
            }
            min=float.PositiveInfinity;max=float.NegativeInfinity;
            foreach(var a in data.Anchors[lastLod]){
                float y=AnchorY(localSkeleton[a.I0],a.P0)+AnchorY(localSkeleton[a.I1],a.P1)+AnchorY(localSkeleton[a.I2],a.P2)+AnchorY(localSkeleton[a.I3],a.P3);
                min=Mathf.Min(min,y);max=Mathf.Max(max,y);
            }
            // Small symmetric safety margin for finite offline sampling.
            min-=.002f;max+=.002f;
        }
        RunnerMotor runner;Data data;Transform[] joints;Vector3[] lastPos,fromPos;Quaternion[] lastRot,fromRot;
        SkinnedMeshRenderer skin;int lastLod=-1,mode=-1,frameId;float phase,transition,priorMin,priorMax,fromMin,fromMax,landing;
        bool wasGrounded=true,initialized;
        public static bool Apply(RunnerMotor runner,bool visible){
            if(!runner)return false;
            var current=runner.GetComponentInChildren<CC0Courier>(true);
            if(!visible){if(current)current.gameObject.SetActive(false);if(lastActive==current)lastActive=null;return true;}
            if(current){current.gameObject.SetActive(true);if(current.initialized)lastActive=current;return current.initialized;}
            var d=Load();var material=Resources.Load<Material>("SolarHero");if(d==null||!material)return false;
            var root=new GameObject("Вектор / CC0 courier");root.transform.SetParent(runner.transform,false);root.SetActive(false);
            try{
                current=root.AddComponent<CC0Courier>();current.Initialize(runner,d,material);root.SetActive(true);current.Tick(0);lastActive=current;return true;
            }catch(Exception e){Debug.LogError("Vector CC0 construction failed: "+e.Message);Destroy(root);return false;}
        }
        void Initialize(RunnerMotor motor,Data d,Material material){
            runner=motor;data=d;int nb=d.Names.Length;joints=new Transform[nb];lastPos=new Vector3[nb];fromPos=new Vector3[nb];lastRot=new Quaternion[nb];fromRot=new Quaternion[nb];localSkeleton=new Matrix4x4[nb];
            for(int i=0;i<nb;i++){
                var b=new GameObject(d.Names[i]).transform;b.SetParent(d.Parent[i]<0?transform:joints[d.Parent[i]],false);
                b.localPosition=d.RestPos[i];b.localRotation=d.RestRot[i];b.localScale=d.RestScale[i];joints[i]=b;lastPos[i]=fromPos[i]=d.RestPos[i];lastRot[i]=fromRot[i]=d.RestRot[i];
            }
            skin=gameObject.AddComponent<SkinnedMeshRenderer>();skin.bones=joints;skin.rootBone=joints[0];skin.sharedMaterial=material;skin.quality=SkinQuality.Bone4;
            skin.localBounds=new Bounds(Vector3.up*.9f,new Vector3(2.5f,2.7f,2.8f));skin.updateWhenOffscreen=false;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;skin.receiveShadows=true;initialized=true;SetLod();
        }
        void SetLod(){int lod=VisualProfile.Ultra?0:1;if(lastLod==lod)return;skin.sharedMesh=data.Lod[lod];lastLod=lod;}
        void OnDisable(){if(lastActive==this)lastActive=null;}
        void OnDestroy(){if(lastActive==this)lastActive=null;}
        void LateUpdate(){
            if(!initialized)return;
            var session=RunSession.Current;
            if(session&&(session.Phase==RunPhase.Paused||session.Phase==RunPhase.Crashed)){SetLod();return;}
            float dt=session&&session.Phase==RunPhase.Ready?Mathf.Min(.10f,Time.unscaledDeltaTime):Time.deltaTime;
            if(dt>0){Tick(dt);frameId++;}
        }
        void Tick(float dt){
            SetLod();var session=RunSession.Current;bool ready=session&&session.Phase==RunPhase.Ready;
            bool grounded=runner.IsGrounded;
            if(grounded&&!wasGrounded)landing=.24f;else landing=Mathf.Max(0,landing-dt);
            int next=ready?0:runner.IsSliding?5:!grounded?(runner.VerticalSpeed>1.3f?2:3):landing>0?4:1;
            if(mode!=next){
                for(int i=0;i<joints.Length;i++){fromPos[i]=lastPos[i];fromRot[i]=lastRot[i];}
                fromMin=priorMin;fromMax=priorMax;
                transition=mode<0?1:0;phase=0;mode=next;
            }
            wasGrounded=grounded;
            Clip clip=data.Clips[mode];
            float rate=mode==1?Mathf.Clamp(runner.ForwardSpeed/13f,.75f,1.8f):1;
            phase+=dt*rate;transition=Mathf.Min(1,transition+dt*12);
            float fraction;
            switch(mode){
                case 0:case 1:case 3:fraction=Mathf.Repeat(phase,clip.Duration)/clip.Duration;break;
                case 2:fraction=Mathf.Lerp(.54f,1,Mathf.Clamp01(phase/.20f));break;
                case 4:fraction=Mathf.Clamp01(phase/.24f)*.38f;break;
                case 5:fraction=Mathf.Lerp(.27f,.76f,Mathf.Clamp01(phase/.72f));break;
                default:fraction=0;break;
            }
            float sample=fraction*(clip.Frames-1);int a=Mathf.FloorToInt(sample),b=Mathf.Min(a+1,clip.Frames-1);float blend=sample-a;
            int count=joints.Length;
            for(int i=0;i<count;i++){
                Vector3 p=Vector3.Lerp(clip.Pos[a*count+i],clip.Pos[b*count+i],blend);
                Quaternion q=Quaternion.Slerp(clip.Rot[a*count+i],clip.Rot[b*count+i],blend);
                lastPos[i]=joints[i].localPosition=Vector3.Lerp(fromPos[i],p,transition);
                lastRot[i]=joints[i].localRotation=Quaternion.Slerp(fromRot[i],q,transition);
            }
            priorMin=Mathf.Lerp(fromMin,Mathf.Lerp(clip.Min[a],clip.Min[b],blend),transition);
            priorMax=Mathf.Lerp(fromMax,Mathf.Lerp(clip.Max[a],clip.Max[b],blend),transition);
            // Interpolating the extrema of two animations is geometrically wrong during
            // a blend. Use real weighted control vertices there, and throughout the roll.
            if(transition<1||mode==5)ActualBounds(ref priorMin,ref priorMax);
            // Real slide capsule remains authoritative: tuck source Roll to within the
            // existing 0.82 m height. No physics/root-motion displacement is introduced.
            float scale=mode==5?Mathf.Min(1,.80f/Mathf.Max(.20f,priorMax-priorMin)):1;
            transform.localScale=new Vector3(1,scale,1);
            transform.localPosition=Vector3.up*(.006f-priorMin*scale);
        }
        public static bool ContactPoint(RunnerMotor runner,int part,out Vector3 point){
            point=Vector3.zero;var c=lastActive;
            if(!runner||!c||c.runner!=runner||!c.initialized||!c.gameObject.activeInHierarchy||part<0||part>=c.data.Contacts.Length)return false;
            point=c.joints[c.data.Contacts[part]].position;return true;
        }
        // Optional QA reads actual applied pose time, not Time.time or synthetic movement.
        public static bool Playback(RunnerMotor runner,out float phaseTime,out int appliedFrameId){
            phaseTime=0;appliedFrameId=0;var c=lastActive;
            if(!runner||!c||c.runner!=runner||!c.initialized||!c.gameObject.activeInHierarchy)return false;
            phaseTime=c.phase;appliedFrameId=c.frameId;return true;
        }
        public static bool Foot(RunnerMotor runner,bool left,out Vector3 heel,out Vector3 toe){
            heel=toe=Vector3.zero;if(!runner)return false;
            var c=lastActive;if(!c||c.runner!=runner||!c.initialized||!c.gameObject.activeInHierarchy)return false;
            int p=left?0:2;heel=c.joints[c.data.Feet[p]].TransformPoint(c.data.FootPoint[p]);toe=c.joints[c.data.Feet[p+1]].TransformPoint(c.data.FootPoint[p+1]);return true;
        }
    }
}
