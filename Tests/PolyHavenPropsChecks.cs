using System;
using UnityEngine;
using NeonExpress;
static class PolyHavenPropsChecks {
 static int n;
 static void Check(bool yes,string s){if(!yes)throw new System.Exception(s);n++;}
 static bool ColorEq(Color32 a,Color32 b)=>a.r==b.r&&a.g==b.g&&a.b==b.b&&a.a==b.a;
 static int Find(ExpandedWorld g,PolyHavenProps.DraftVertex[] src,bool lamp,int start){
   // Matching contiguous first 12 colours is a fast prefilter; compare every subsequent vertex.
   for(int i=start;i<=g.pos.Count-src.Length;i++){
     if(Mathf.Abs(g.pos[i].x)<(lamp?4.7f:5.0f))continue;
     int k=0;
     while(k<src.Length&&ColorEq(g.colors[i+k],src[k].Color))k++;
     if(k==src.Length)return i;
   }
   return -1;
 }
 static void Main(){
  int count=0;
  foreach(bool lamp in new[]{true,false})foreach(bool ultra in new[]{true,false}){
    var src=PolyHavenProps.Model(lamp,ultra);
    int expected=lamp?(ultra?2502:652):(ultra?3199:899);
    Check(src.Length==expected*3,"authored CC0 packed triangle count");
    float minY=float.MaxValue,maxY=float.MinValue,minX=float.MaxValue,maxX=float.MinValue;
    int emit=0;var col=new System.Collections.Generic.HashSet<uint>();
    for(int k=0;k<src.Length;k++){
     Vector3 p=src[k].Pos;
     Check(!float.IsNaN(p.x+p.y+p.z)&&!float.IsInfinity(p.x+p.y+p.z),"finite packed positions");
     minY=Math.Min(minY,p.y);maxY=Math.Max(maxY,p.y);minX=Math.Min(minX,p.x);maxX=Math.Max(maxX,p.x);
     var c=src[k].Color;col.Add((uint)(c.r<<16|c.g<<8|c.b));if(c.a==255)emit++;
    }
    Check(minY<.005f&&maxY>(lamp?3.8f:2.4f),"grounded real geometry dimensions");
    Check(maxX-minX>(lamp?.70f:2.68f),"real geometry width");Check(col.Count>100,"UV-derived colour range");
    Check(lamp?emit>50:emit==0,"lamp glass emission separate from rock");
    for(int i=0;i<36;i+=3){
      var a=src[i].Pos;var b=src[i+1].Pos;var c=src[i+2].Pos;
      Check(Vector3.Cross(b-a,c-a).sqrMagnitude>1e-10,"valid triangle");
    }
    for(int id=0;id<12;id++){
      if(lamp&&id>=8)continue;
      if(!lamp&&!ExpandedWorld.UsesSandstoneOutcrop(id)){var absent=new ExpandedWorld(id,ultra,false);Check(Find(absent,src,false,0)<0,"no duplicate outcrop in varied landscape "+id);continue;}
      var g=new ExpandedWorld(id,ultra,lamp);
      int first=Find(g,src,lamp,0);
      Check(first>=0,"real CC0 data appears in selected section "+id);count++;
      for(int k=0;k<src.Length;k++)Check(Mathf.Abs(g.pos[first+k].x)>3.10f,"left/right running envelope");
      int next=Find(g,src,lamp,first+src.Length);
      Check(lamp?next>=0:next<0,"planned model instance count");
      if(lamp){count++;for(int k=0;k<src.Length;k++)Check(Mathf.Abs(g.pos[next+k].x)>3.10f,"second lamp outside course");}
    }
  }
  Console.WriteLine("PASS: "+n+" packed source, UV colour, dimensions, and copied geometry/clearance checks; "+count+" actual instances across both quality presets (no Unity PlayMode).");
 }
}
