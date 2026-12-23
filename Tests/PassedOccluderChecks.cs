using System;
using NeonExpress;
static class PassedOccluderChecks {
 static int n;
 static void Check(bool yes,string s){n++;if(!yes)throw new Exception(s);}
 static void Main(){
  var draft=new HazardGeometry(HazardKind.Beam);float w=0,d=0;
  foreach(var p in draft.pos){w=Math.Max(w,Math.Abs(p.x));d=Math.Max(d,Math.Abs(p.z));}
  var size=HazardGeometry.ColliderSize(HazardKind.Beam);w=Math.Max(w,size.x/2);d=Math.Max(d,size.z/2);
  Check(!HazardCourse.PassedBeamOcclusion(RouteTheme.Canyon,HazardKind.Beam,0,112,105,113,w,d),"approach at 112m normal");
  Check(HazardCourse.PassedBeamOcclusion(RouteTheme.Canyon,HazardKind.Beam,0,118,110,113,w,d),"passed beam between delayed camera and runner at 118m shadows only");
  Check(!HazardCourse.PassedBeamOcclusion(RouteTheme.Canyon,HazardKind.Beam,0,118,114,113,w,d),"camera already passed: normal");
  for(int deg=-30;deg<=30;deg++)foreach(RouteTheme theme in new[]{RouteTheme.Night,RouteTheme.Coast,RouteTheme.Snow,RouteTheme.Canyon})foreach(HazardKind kind in new[]{HazardKind.None,HazardKind.Barrier,HazardKind.Beam,HazardKind.Block,HazardKind.Lava}){
    float visual=(float)(Math.Abs(Math.Sin(deg*Math.PI/180))*w+Math.Abs(Math.Cos(deg*Math.PI/180))*d);
    float clear=visual+HazardFrame.Radius+.025f;
    foreach(float runner in new[]{-10,-.01f,0,clear-.01f,clear+.01f,5,12})foreach(float camera in new[]{-12,-1,0,visual+.01f,visual+.04f,7,30}){
      bool expected=theme==RouteTheme.Canyon&&kind==HazardKind.Beam&&runner>clear&&camera<visual+.025f;
      bool hit=HazardCourse.PassedBeamOcclusion(theme,kind,deg,runner,camera,0,w,d);
      Check(hit==expected,"camera/runner/beam bounds");
      Check(hit==HazardCourse.PassedBeamOcclusion(theme,kind,deg,runner,camera,0,w,d),"paused same input deterministic");
      Check(hit==HazardCourse.PassedBeamOcclusion(theme,kind,deg,runner-384,camera-384,-384,w,d),"rebase invariant");
    }
  }
  Console.WriteLine("PASS: "+n+" passed-beam camera visibility assertions; all non-Canyon maps and other obstacles untouched.");
 }
}
