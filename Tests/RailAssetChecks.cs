using UnityEngine;
using NeonExpress;
using System;
using System.Collections.Generic;
using System.IO;
static class RailAssetChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static bool RGB(Color32 c,int hex,byte alpha){return c.r==(byte)(hex>>16)&&c.g==(byte)(hex>>8)&&c.b==(byte)hex&&c.a==alpha;}
 static HashSet<string> Contact(ExpandedWorld g,int section){
  int cars=section==2?2:3;var results=new HashSet<string>();var axles=new Dictionary<int,int>();
  for(int i=0;i<g.pos.Count;i++){
   Vector3 p=g.pos[i];Color32 c=g.colors[i];float x=p.x-7.85f;
   if(!RGB(c,0x2f2f2f,43)||Math.Abs(p.y+.1155f)>.0006f||Math.Abs(x)<.70f||Math.Abs(x)>.85f)continue;
   int z=(int)Math.Round(p.z*1000),sign=x>0?1:2;axles.TryGetValue(z,out int bits);axles[z]=bits|sign;
   results.Add((int)Math.Round(x*2000)+":"+z);
  }
  Check(axles.Count==4*cars,"four axle contacts on each car");
  foreach(int mask in axles.Values)Check(mask==3,"both wheel treads at same axle position");
  Check(results.Count>=cars*16,"all axle tread edges");
  return results;
 }
 static void Rail(ExpandedWorld g){
  int edges=0;bool[] rails=new bool[2];
  for(int t=0;t<g.indices.Count;t+=3){
   int a=g.indices[t],b=g.indices[t+1],c=g.indices[t+2];if(!RGB(g.colors[a],0x9caba8,43))continue;
   Vector3 p=g.pos[a],q=g.pos[b],r=g.pos[c];
   if(Math.Abs(p.y+.1155f)<.001f&&Math.Abs(q.y+.1155f)<.001f&&Math.Abs(r.y+.1155f)<.001f&&g.norm[a].y>.99f){
    float lx=Math.Min(p.x,Math.Min(q.x,r.x)),hx=Math.Max(p.x,Math.Max(q.x,r.x));for(int sign=-1;sign<=1;sign+=2)if(lx<7.85f+sign*.8f&&hx>7.85f+sign*.8f)rails[(sign+1)/2]=true;edges++;
   }
  }
  Check(edges==4&&rails[0]&&rails[1],"original two railheads and gauge unchanged");
 }
 static void Export(ExpandedWorld g,int id,string path){
  RouteRibbon.SetTheme(RouteTheme.Canyon);RouteRibbon.Bake(g.pos,g.norm,id,g.colors,g.indices);
  using(var w=new BinaryWriter(File.Create(Path.Combine(path,"1_"+id+".bin")))){int v=g.pos.Count;w.Write(v);w.Write(g.indices.Count);for(int k=0;k<v;k++){Vector3 p=g.pos[k],n=g.norm[k];Color32 c=g.colors[k];w.Write(p.x);w.Write(p.y);w.Write(p.z);w.Write(n.x);w.Write(n.y);w.Write(n.z);w.Write(c.r/255f);w.Write(c.g/255f);w.Write(c.b/255f);w.Write(c.a/255f);}foreach(int i in g.indices)w.Write(i);}
 }
 static void Main(string[] args){
  for(int i=0;i<3;i++){
   var high=new ExpandedWorld(i,true,false);var low=new ExpandedWorld(i,false,false);Rail(high);Rail(low);
   Check(Contact(high,i).SetEquals(Contact(low,i)),"original wheel contact geometry unchanged by LOD");
   Check(high.pos.Count>low.pos.Count&&high.indices.Count>low.indices.Count,"both profiles have real savings");
  }
  if(args.Length>0)for(int i=0;i<12;i++)Export(new ExpandedWorld(i,false,false),i,args[0]);
  Console.WriteLine("PASS: "+checks+" CC0 train contact, rail-head geometry and LOD tests across actual CanyonTrain entrypoint (static; not Unity Play Mode).");
 }
}
