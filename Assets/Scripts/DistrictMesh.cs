using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress{
    public static class DistrictMesh{
        // Upload once at route selection, never in the movement loop.
        public static Mesh Create(string name,List<Vector3> pos,List<Vector3> norm,List<Color32> colors,List<int> indices,int section=-1,List<StreetMotion.Mark> motions=null){
            if(section>=0)RouteRibbon.Bake(pos,norm,section,colors,indices);
            Mesh mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
            if(pos.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos);mesh.SetNormals(norm);mesh.SetColors(colors);
            var motion=StreetMotion.MakeUV(pos.Count,motions,section);if(motion!=null)mesh.SetUVs(2,motion);
            mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            if(Application.isPlaying)mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
