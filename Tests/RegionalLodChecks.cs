using UnityEngine;
using NeonExpress;
using System;
static class RegionalLodChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static long Bytes(ExpandedWorld g)=>28L*g.pos.Count+2L*g.indices.Count; // standard position+normal+Color32, 16-bit indices; excludes Unity/driver overhead
 static int Pick(int lane,double distance,float forkDistance,RunProgress p){
    // Same conservative safe-lane rule as Linux proof tour, on actual RunProgress hazard rows.
    int row=EncounterPlan.Upcoming(distance-1.6);if(forkDistance<22f)return -1;
    if(EncounterPlan.Z(row)-distance>30)return 0;
    if(p.HazardAt(row,lane)==HazardKind.None)return lane;
    int target=-2,best=99;for(int l=-1;l<=1;l++)if(p.HazardAt(row,l)==HazardKind.None&&Math.Abs(l-lane)<best){target=l;best=Math.Abs(l-lane);}return target;
 }
 static void Trace(RouteTheme theme,int fps,int[] hi,int[] lo){
    float dt=1f/fps;var m=new RunnerKinematics();var p=new RunProgress();var world=RouteRibbon.ToWorld(0,0,0);
    bool[] prev=new bool[12],known=new bool[12];int frames=0,wraps=0,switches=0,nearMax=0;long mixed=0,all=0,mixedVisible=0,allVisible=0;
    while(m.Distance<820){
      double before=m.Distance;Vector3 start=world;Vector3 a=RouteRibbon.ToTrack(start);int target=Pick(m.Lane,before,p.ForkDistance,p);Check(target>=-1&&target<=1,"automatic route has safe lane");
      var input=new RunnerInputFrame();if(target!=m.Lane)input.Add(target<m.Lane?Gesture.Left:Gesture.Right);
      var step=m.Advance(input,a.x,dt,world.y<=.0001f,p.Speed(13),RunnerMotor.LaneWidth,13,2.05f,24,.72f);
      step.X+=RouteRibbon.Center(start.z+step.Z)-RouteRibbon.Center(start.z);world+=new Vector3(step.X,step.Y,step.Z);world.y=Math.Max(0,world.y);m.Contact(world.y<=.0001f,false,world.z-start.z);
      Vector3 b=RouteRibbon.ToTrack(world);p.Advance(before,m.Distance,a.x,b.x,dt);
      double offset=m.Distance-world.z;int next=EncounterPlan.Upcoming(before-2);
      for(int row=Math.Max(0,next-1);row<=next+1;row++){
       double hz=EncounterPlan.Z(row);float hLocal=(float)(hz-offset);
       for(int l=-1;l<=1;l++){
        HazardKind kind=p.HazardAt(row,l);if(kind==HazardKind.None)continue;
        Vector3 sz=HazardGeometry.ColliderSize(kind),ct=HazardGeometry.ColliderCenter(kind);float extent=sz.z*.5f+.32f;
        if(m.Distance<hz-extent||before>hz+extent)continue;
        float obstacleX=RouteRibbon.ToWorld(l*RunnerMotor.LaneWidth,0,hLocal).x;
        float gA=Math.Max(Math.Abs(start.x-obstacleX)-(.32f+sz.x*.5f),Math.Max(start.y-(ct.y+sz.y*.5f),(ct.y-sz.y*.5f)-(start.y+RunnerMotor.Standing)));
        float gB=Math.Max(Math.Abs(world.x-obstacleX)-(.32f+sz.x*.5f),Math.Max(world.y-(ct.y+sz.y*.5f),(ct.y-sz.y*.5f)-(world.y+RunnerMotor.Standing)));
        Check(gA>0&&gB>0,"conservative route obstacle clearance");
       }
      }
      bool wrapped=world.z>=RouteRibbon.Period;if(wrapped){world.z-=RouteRibbon.Period;wraps++;}
      int first=RegionalLodPolicy.FirstSection(world.z),highCount=0;float cam=world.z-5.05f;
      for(int j=0;j<12;j++){
       float z=RegionalLodPolicy.SectionStart(j,first,12),distance=RegionalLodPolicy.Distance(world.z,z);
       bool selected=RegionalLodPolicy.High(theme,true,known[j],prev[j],world.z,z);
       Check(distance>70||selected,"near high");Check(distance<92||!selected,"far low");
       Check(!RegionalLodPolicy.High(theme,false,true,selected,world.z,z),"Balanced always low");
       Check(RegionalLodPolicy.High(theme,true,true,selected,world.z,z)==selected,"stationary pause does not flap");
       if(wrapped){float oldZ=RegionalLodPolicy.SectionStart(j,RegionalLodPolicy.FirstSection(world.z+384f),12);
         Check(Math.Abs(distance-RegionalLodPolicy.Distance(world.z+384f,oldZ))<.0002f,"origin rebase invariant distance");}
       if(known[j]&&selected!=prev[j])switches++;known[j]=true;prev[j]=selected;
       int triangles=selected?hi[j]:lo[j];if(selected)highCount++;
       mixed+=triangles;all+=hi[j];
       // Conservative Z-only approximation of sections eligible for the real 270m forward camera;
       // no GPU frustum/occlusion claims. Count whole eligible static mesh batches.
       if(z+32>=cam&&z<=cam+270){mixedVisible+=triangles;allVisible+=hi[j];}
      }
      nearMax=Math.Max(nearMax,highCount);Check(highCount>=3&&highCount<=6,"bounded near mesh set");Check(++frames<fps*100,"automatic tour finishes");
    }
    Check(wraps>=2&&Math.Abs(world.z+wraps*384-m.Distance)<.03,"two complete route periods with actual kinematics/rebase");
    Console.WriteLine(theme+" @ "+fps+" Hz numeric motion: "+m.Distance.ToString("0.0")+"m, "+wraps+" rebases, "+switches+" batch swaps, max "+nearMax+" high of 12; all loaded mean "+(mixed/(double)frames).ToString("0")+" vs "+(all/(double)frames).ToString("0")+" triangles ("+(100.0*(1-mixed/(double)all)).ToString("0.0")+"% fewer); camera Z-window "+(mixedVisible/(double)frames).ToString("0")+" vs "+(allVisible/(double)frames).ToString("0")+" ("+(100.0*(1-mixedVisible/(double)allVisible)).ToString("0.0")+"% fewer).");
 }
 static void Main(){
    foreach(var theme in new[]{RouteTheme.Snow,RouteTheme.Canyon}){
      Check(!RegionalLodPolicy.High(theme,true,false,false,0,80),"first reading/restart defaults low in hysteresis band");
      Check(RegionalLodPolicy.High(theme,true,true,true,0,80),"hold previous high before exit");
      Check(!RegionalLodPolicy.High(theme,true,true,false,0,80),"hold previous low before entry");
      Check(RegionalLodPolicy.High(theme,true,true,false,0,70),"near threshold enters high");
      Check(!RegionalLodPolicy.High(theme,true,true,true,0,92),"far threshold exits high");
      Check(RegionalLodPolicy.Distance(100,50)==18&&RegionalLodPolicy.Distance(80,60)==0,"distance to section interval not centre");
      RouteRibbon.SetTheme(theme);int[] hi=new int[12],lo=new int[12];long hv=0,lv=0,hm=0,lm=0;
      for(int i=0;i<12;i++){
       var H=new ExpandedWorld(i,true,theme==RouteTheme.Snow);var L=new ExpandedWorld(i,false,theme==RouteTheme.Snow);
       RouteRibbon.Bake(H.pos,H.norm,i,H.colors,H.indices);RouteRibbon.Bake(L.pos,L.norm,i,L.colors,L.indices);
       Check(H.pos.Count<65535&&L.pos.Count<65535,"16-bit baked budgets");
       hi[i]=H.indices.Count/3;lo[i]=L.indices.Count/3;Check(hi[i]>lo[i],"real reduction each tile");hv+=H.pos.Count;lv+=L.pos.Count;hm+=Bytes(H);lm+=Bytes(L);
      }
      Console.WriteLine(theme+" actual prewarmed payload: Ultra-only "+hm+" B ("+hv+" vertices), Balanced-only "+lm+" B ("+lv+" vertices), both "+(hm+lm)+" B; "+(12)+" section draws maximum independent of quality choice; no texture changes.");
      foreach(int fps in new[]{30,60,120})Trace(theme,fps,hi,lo);
    }
    foreach(var theme in new[]{RouteTheme.Night,RouteTheme.Coast})foreach(float z in new[]{0f,30f,384f,2048f}){
      Check(RegionalLodPolicy.High(theme,true,true,false,z,1000),"legacy high profile unchanged");Check(!RegionalLodPolicy.High(theme,false,true,true,z,1000),"legacy low policy unchanged");
    }
    Console.WriteLine("PASS: "+checks+" regional LOD checks; actual numeric automatic routes, baked mesh payloads; not Unity Play Mode, camera-frustum or Android FPS.");
 }
}
