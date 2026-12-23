using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace NeonExpress {
    // A single pooled, non-solid wayfinding board at the next branch decision.
    // The Cyrillic lettering is actual vertex geometry, avoiding font atlases,
    // localisation glyph fallback and extra draw calls on Android.
    public sealed class ForkGantry:MonoBehaviour{
        const float ShowDistance=112f;
        RunnerMotor runner;
        Mesh mesh;MeshRenderer boardRenderer;
        int displayed=-1;float lastLocalZ=float.NaN;RouteTheme lastTheme;
        static readonly Color32 Ink=new Color32(16,28,40,0),Inset=new Color32(29,48,59,0),
            Rim=new Color32(81,111,125,32),Ice=new Color32(108,255,226,255),
            Gold=new Color32(255,191,79,255),Paper=new Color32(237,251,249,255);
        public static void Install(RunnerMotor r){
            if(!r||r.transform.root.GetComponentInChildren<ForkGantry>(true))return;
            CitySection city=r.transform.root.GetComponentInChildren<CitySection>(true);
            if(!city)city=FindFirstObjectByType<CitySection>();
            if(!city)return;
            Material material=city.GetComponent<MeshRenderer>().sharedMaterial;
            if(!material)return;
            var board=new GameObject("NX fork wayfinding gantry");
            board.transform.SetParent(r.transform.root,false);
            var controller=board.AddComponent<ForkGantry>();
            controller.Initialize(r,material);
        }
        void Initialize(RunnerMotor r,Material material){
            runner=r;
            mesh=BuildDraft().ToMesh();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            boardRenderer=gameObject.AddComponent<MeshRenderer>();
            boardRenderer.sharedMaterial=material;boardRenderer.shadowCastingMode=ShadowCastingMode.On;
            boardRenderer.receiveShadows=true;boardRenderer.enabled=false;
            LateUpdate();
        }
        void LateUpdate(){
            var session=RunSession.Current;
            if(!runner||!boardRenderer||!session)return;
            int idx=session.NextForkIndex;
            double offset=runner.Distance-runner.transform.position.z;
            float remaining=(float)(EncounterPlan.ForkZ(idx)-runner.Distance);
            bool show=remaining>=0&&remaining<=ShowDistance;
            if(boardRenderer.enabled!=show)boardRenderer.enabled=show;
            if(!show)return;
            float localZ=(float)(EncounterPlan.ForkZ(idx)-offset);
            if(displayed!=idx||lastTheme!=SceneStyle.Theme||Mathf.Abs(lastLocalZ-localZ)>.01f){
                lastTheme=SceneStyle.Theme;
                transform.position=RouteRibbon.ToWorld(0,0,localZ);displayed=idx;lastLocalZ=localZ;
            }
        }
        void OnDestroy(){if(mesh)Destroy(mesh);}
        public sealed class Draft{
            public readonly List<Vector3> pos=new List<Vector3>(),norm=new List<Vector3>();
            public readonly List<Color32> colors=new List<Color32>();
            public readonly List<int> indices=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){
                int k=pos.Count;pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
                for(int i=0;i<4;i++){norm.Add(Vector3.back);colors.Add(col);}
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            }
            public void Box(float x0,float y0,float x1,float y1,float z,Color32 c){
                Quad(new Vector3(x0,y0,z),new Vector3(x0,y1,z),
                     new Vector3(x1,y1,z),new Vector3(x1,y0,z),c);
            }
            public void Line(float ax,float ay,float bx,float by,float width,float z,Color32 color){
                Vector2 a=new Vector2(ax,ay),b=new Vector2(bx,by),d=b-a;
                if(d.sqrMagnitude<.0000001f)return;
                Vector2 n=new Vector2(-d.y,d.x).normalized*width*.5f;
                // Extended ends conceal the joints in the vector lettering.
                Vector2 t=d.normalized*width*.16f;a-=t;b+=t;
                Quad(new Vector3(a.x+n.x,a.y+n.y,z),new Vector3(b.x+n.x,b.y+n.y,z),
                     new Vector3(b.x-n.x,b.y-n.y,z),new Vector3(a.x-n.x,a.y-n.y,z),color);
            }
            public void Arrow(float x,float y,int sign,Color32 c){
                const float z=-.05f,w=.075f;
                Line(x-sign*.23f,y,x+sign*.23f,y,w,z,c);
                Line(x+sign*.23f,y,x+sign*.02f,y+.19f,w,z,c);
                Line(x+sign*.23f,y,x+sign*.02f,y-.19f,w,z,c);
            }
            public void Text(string word,float x,float y,Color32 c){
                const float step=.48f;
                foreach(char ch in word){Glyph(ch,x,y,c);x+=step;}
            }
            void Glyph(char c,float x,float y,Color32 color){
                const float width=.38f,height=.59f,bold=.067f,z=-.05f;
                System.Action<float,float,float,float> L=(ax,ay,bx,by)=>
                    Line(x+ax*width,y+ay*height,x+bx*width,y+by*height,bold,z,color);
                switch(c){
                    case 'Т': L(0,1,1,1);L(.5f,1,.5f,0);break;
                    case 'И': L(0,0,0,1);L(0,0,1,1);L(1,1,1,0);break;
                    case 'Х': L(0,1,1,0);L(1,1,0,0);break;
                    case 'А': L(0,0,.5f,1);L(.5f,1,1,0);L(.21f,.4f,.79f,.4f);break;
                    case 'Я':
                        L(1,0,1,1);L(1,1,.2f,1);L(.2f,1,0,.84f);L(0,.84f,0,.63f);
                        L(0,.63f,.2f,.51f);L(.2f,.51f,1,.51f);L(.52f,.51f,0,0);break;
                    case 'Р':
                        L(0,0,0,1);L(0,1,.8f,1);L(.8f,1,1,.84f);L(1,.84f,1,.65f);
                        L(1,.65f,.8f,.51f);L(.8f,.51f,0,.51f);break;
                    case 'С':
                        L(1,.85f,.79f,1);L(.79f,1,.2f,1);L(.2f,1,0,.83f);
                        L(0,.83f,0,.17f);L(0,.17f,.2f,0);L(.2f,0,.79f,0);L(.79f,0,1,.15f);break;
                    case 'К':L(0,0,0,1);L(0,.5f,1,1);L(0,.5f,1,0);break;
                }
            }
            public Mesh ToMesh(){
                var m=new Mesh{name="NX one-draw branch direction",hideFlags=HideFlags.DontSave};
                m.SetVertices(pos);m.SetNormals(norm);m.SetColors(colors);m.SetTriangles(indices,0);
                m.RecalculateBounds();m.UploadMeshData(true);return m;
            }
        }
        public static Draft BuildDraft(){
            var g=new Draft();
            // The lowest visible coordinate is 4.77m; no collider, no posts in the running envelope.
            g.Box(-3.57f,4.77f,3.57f,6.12f,0,Ink);
            g.Box(-3.51f,4.83f,-.05f,6.06f,-.012f,Inset);
            g.Box(.05f,4.83f,3.51f,6.06f,-.012f,Inset);
            g.Box(-3.51f,5.87f,-.05f,6.06f,-.025f,Ice);
            g.Box(.05f,5.87f,3.51f,6.06f,-.025f,Gold);
            g.Box(-3.51f,4.83f,-.05f,4.88f,-.025f,Ice);
            g.Box(.05f,4.83f,3.51f,4.88f,-.025f,Gold);
            g.Box(-.025f,4.83f,.025f,6.06f,-.025f,Rim);
            g.Arrow(-3.04f,5.37f,-1,Ice);
            g.Text("ТИХАЯ",-2.58f,5.09f,Paper);
            g.Text("РИСК",.34f,5.09f,Paper);
            g.Arrow(2.94f,5.37f,1,Gold);
            return g;
        }
    }
}
