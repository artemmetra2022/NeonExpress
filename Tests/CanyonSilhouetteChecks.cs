using UnityEngine;
using NeonExpress;
using System;
static class CanyonSilhouetteChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static void Main(){
  // Analytic ridge uses exact same shared 32m boundary samples including lap seam;
  // both LODs use these values and differ only in subdivision between endpoints.
  for(int id=0;id<12;id++)for(int s=-1;s<=1;s+=2)for(int c=0;c<7;c++){
   float a=ExpandedWorld.CanyonRidgeHeight(id,c,32,s),b=ExpandedWorld.CanyonRidgeHeight((id+1)%12,c,0,s);
   Check(a==b,"exact shared boundary and lap ridge seam "+id+"/"+c);
  }
  foreach(bool high in new[]{true,false}){
   int landmarks=0,cc0=0,total=0,totalV=0,max=0;RouteRibbon.SetTheme(RouteTheme.Canyon);
   for(int i=0;i<12;i++){
    var g=new ExpandedWorld(i,high,false);int kind=ExpandedWorld.SilhouetteKind(i);
    Check((kind>0)==(g.NewSilhouetteTriangles>0),"new unique silhouettes only in sections 2,7,9");
    if(kind>0){landmarks++;Check(g.NewSilhouetteVertices>160&&g.NewSilhouetteTriangles>80,"actual landmark geometry not painted silhouette");Console.WriteLine("Kind "+kind+" / "+(high?"Ultra":"Balanced")+": "+g.NewSilhouetteTriangles+" actual triangles, "+g.NewSilhouetteVertices+" vertices");}
    if(ExpandedWorld.UsesSandstoneOutcrop(i))cc0++;
    RouteRibbon.Bake(g.pos,g.norm,i,g.colors,g.indices);Check(g.pos.Count<65535,"16-bit baked tile");max=Math.Max(max,g.pos.Count);totalV+=g.pos.Count;total+=g.indices.Count/3;
   }
   Check(landmarks==3&&cc0==6,"3 silhouettes and exactly 6 CC0 outcrop sections per lap");
   Console.WriteLine("Canyon "+(high?"Ultra":"Balanced")+": "+totalV+" baked vertices, "+total+" triangles, max section "+max+" vertices, 12 section draws.");
  }
  Console.WriteLine("PASS: "+checks+" seam, unique silhouette, model instance and 16-bit mesh checks; no Unity Play Mode claim.");
 }
}
