using System;
using NeonExpress;
static class HazardPoolChecks {
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static int Main(){
  int count=0,lastFirst=-1;
  for(double dist=0;dist<24000;dist+=1.25){
   int first=HazardCourse.FirstPooledRow(dist);
   int current=Math.Max(0,(int)Math.Floor((dist-EncounterPlan.First)/EncounterPlan.Spacing));
   Check(first>=0&&first>=lastFirst&&current>=first&&current<first+HazardCourse.Capacity,"runner row in pool");
   Check(EncounterPlan.Z(first+HazardCourse.Capacity-1)>dist+130,"far lookahead");
   if(first>0)Check(EncounterPlan.Z(first-1)<dist-58,"recycle only far behind");
   float runnerLocal=(float)(dist%384),beforeCycle=runnerLocal+384;
   int[] occupied=new int[HazardCourse.Capacity];
   for(int r=first;r<first+HazardCourse.Capacity;r++){
    occupied[r%HazardCourse.Capacity]++;
    float p=HazardCourse.LocalZ(r,dist-runnerLocal);
    float oldP=HazardCourse.LocalZ(r,dist-beforeCycle);
    Check(Math.Abs((p-runnerLocal)-(EncounterPlan.Z(r)-dist))<.004,"distance geometry identity");
    Check(Math.Abs((oldP-p)-384)<.005,"coordinate rebase exact enough for solid");
    count++;
   }
   for(int i=0;i<occupied.Length;i++)Check(occupied[i]==1,"pool slot unique");
   lastFirst=first;
  }
  Console.WriteLine("PASS: "+count+" pooled row positions over 24km, no alias, early recycle or floating-origin discrepancy.");
  return 0;
 }
}
