#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
namespace NeonExpress {
    // Opt-in licensed Linux Player probe. The block never draws a camera colour pixel of its own.
    // If disabling or moving its caster changes darkness on our real game materials it must be
    // receiving actual light visibility (not a blob, tag or fake sticker on the running surface).
    public static class ProofNativeShadows {
        const int W=224,H=176,Layer=30;
        static readonly Vector3 Base=new Vector3(1024,0,180);
        static void Check(bool test,string msg){if(!test)throw new InvalidOperationException(msg);}
        static Mesh Deck(){
            var m=new Mesh();m.name="Shadow QA Receiver";
            m.vertices=new[]{new Vector3(-5,0,-4),new Vector3(-5,0,4),new Vector3(5,0,4),new Vector3(5,0,-4)};
            m.normals=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up};
            var c=new Color32(181,196,185,90);m.colors32=new[]{c,c,c,c};m.triangles=new[]{0,1,2,0,2,3};m.RecalculateBounds();return m;
        }
        static Color32[] Read(Camera cam,RenderTexture rt,Texture2D pixels,string path){
            var prev=RenderTexture.active;cam.Render();
            try{RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,W,H),0,0,false);pixels.Apply(false,false);
                File.WriteAllBytes(path,pixels.EncodeToPNG());return pixels.GetPixels32();}
            finally{RenderTexture.active=prev;}
        }
        struct Mask {public int pixels;public float x;}
        static Mask Darkened(Color32[] a,Color32[] b){
            double sx=0;int n=0;
            for(int y=16;y<H-16;y++)for(int x=12;x<W-12;x++){
                int k=y*W+x,sa=a[k].r+a[k].g+a[k].b,sb=b[k].r+b[k].g+b[k].b;
                if(sa-sb>15){n++;sx+=x;}
            }
            return new Mask{pixels=n,x=n==0?0:(float)(sx/n)};
        }
        public static void Verify(string outFolder){
            var previous=PresentationSelection.Theme;bool wanted=RealtimeShadowRig.Wanted;
            var sel=UnityEngine.Object.FindFirstObjectByType<PresentationSelection>();
            int hero=PresentationSelection.Hero;
            string folder=Path.Combine(outFolder,"shadow-probes");Directory.CreateDirectory(folder);
            var holder=new GameObject("QA / true map shadows");Camera camera=null;RenderTexture rt=null;
            Texture2D pixels=null;Material transit=null,skin=null;Mesh deck=null;
            try{
                Check(sel&&VisualProfile.Ultra,"The lighting probe must start in Ultra from depot");
                var plane=new GameObject("QA receiver");plane.layer=Layer;plane.transform.SetParent(holder.transform);plane.transform.position=Base;
                deck=Deck();plane.AddComponent<MeshFilter>().sharedMesh=deck;
                var receiver=plane.AddComponent<MeshRenderer>();receiver.receiveShadows=true;receiver.shadowCastingMode=ShadowCastingMode.Off;
                var ts=Shader.Find("NeonExpress/Transit Enamel");var hs=Shader.Find("NeonExpress/Solar Hero");
                Check(ts&&hs&&ts.isSupported&&hs.isSupported,"Required shader missing/unsupported");
                Material circuit=null;
                foreach(var section in SceneStyle.SnapshotSections()){
                    var r=section?section.GetComponent<MeshRenderer>():null;
                    if(r&&r.sharedMaterial&&r.sharedMaterial.shader==ts&&r.sharedMaterial.GetFloat("_VertexMix")>.5f){circuit=r.sharedMaterial;break;}
                }
                Check(circuit,"Real Circuit scene material missing");
                transit=new Material(circuit);
                var actualSkin=Resources.Load<Material>("SolarHero");Check(actualSkin&&actualSkin.shader==hs,"Real SolarHero material missing");
                skin=new Material(actualSkin);
                var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.layer=Layer;cube.transform.SetParent(holder.transform);
                cube.transform.localScale=new Vector3(.9f,1.8f,.9f);
                var col=cube.GetComponent<Collider>();if(col)col.enabled=false;
                var caster=cube.GetComponent<MeshRenderer>();caster.receiveShadows=false;caster.sharedMaterial=transit;
                var cg=new GameObject("QA ortho");cg.transform.SetParent(holder.transform);
                camera=cg.AddComponent<Camera>();camera.enabled=false;camera.cullingMask=1<<Layer;
                camera.renderingPath=RenderingPath.Forward;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=Color.black;camera.allowHDR=false;camera.allowMSAA=false;
                camera.depthTextureMode=DepthTextureMode.Depth;camera.orthographic=true;camera.orthographicSize=3.75f;
                camera.nearClipPlane=.1f;camera.farClipPlane=28f;camera.aspect=(float)W/H;
                cg.transform.position=Base+new Vector3(0,7f,-3.9f);cg.transform.LookAt(Base);
                rt=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32);Check(rt.Create(),"Cannot allocate shadow probe target");
                camera.targetTexture=rt;pixels=new Texture2D(W,H,TextureFormat.RGB24,false);
                RealtimeShadowRig.SetWanted(true);
                foreach(RouteTheme theme in new[]{RouteTheme.Night,RouteTheme.Coast,RouteTheme.Snow,RouteTheme.Canyon}){
                    sel.Select(theme,hero);
                    var light=RenderSettings.sun;
                    Check(RealtimeShadowRig.Active&&light&&light.enabled&&light.type==LightType.Directional&&light.shadows==LightShadows.Soft,"Realtime light missing: "+theme);
                    for(int i=0;i<2;i++){
                        receiver.sharedMaterial=i==0?transit:skin;
                        string stem=Path.Combine(folder,theme+"-"+(i==0?"city":"hero"));
                        cube.transform.position=Base+new Vector3(-1,.98f,0);caster.shadowCastingMode=ShadowCastingMode.Off;
                        var off=Read(camera,rt,pixels,stem+"-no-caster.png");
                        caster.shadowCastingMode=ShadowCastingMode.ShadowsOnly;var a=Read(camera,rt,pixels,stem+"-left.png");
                        cube.transform.position+=Vector3.right*2;var b=Read(camera,rt,pixels,stem+"-right.png");
                        var ma=Darkened(off,a);var mb=Darkened(off,b);
                        Check(ma.pixels>=45&&mb.pixels>=45&&mb.x-ma.x>15,
                            "Invisible occluder did not project/move a genuine map shadow: "+theme+"/"+i+" pixels="+ma.pixels+"/"+mb.pixels+" dx="+(mb.x-ma.x));
                        Debug.Log("[NX native shadow] "+theme+"/"+i+" dark pixels "+ma.pixels+"/"+mb.pixels+" movement="+(mb.x-ma.x));
                    }
                }
                RealtimeShadowRig.SetWanted(false);Check(!RealtimeShadowRig.Active,"Off does not gate realtime shadows");
                RealtimeShadowRig.SetWanted(true);VisualProfile.Toggle();Check(!RealtimeShadowRig.Active&&QualitySettings.antiAliasing==2,"Balanced kept costly realtime shadow");
                VisualProfile.Toggle();Check(RealtimeShadowRig.Active&&QualitySettings.antiAliasing==4,"Ultra did not restore real shadow and 4x MSAA");
            }finally{
                if(camera)camera.targetTexture=null;if(rt){rt.Release();UnityEngine.Object.Destroy(rt);}
                if(pixels)UnityEngine.Object.Destroy(pixels);if(deck)UnityEngine.Object.Destroy(deck);
                if(transit)UnityEngine.Object.Destroy(transit);if(skin)UnityEngine.Object.Destroy(skin);
                UnityEngine.Object.Destroy(holder);if(sel)sel.Select(previous,hero);RealtimeShadowRig.SetWanted(wanted);
            }
        }
    }
}
#endif
