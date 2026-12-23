using System;
using System.Collections.Generic;
using NeonExpress;
using UnityEngine;
class FrontiersChecks {
 static int n;
 static void Check(bool yes,string s){if(!yes)throw new Exception(s);++n;}
 static void Near(float a,float b,float e,string s){Check(Math.Abs(a-b)<e,s+": "+a+" vs "+b);}
 static void Main(){
   for(int raw=-32;raw<32;raw++)Check(RouteCatalog.Saved(raw)==(raw>=0&&raw<4?(RouteTheme)raw:RouteTheme.Coast),"validated saved route");
   var names=new HashSet<string>();var labels=new HashSet<string>();
   float[,] c=new float[4,96];int[] tris=new int[4];int maxVerts=0;
   for(int route=0;route<4;route++){
      RouteTheme t=(RouteTheme)route;RouteRibbon.SetTheme(t);
      Check(RouteCatalog.FromIndex(route+4)==t&&RouteCatalog.FromIndex(route-4)==t,"pager wraps");
      Check(names.Add(RouteCatalog.Name(t))&&RouteCatalog.Description(t).Length>12,"distinct selection");
      for(int i=0;i<3;i++)Check(labels.Add(RouteCatalog.Stop(t,128*i+2)),"distinct chapter");
      for(int j=0;j<96;j++)c[route,j]=RouteRibbon.Center(j*4);
      for(int k=-512;k<=2048;k++){
         float z=k*.25f;float cx=RouteRibbon.Center(z);Near(cx,RouteRibbon.Center(z+384),.00003f,"origin");
         float y=RouteRibbon.Yaw(z);Check(Math.Abs(y)<20,"wayfinding/collider yaw bound");
         for(int l=-1;l<=1;l++){var w=RouteRibbon.ToWorld(2.25f*l,.77f,z);Near(RouteRibbon.ToTrack(w).x,l*2.25f,.000003f,"input/track inversion");
            Check(Math.Abs(w.x)+.33f<RouteRibbon.GroundWidth*.5f,"ground reachability");}
      }
      if(route<2)continue;
      for(int preset=0;preset<2;preset++)for(int i=0;i<12;i++){
         var g=new ExpandedWorld(i,preset==1,t==RouteTheme.Snow);int pre=g.pos.Count,preix=g.indices.Count;
         Check(pre==g.colors.Count&&pre==g.norm.Count&&pre>700&&preix%3==0,"source streams");
         var terrain=new bool[3];
         for(int j=0;j<preix;j+=3){
            var a=g.pos[g.indices[j]];var b=g.pos[g.indices[j+1]];var q=g.pos[g.indices[j+2]];
            var normal=Vector3.Cross(b-a,q-a);Check(normal.sqrMagnitude>1e-14f,"degenerate triangle");
            for(int lane=0;lane<3;lane++){
               float center=(lane-1)*2.25f;
               if(Math.Abs(a.y)<.00001f&&Math.Abs(b.y)<.00001f&&Math.Abs(q.y)<.00001f&&normal.y>1&&Math.Min(a.x,Math.Min(b.x,q.x))<center-.9f&&Math.Max(a.x,Math.Max(b.x,q.x))>center+.9f&&Math.Max(a.z,Math.Max(b.z,q.z))-Math.Min(a.z,Math.Min(b.z,q.z))>31.99f)terrain[lane]=true;
            }
         }
         Check(terrain[0]&&terrain[1]&&terrain[2],"three authored decks");
         RouteRibbon.Bake(g.pos,g.norm,i,g.colors,g.indices);int ci=(route-2)*2+preset;tris[ci]+=g.indices.Count/3;maxVerts=Math.Max(g.pos.Count,maxVerts);
         for(int j=0;j<g.pos.Count;j++){
            var p=g.pos[j];Check(!float.IsNaN(p.x+p.y+p.z)&&!float.IsInfinity(p.x+p.y+p.z),"finite mesh");}
         for(int j=0;j<g.indices.Count;j++)Check(g.indices[j]>=0&&g.indices[j]<g.pos.Count,"index in baked mesh");
      }
   }
   for(int a=0;a<4;a++)for(int b=a+1;b<4;b++){
      float dif=0;for(int j=0;j<96;j++)dif=Math.Max(dif,Math.Abs(c[a,j]-c[b,j]));
      if(a==0&&b==1)Near(dif,0,.001f,"legacy routes preserved");else Check(dif>5,"new trajectory differs from every other one");
   }
   Check(tris[1]>tris[0]&&tris[3]>tris[2],"Ultra geometry is denser in both new maps");RouteRibbon.SetTheme(RouteTheme.Coast);
   Console.WriteLine("PASS: "+n+" four-route catalog/trajectory/three-lane meshes and indexing checks; baked triangles Balanced/Ultra: polar "+tris[0]+"/"+tris[1]+", canyon "+tris[2]+"/"+tris[3]+", max section vertices "+maxVerts+". No device FPS claim.");
 }
}
