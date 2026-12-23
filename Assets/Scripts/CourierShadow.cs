using UnityEngine;
namespace NeonExpress {
    // One dynamic draw call. Projected joint silhouette in Ultra, plus two separately
    // animated contact penumbrae in BOTH profiles. All vertices are clipped to the
    // physically curved road ribbon, not the old world-X straight road assumption.
    [DefaultExecutionOrder(65)]
    public sealed class CourierShadow:MonoBehaviour{
        const int Segments=16,Parts=14,Stride=1+2*Segments;
        RunnerPose rig;RunnerMotor runner;Transform[] joints=new Transform[11];Mesh mesh;MeshRenderer rendererRef;
        readonly Vector3[] highPos=new Vector3[Parts*Stride], lowPos=new Vector3[2*Stride];
        Vector3[] positions;int[] hiIdx,loIdx;bool lastUltra;
        readonly Color32[] highCol=new Color32[Parts*Stride],lowCol=new Color32[2*Stride];
        Color32[] colors;
        readonly Vector2[] rays=new Vector2[Segments];
        const float Ground=.006f;
        public static void Install(RunnerPose pose){
            if(!pose||pose.transform.root.GetComponentInChildren<CourierShadow>(true))return;
            var obj=new GameObject("Courier / projected shadow");obj.transform.SetParent(pose.transform.root,false);
            var controller=obj.AddComponent<CourierShadow>();controller.Init(pose);
        }
        void Init(RunnerPose pose){
            rig=pose;runner=pose.GetComponentInParent<RunnerMotor>();for(int i=0;i<11;i++)joints[i]=pose.HeroBone(i);
            var mat=Resources.Load<Material>("CourierShadow");
            if(!mat){enabled=false;return;}
            for(int i=0;i<Segments;i++){float angle=i*Mathf.PI*2/Segments;rays[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));}
            int[] tris=new int[Parts*Segments*9];int ti=0;
            for(int p=0;p<Parts;p++)for(int j=0;j<Segments;j++){
                int c=p*Stride,a=c+1+j,b=c+1+(j+1)%Segments;
                tris[ti++]=c;tris[ti++]=b;tris[ti++]=a;
                tris[ti++]=a;tris[ti++]=b;tris[ti++]=b+Segments;
                tris[ti++]=a;tris[ti++]=b+Segments;tris[ti++]=a+Segments;
            }
            mesh=new Mesh{name="Courier projected silhouette and planted-foot contacts",hideFlags=HideFlags.DontSave};
            mesh.MarkDynamic();hiIdx=tris;loIdx=new int[2*Segments*9];
            System.Array.Copy(tris,loIdx,loIdx.Length);Profile(VisualProfile.Ultra);
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            rendererRef=gameObject.AddComponent<MeshRenderer>();rendererRef.sharedMaterial=mat;
            rendererRef.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rendererRef.receiveShadows=false;
        }
        // Recreate the index buffer only on quality changes. Balanced has just the two contact outlines.
        void Profile(bool ultra){
            lastUltra=ultra;positions=ultra?highPos:lowPos;colors=ultra?highCol:lowCol;
            mesh.Clear();mesh.vertices=positions;mesh.colors32=colors;mesh.triangles=ultra?hiIdx:loIdx;
        }
        // Preserve the cheap contact penumbra in both modes. A realtime skinned silhouette
        // replaces (never overlaps) the old projected body. Phones without shadow maps
        // keep the original visual approximation if the Ultra profile is selected.
        public static bool UseAnalyticSilhouette(bool ultra,bool realtime)=>ultra&&!realtime;
        static Vector3 Project(Vector3 source,Vector3 lightDir){
            float h=Mathf.Max(0,source.y);
            // Exact shared hero light directions, independent of the current S-curve tangent.
            float factor=h/Mathf.Max(.12f,lightDir.y);
            return new Vector3(source.x-factor*lightDir.x,0f,source.z-factor*lightDir.z);
        }
        static Vector3 Flatten(Vector3 p)=>new Vector3(p.x,0,p.z);
        static float RoadFade(Vector3 world){
            float laneX=world.x-RouteRibbon.Center(world.z);
            return 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3.12f,3.54f,Mathf.Abs(laneX)));
        }
        void Vertex(int i,Vector3 p,float opacity,bool sun){
            positions[i]=transform.InverseTransformPoint(p+Vector3.up*Ground);
            byte alpha=(byte)Mathf.Clamp(Mathf.RoundToInt(opacity*RoadFade(p)*255f),0,255);
            colors[i]=sun?new Color32(24,33,40,alpha):new Color32(13,20,30,alpha);
        }
        void Capsule(int part,Vector3 a,Vector3 b,float radius,float blur,float opacity,bool sun){
            Vector3 delta=b-a;int first=part*Stride;
            Vertex(first,(a+b)*.5f,opacity,sun);
            for(int i=0;i<Segments;i++){
                Vector3 dir=new Vector3(rays[i].x,0,rays[i].y),cap=Vector3.Dot(dir,delta)>0?b:a;
                int inner=first+1+i,outer=inner+Segments;
                Vertex(inner,cap+dir*radius,opacity,sun);
                Vertex(outer,cap+dir*(radius+blur),0,sun);
            }
        }
        void Projected(int part,Vector3 a,Vector3 b,float radius,bool sun){
            float height=Mathf.Max(0,Mathf.Min(a.y,b.y));
            float blur=.032f+height*(sun?.045f:.062f);
            float alpha=Mathf.Lerp(sun?.205f:.14f,sun?.115f:.061f,Mathf.Clamp01(height/2.55f));
            Capsule(part,Project(a,shadowDirection),Project(b,shadowDirection),radius,blur,alpha,sun);
        }
        void Contact(int part,RunnerPose.FootContact f,bool sun){
            // A heel strike casts a compact heel contact; a toe push-off casts only
            // the toe contact, not a long detached oval under an airborne heel.
            float lower=Mathf.Min(f.Heel.y,f.Toe.y);
            float heelWeight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.105f,f.Heel.y-lower));
            float toeWeight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.105f,f.Toe.y-lower));
            Vector3 a=Vector3.Lerp(f.Toe,f.Heel,heelWeight);
            Vector3 b=Vector3.Lerp(f.Heel,f.Toe,toeWeight);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.012f,.28f,f.Clearance));
            float alpha=(RealtimeShadowRig.Active?(sun?.20f:.16f):(sun?.40f:.33f))*fade*(f.Stance?1f:.68f);
            float blur=.016f+Mathf.Min(.12f,f.Clearance*.30f);
            Capsule(part,Flatten(a),Flatten(b),f.Radius*.86f,blur,alpha,sun);
        }
        readonly Vector3[] ccPoints=new Vector3[16];
        void VectorShadow(){
            bool detail=UseAnalyticSilhouette(VisualProfile.Ultra,RealtimeShadowRig.Active),day=PresentationSelection.Sun;
            if(lastUltra!=detail)Profile(detail);
            Vector3 lh,lt,rh,rt;
            if(!runner||!CC0Courier.Foot(runner,true,out lh,out lt)||!CC0Courier.Foot(runner,false,out rh,out rt)){
                rendererRef.enabled=false;return;
            }
            if(detail){
                // Only effective joints from the active skinned courier; no legacy-pose approximations.
                for(int i=0;i<ccPoints.Length;i++)if(!CC0Courier.ContactPoint(runner,i,out ccPoints[i])){rendererRef.enabled=false;return;}
                var j=ccPoints;
                Vector3 headDirection=j[3]-j[2];
                if(headDirection.sqrMagnitude<.00001f)headDirection=Vector3.up;
                else headDirection.Normalize();
                Projected(0,j[3]+headDirection*.028f,j[3]+headDirection*.156f,.088f,day);
                Projected(1,j[0],j[1],.165f,day);
                Projected(2,j[4],j[6],.083f,day);Projected(3,j[5],j[7],.083f,day);
                Projected(4,j[6],j[8],.057f,day);Projected(5,j[7],j[9],.057f,day);
                Projected(6,j[10],j[12],.059f,day);Projected(7,j[11],j[13],.059f,day);
                Projected(8,j[12],j[14],.043f,day);Projected(9,j[13],j[15],.043f,day);
                Projected(10,lh,lt,.076f,day);Projected(11,rh,rt,.076f,day);
            }
            rendererRef.enabled=true;
            Contact(detail?12:0,new RunnerPose.FootContact{Heel=lh,Toe=lt,Clearance=Mathf.Max(0,Mathf.Min(lh.y,lt.y)),Radius=.073f,Stance=true},day);
            Contact(detail?13:1,new RunnerPose.FootContact{Heel=rh,Toe=rt,Clearance=Mathf.Max(0,Mathf.Min(rh.y,rt.y)),Radius=.073f,Stance=true},day);
            mesh.vertices=positions;mesh.colors32=colors;mesh.bounds=new Bounds(transform.InverseTransformPoint(rig.transform.position),new Vector3(15,9,16));
        }
        Vector3 shadowDirection;
        void LateUpdate(){
            shadowDirection=RealtimeShadowPolicy.Direction(SceneStyle.Theme);
            if(!rendererRef||!rig||!joints[10])return;
            if(PresentationSelection.Hero==3){VectorShadow();return;}
            bool ultra=UseAnalyticSilhouette(VisualProfile.Ultra,RealtimeShadowRig.Active),sun=PresentationSelection.Sun,original=rig.IsOriginal;
            if(lastUltra!=ultra)Profile(ultra);
            rendererRef.enabled=true;Transform torso=joints[0];
            float headRadius=original?.185f:.098f,torsoRadius=original?.215f:.163f;
            var left=rig.Contact(true);var right=rig.Contact(false);
            if(ultra){
            Projected(0,torso.TransformPoint(0,original?.68f:.755f,0),torso.TransformPoint(0,original?.94f:.975f,0),headRadius,sun);
            Projected(1,torso.TransformPoint(0,.07f,0),torso.TransformPoint(0,.60f,0),torsoRadius,sun);
            Projected(2,joints[1].position,joints[3].position,original?.096f:.080f,sun);
            Projected(3,joints[2].position,joints[4].position,original?.096f:.080f,sun);
            Projected(4,joints[3].position,joints[9].position,original?.078f:.057f,sun);
            Projected(5,joints[4].position,joints[10].position,original?.078f:.057f,sun);
            Projected(6,joints[5].position,joints[7].position,original?.075f:.059f,sun);
            Projected(7,joints[6].position,joints[8].position,original?.075f:.059f,sun);
            Projected(8,joints[7].position,joints[7].TransformPoint(0,-.27f,.04f),original?.063f:.037f,sun);
            Projected(9,joints[8].position,joints[8].TransformPoint(0,-.27f,.04f),original?.063f:.037f,sun);
            Projected(10,left.Heel,left.Toe,left.Radius,sun);Projected(11,right.Heel,right.Toe,right.Radius,sun);
            Contact(12,left,sun);Contact(13,right,sun);
            }else{Contact(0,left,sun);Contact(1,right,sun);}
            mesh.vertices=positions;mesh.colors32=colors;
            mesh.bounds=new Bounds(transform.InverseTransformPoint(rig.transform.position),new Vector3(15,9,16));
        }
        void OnDestroy(){if(mesh)Destroy(mesh);}
    }
}
