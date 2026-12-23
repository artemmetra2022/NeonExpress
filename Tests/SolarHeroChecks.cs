using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static class SolarHeroChecks {
    static int checks;
    static void Check(bool state,string why){checks++;if(!state)throw new Exception(why);}
    static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    static string Resource(string name){
        string here=Path.Combine("Assets","Resources",name);
        string root=Path.Combine("Pulse032","Assets","Resources",name);
        return File.Exists(root)?root:here;
    }
    static int[] Validate(string name,bool ultra){
        int[] totalVertices=new int[2], totalTriangles=new int[2], distinctColors=new int[2];
        using(var stream=File.OpenRead(Resource(name)))using(var r=new BinaryReader(stream)){
            Check(r.ReadUInt32()==0x4e585348,"header magic");
            Check(r.ReadInt32()==2,"two additional heroes");
            Check(r.ReadInt32()==11,"eleven live skeleton sections");
            for(int hero=0;hero<2;hero++){
                var palette=new HashSet<uint>();
                for(int bone=0;bone<11;bone++){
                    int nv=r.ReadInt32(),ni=r.ReadInt32();
                    Check(nv>100&&nv<65000&&ni>300&&ni%3==0&&ni<=500000,"mesh count/gles index width");
                    totalVertices[hero]+=nv;totalTriangles[hero]+=ni/3;
                    var p=new Vector3[nv];var n=new Vector3[nv];
                    for(int i=0;i<nv;i++){
                        p[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        n[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        palette.Add(r.ReadUInt32());
                        Check(Finite(p[i].x)&&Finite(p[i].y)&&Finite(p[i].z),"finite position");
                        float mag=n[i].sqrMagnitude;
                        Check(Finite(mag)&&Math.Abs(mag-1f)<.001f,"unit normal");
                        Check(Math.Abs(p[i].x)<=.5f&&Math.Abs(p[i].y)<=1.2f&&Math.Abs(p[i].z)<=.5f,"section local bounds");
                    }
                    for(int i=0;i<ni;i+=3){
                        int a=r.ReadInt32(),b=r.ReadInt32(),c=r.ReadInt32();
                        Check(a>=0&&a<nv&&b>=0&&b<nv&&c>=0&&c<nv,"triangle index");
                        var cross=Vector3.Cross(p[b]-p[a],p[c]-p[a]);
                        Check(cross.sqrMagnitude>5e-17f,"nondegenerate triangle");
                        Check(Vector3.Dot(cross,n[a])>=0&&Vector3.Dot(cross,n[b])>=0&&Vector3.Dot(cross,n[c])>=0,"outward winding at every corner");
                    }
                }
                Check(totalVertices[hero]<(ultra?65000:40000)&&totalTriangles[hero]<(ultra?112000:65000),"mobile geometry budget");
                distinctColors[hero]=palette.Count;Check(palette.Count>=12,"actual colored material differentiation");
            }
            Check(stream.Position==stream.Length,"all bytes consumed");
        }
        Check(totalVertices[0]!=totalVertices[1]&&totalTriangles[0]!=totalTriangles[1],"distinct hero geometry");
        for(int i=0;i<2;i++)Console.WriteLine((ultra?"Ultra":"Balanced")+" hero "+(i+1)+": "+totalVertices[i]+" vertices, "+totalTriangles[i]+" triangles, "+distinctColors[i]+" material swatches.");
        return totalTriangles;
    }
    public static void Main(){
        var ultra=Validate("SolarHeroes.bytes",true);
        var balanced=Validate("SolarHeroesBalanced.bytes",false);
        for(int i=0;i<2;i++)Check(balanced[i]<ultra[i]*.72,"Balanced genuinely reduces triangle budget by at least 28%");
        Console.WriteLine("[PASS] Solar hero resources: "+checks+" checks; 44 articulated mesh sections over two actual profiles.");
    }
}
