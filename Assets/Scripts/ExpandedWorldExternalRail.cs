using System;
using System.IO;
using UnityEngine;
namespace NeonExpress {
 public sealed partial class ExpandedWorld {
    // These are static CPU-side vertex data only. Retained in the one city tile draw,
    // with no attached objects, Unity importer, collision, animator or runtime asset loader.
    sealed class TrainBatch {
        public Vector3[] positions,normals;public Color32[] colors;public ushort[] indices;
        public TrainBatch(int kind,bool detailed){
            byte[] data=QuaterniusRailData.Get(kind,detailed);
            using(var rd=new BinaryReader(new MemoryStream(data,false))){
                int n=rd.ReadInt32(),i=rd.ReadInt32();
                if(n<=0||n>=65535||i<=0||i%3!=0||data.Length!=8+n*16+i*2)throw new InvalidDataException("Invalid authored rail model");
                positions=new Vector3[n];normals=new Vector3[n];colors=new Color32[n];indices=new ushort[i];
                for(int k=0;k<n;k++){
                    positions[k]=new Vector3(rd.ReadInt16()/2000f,rd.ReadInt16()/2000f,rd.ReadInt16()/2000f);
                    normals[k]=new Vector3(rd.ReadInt16()/32767f,rd.ReadInt16()/32767f,rd.ReadInt16()/32767f).normalized;
                    colors[k]=new Color32(rd.ReadByte(),rd.ReadByte(),rd.ReadByte(),rd.ReadByte());
                }
                for(int k=0;k<i;k++){ushort ix=rd.ReadUInt16();if(ix>=n)throw new InvalidDataException("Invalid rail mesh index");indices[k]=ix;}
            }
        }
    }
    static readonly TrainBatch[] railBatches=new TrainBatch[8];
    void ExternalRailCar(float x,float z,int kind){
        int id=2*kind+(detailed?0:1);var mesh=railBatches[id];
        if(mesh==null)railBatches[id]=mesh=new TrainBatch(kind,detailed);
        int offset=pos.Count;Vector3 p=new Vector3(x,0,z);
        for(int i=0;i<mesh.positions.Length;i++){
            pos.Add(mesh.positions[i]+p);norm.Add(mesh.normals[i]);colors.Add(mesh.colors[i]);
        }
        for(int i=0;i<mesh.indices.Length;i++)indices.Add(offset+mesh.indices[i]);
    }
 }
}
