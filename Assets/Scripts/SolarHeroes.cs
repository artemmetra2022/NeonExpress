using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonExpress {
    /// <summary>
    /// Original adult sculpts on exactly eleven articulated bone transforms.
    /// Both quality levels have independently authored mesh resources, sharing
    /// pose, contact points and material. Ultra loads only when selected.
    /// </summary>
    public static class SolarHeroes {
        public const int Count=3;
        const int Bones=11;
        const uint Magic=0x4e585348;
        static readonly Mesh[][][] models=new Mesh[2][][];
        static readonly bool[] failed=new bool[2];
        static Material material;
        static bool Fabric(int b)=>b>=5&&b<=8;
        // Arm meshes are authored in their own joint-local coordinates. Explicit translations
        // bind them in the neutral authored pose, not whichever animation frame was visible at selection.
        public static BoneWeight OrderedWeight(int other,float w){
            return w<=.5f?new BoneWeight{boneIndex0=0,weight0=1-w,boneIndex1=other,weight1=w}:
                           new BoneWeight{boneIndex0=other,weight0=w,boneIndex1=0,weight1=1-w};
        }
        static void SetSleeveWeights(Mesh mesh,int hero,int part,Vector3[] vertices){
            if(!Fabric(part))return;
            bool upper=part<7;float sign=(part==5||part==7)?-1:1;
            var elbow=new Vector3(0,-.284f,.016f);
            var shoulder=new Vector3(sign*(hero==0?.213f:.237f),hero==0?.623f:.634f,.02f);
            mesh.bindposes=upper?new[]{Matrix4x4.identity,Matrix4x4.Translate(shoulder),Matrix4x4.Translate(-elbow)}
                                :new[]{Matrix4x4.identity,Matrix4x4.Translate(elbow)};
            var weights=new BoneWeight[vertices.Length];
            for(int i=0;i<weights.Length;i++){
                Vector3 v=vertices[i];int other=1;float w;
                if(upper && v.y<-.17f){
                    other=2;w=.66f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.33f,-.175f,v.y)));
                }else if(upper){
                    float seam=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.073f,.067f,v.y));
                    float inner=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.066f,.065f,sign*v.x));
                    w=seam*(.12f+.82f*inner);
                }else{
                    w=.62f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.075f,.058f,v.y));
                }
                weights[i]=OrderedWeight(other,w);
            }
            mesh.boneWeights=weights;
        }
        static int Slot(bool ultra)=>ultra?1:0;
        static bool Ready(bool ultra) {
            int lod=Slot(ultra);
            if(models[lod]!=null&&material)return true;
            if(failed[lod])return false;
            var source=Resources.Load<TextAsset>(ultra?"SolarHeroes":"SolarHeroesBalanced");
            material=Resources.Load<Material>("SolarHero");
            if(!source||!material){failed[lod]=true;Debug.LogError("Solar hero mesh resource or material is missing.");return false;}
            var temp=new Mesh[2][];
            try {
                using(var stream=new MemoryStream(source.bytes,false))
                using(var r=new BinaryReader(stream)){
                    if(r.ReadUInt32()!=Magic||r.ReadInt32()!=2||r.ReadInt32()!=Bones)
                        throw new InvalidDataException("Solar hero mesh format");
                    for(int h=0;h<2;h++){
                        temp[h]=new Mesh[Bones];
                        for(int b=0;b<Bones;b++){
                            int nv=r.ReadInt32(), ni=r.ReadInt32();
                            if(nv<3||nv>65000||ni<3||ni>500000||ni%3!=0)
                                throw new InvalidDataException("Solar hero mesh bounds");
                            var vertices=new Vector3[nv];var normals=new Vector3[nv];var colors=new Color32[nv];var indices=new int[ni];
                            for(int i=0;i<nv;i++){
                                vertices[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                                normals[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                                colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                            }
                            for(int i=0;i<ni;i++){
                                int v=r.ReadInt32();if(v<0||v>=nv)throw new InvalidDataException("Solar hero triangle");
                                indices[i]=v;
                            }
                            var mesh=new Mesh{name=(h==0?"Aurora":"Helios")+(ultra?" Ultra / ":" Balanced / ")+b.ToString(),hideFlags=HideFlags.DontSave};
                            temp[h][b]=mesh;
                            mesh.indexFormat=IndexFormat.UInt16;mesh.vertices=vertices;mesh.normals=normals;mesh.colors32=colors;
                            mesh.SetTriangles(indices,0);SetSleeveWeights(mesh,h,b,vertices);mesh.RecalculateBounds();mesh.UploadMeshData(true);
                        }
                    }
                    if(stream.Position!=stream.Length)throw new InvalidDataException("Trailing solar mesh data");
                }
                models[lod]=temp;return true;
            }catch(Exception e){
                foreach(var hero in temp)if(hero!=null)foreach(var mesh in hero)if(mesh)UnityEngine.Object.Destroy(mesh);
                failed[lod]=true;Debug.LogError("Could not load solar heroes: "+e.Message);return false;
            }
        }

        public static void SyncProfile(RunnerPose pose) {
            if(pose&&pose.ActiveHero>0&&pose.SolarUltra!=VisualProfile.Ultra){
                // If the optional profile were invalid, leave the last valid model in place.
                if(!failed[Slot(VisualProfile.Ultra)])Apply(pose,pose.ActiveHero);
            }
        }

        public static bool Apply(RunnerPose pose,int index) {
            if(!pose)return false;
            index=Mathf.Clamp(index,0,Count-1);
            bool ultra=VisualProfile.Ultra;int lod=Slot(ultra);
            if(pose.ActiveHero==index&&(index==0||pose.SolarUltra==ultra))return true;
            if(pose.SolarOriginals==null)
                pose.SolarOriginals=pose.GetComponentsInChildren<Renderer>(true);
            if(index>0&&!Ready(ultra))return false;
            if(index>0&&pose.SolarInstances[index-1]==null){
                // Validate anchors first; both profiles use the exact same hierarchy.
                for(int b=0;b<Bones;b++)if(!pose.HeroBone(b)){
                    Debug.LogError("Solar hero could not find rig anchor "+b);return false;
                }
                var parts=new GameObject[Bones];
                for(int b=0;b<Bones;b++){
                    var obj=new GameObject((index==1?"Aurora":"Helios")+" visual section "+b);
                    obj.SetActive(false);obj.transform.SetParent(pose.HeroBone(b),false);
                    Renderer renderer;
                    if(Fabric(b)){
                        var skin=obj.AddComponent<SkinnedMeshRenderer>();
                        Transform joint=pose.HeroBone(b);skin.rootBone=joint;
                        skin.bones=b<7?new[]{joint,pose.HeroBone(0),pose.HeroBone(b+2)}:new[]{joint,pose.HeroBone(b-2)};
                        skin.sharedMesh=models[lod][index-1][b];skin.quality=SkinQuality.Bone2;
                        skin.localBounds=new Bounds(new Vector3(0,-.18f,0),new Vector3(.66f,.98f,.77f));
                        renderer=skin;
                    }else{
                        obj.AddComponent<MeshFilter>().sharedMesh=models[lod][index-1][b];
                        renderer=obj.AddComponent<MeshRenderer>();
                    }
                    renderer.sharedMaterial=material;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                    parts[b]=obj;
                }
                pose.SolarInstances[index-1]=parts;
            }
            if(index>0){
                var parts=pose.SolarInstances[index-1];
                for(int b=0;b<Bones;b++){
                    var mesh=models[lod][index-1][b];
                    if(Fabric(b))parts[b].GetComponent<SkinnedMeshRenderer>().sharedMesh=mesh;
                    else parts[b].GetComponent<MeshFilter>().sharedMesh=mesh;
                }
            }
            foreach(var renderer in pose.SolarOriginals)if(renderer)renderer.enabled=index==0;
            for(int i=0;i<pose.SolarInstances.Length;i++){
                var parts=pose.SolarInstances[i];if(parts==null)continue;
                foreach(var obj in parts)if(obj)obj.SetActive(index==i+1);
            }
            pose.ActiveHero=index;pose.SolarUltra=ultra;return true;
        }
    }
}
