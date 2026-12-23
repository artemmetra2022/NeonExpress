using UnityEngine;
using NeonExpress;
using System;
using System.Collections.Generic;
static class StreetStoryChecks {
    static int checks;
    static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
    static int Mesh(StreetStoryGeometry.Pose pose,bool detailed,float yaw){
        var p=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color32>();var ix=new List<int>();
        StreetStoryGeometry.Actor(p,n,c,ix,new Vector3(6,0,12),yaw,0,pose,true,detailed);
        float highest=-1,lowest=1;
        Check(p.Count==n.Count&&p.Count==c.Count&&ix.Count%3==0,"streams");Check(p.Count<600&&p.Count>150,"bounded mesh");
        foreach(var v in p){Check(v.x>5.3f&&v.x<6.7f&&v.z>11.3f&&v.z<12.7f,"narrow street silhouette, away from lane edges");highest=Math.Max(v.y,highest);lowest=Math.Min(v.y,lowest);}
        Check(lowest>=-.001f&&lowest<.018f,"shoes contact pavement");
        if(pose==StreetStoryGeometry.Pose.Seat)Check(highest<1.53f&&highest>1.3f,"lower seated profile");
        if(pose==StreetStoryGeometry.Pose.Wave)Check(highest>1.65f,"raised wave silhouette");
        for(int i=0;i<ix.Count;i+=3){var a=p[ix[i]];var b=p[ix[i+1]];var d=p[ix[i+2]];Check(Vector3.Cross(b-a,d-a).sqrMagnitude>1e-14f,"nondegenerate geometry");}
        return p.Count;
    }
    static void Main(){
        foreach(StreetStoryGeometry.Pose pose in Enum.GetValues(typeof(StreetStoryGeometry.Pose)))
            for(int yaw=0;yaw<360;yaw+=30){int h=Mesh(pose,true,yaw);int l=Mesh(pose,false,yaw);Check(h>l,"High profile uses more polygon detail");}
        var p=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color32>();var ix=new List<int>();
        Color32 edge=new Color32(213,204,186,41),ink=new Color32(147,142,130,41);
        StreetStoryGeometry.Shadow(p,n,c,ix,6,.01f,12,.64f,1.11f,edge,ink);
        Check(p.Count==9&&ix.Count==24&&p.Count==c.Count,"simple single disk");
        for(int i=0;i<p.Count;i++){Check(p[i].y==.01f&&n[i]==Vector3.up,"flat raised contact");Check(c[i].r==(i==0?ink.r:edge.r)&&c[i].a==41,"gradient with stable surface class");}
        for(int i=0;i<ix.Count;i+=3)Check(Vector3.Cross(p[ix[i+1]]-p[ix[i]],p[ix[i+2]]-p[ix[i]]).y>0,"shadow up-winding");
        Console.WriteLine("PASS: "+checks+" street story pose/rotations/mesh LOD and soft contact gradient checks.");
    }
}
