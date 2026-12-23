// Pure offline export directly from the actual LavaCourse.VisualPoint method.
using System;
using System.IO;
using UnityEngine;
using NeonExpress;
static class ExportLavaVisual {
 static void Main(string[] args){
  if(args.Length!=1)throw new ArgumentException("mesh export directory");
  RouteRibbon.SetTheme(RouteTheme.Canyon);
  LavaSpec spec;if(!LavaPlan.TryAt(0,out spec))throw new Exception("expected initial lava pool");
  float z=(float)spec.Z;int count=0;
  using(var w=new BinaryWriter(File.Create(Path.Combine(args[0],"lava-first.bin")))){
   for(int j=0;j<12;j++)for(int i=0;i<20;i++){
    foreach(int k in new[]{j*21+i,(j+1)*21+i,j*21+i+1,j*21+i+1,(j+1)*21+i,(j+1)*21+i+1}){
     Vector2 uv;Vector3 v=LavaCourse.VisualPoint(k%21,k/21,spec,z,out uv);
     w.Write(v.x);w.Write(v.y);w.Write(v.z+z);w.Write(uv.x);w.Write(uv.y);count++;
    }
   }
  }
  Console.WriteLine("EXPORTED actual LavaCourse.VisualPoint: "+count/3+" triangles at "+z+"m, lateral "+spec.X);
 }
}
