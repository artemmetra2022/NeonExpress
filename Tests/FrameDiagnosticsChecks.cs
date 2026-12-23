using System;
using UnityEngine;
using NeonExpress;
static class FrameDiagnosticsChecks {
 static int count;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);count++;}
 static void Near(double a,double b,double tolerance,string name)=>Check(Math.Abs(a-b)<tolerance,name+": "+a);
 static double Push(FrameDiagnostics p,double now,double step,int n,int w=1260,int h=2750,bool ultra=true){
  for(int i=0;i<n;i++){now+=step;p.Observe(true,now,w,h,ultra);}return now;
 }
 static int Main(){
  foreach(bool enabled in new[]{false,true})
   foreach(bool focus in new[]{false,true})
    foreach(bool paused in new[]{false,true})
     foreach(bool ignoreFocus in new[]{false,true})
      Check(FrameDiagnostics.CanSample(enabled,focus,paused,ignoreFocus)==(enabled&&!paused&&(focus||ignoreFocus)),"independent focus and pause gates");
  var d=new FrameDiagnostics();d.Observe(true,0,1260,2750,true);
  Check(!d.HasReading&&d.SampleCount==0,"start timestamp, not a fabricated frame");
  double t=Push(d,0,1.0/120,242);
  Check(d.HasReading&&d.SampleCount>=240,"stable sample");
  Near(d.Fps,120,.001,"mean true FPS");Near(d.P95Milliseconds,1000.0/120,.001,"120fps p95");
  d.Observe(false,t+30,1260,2750,true);
  Check(!d.HasReading&&d.SampleCount==0,"pause clears");
  t+=31;d.Observe(true,t,1260,2750,true);Check(d.SampleCount==0,"resume discards pause interval");
  t=Push(d,t,1.0/60,122);
  Near(d.Fps,60,.001,"resume fps");Near(d.P95Milliseconds,1000.0/60,.001,"resume p95");
  t+=.01;d.Observe(true,t,900,2000,true);
  Check(!d.HasReading&&d.SampleCount==0&&d.Width==900&&d.Height==2000,"surface change cohort reset");
  t=Push(d,t,.01,100,900,2000,true);
  t+=.01;d.Observe(true,t,900,2000,false);
  Check(!d.HasReading&&d.SampleCount==0&&!d.Ultra,"preset change cohort reset");
  var exact=new FrameDiagnostics();exact.Observe(true,0,1,1,false);
  t=0;for(int i=0;i<100;i++){t+=i<94?.01:.10;exact.Observe(true,t,1,1,false);}
  Check(exact.HasReading,"outliers included");
  Near(exact.P95Milliseconds,100,.001,"tail of outlier distribution");
  Check(exact.Fps<80,"hitch reduces mean FPS");
  var verySlow=new FrameDiagnostics();verySlow.Observe(true,0,1,1,false);
  verySlow.Observe(true,1.25,1,1,false);
  Check(verySlow.HasReading,"slow rendering is measured, not masked as loading");
  Near(verySlow.Fps,.8,.001,"very slow FPS");Near(verySlow.P95Milliseconds,1250,.001,"long stall p95");
  // Requested frame cap, monitor rate and measured frames are three independent quantities.
  var capped=new FrameDiagnostics();capped.Observe(true,0,1260,2750,true,120);capped.SetPanelHz(144);
  t=0;for(int i=0;i<122;i++){t+=1.0/60;capped.Observe(true,t,1260,2750,true,120);}
  Check(capped.HasReading&&capped.TargetFps==120&&capped.PanelHz==144,"requested and panel rates independent");
  Near(capped.Fps,60,.001,"actual FPS does not follow request or panel Hz");
  Near(capped.P95Milliseconds,1000.0/60,.001,"actual p95 independent");
  t+=.01;capped.Observe(true,t,1260,2750,true,30);
  Check(capped.TargetFps==30&&capped.SampleCount==0&&!capped.HasReading&&capped.PanelHz==0,"changed target resets measurement cohort and old display data");
  capped.SetPanelHz(119.88);for(int i=0;i<61;i++){t+=1.0/30;capped.Observe(true,t,1260,2750,true,30);}
  Near(capped.Fps,30,.001,"new cohort actual FPS");Near(capped.PanelHz,119.88,.00001,"noninteger refresh rate is preserved");
  foreach(double invalid in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-1.0,0.0}){
   capped.SetPanelHz(invalid);Check(capped.PanelHz==0,"unknown display mode never fabricated");
  }
  foreach(float w in new[]{360,400,480,600,720,1080,1260})
   foreach(float aspect in new[]{1.55f,1.8f,2.1f,2.3f})
    foreach(float dpi in new[]{160,240,320,400,480,560}){
      var l=HudLayout.Create(new Rect(17,25,w,w*aspect),dpi);var a=l.HelpDiagnostics;var b=l.HelpClose;
      Check(a.xMin>=0&&a.xMax<=l.Width+.01f&&a.yMin>=0&&b.yMax<=l.Height+.01f&&a.yMax<=b.yMin,"help rows safe");
      Check(a.height>=l.Target&&b.height>=l.Target&&a.width>=l.Target&&b.width>=l.Target,"help touch sizes");
      var box=l.FpsSettingsPanel;var info=l.FpsSettingsInfo;
      Check(box.xMin>=0&&box.yMin>=0&&box.xMax<=l.Width+.01f&&box.yMax<=l.Height+.01f,"FPS sheet bounds");
      Check(info.height>=45&&info.yMax<=l.FpsSettingsRow(0).yMin,"FPS explanation stays visible");
      for(int k=0;k<3;k++){
       var row=l.FpsSettingsRow(k);
       Check(row.width>=l.Target&&row.height>=l.Target&&row.xMin>=box.xMin&&row.xMax<=box.xMax+.01f&&row.yMin>=box.yMin&&row.yMax<=box.yMax+.01f,"FPS settings target and safe area");
       if(k>0)Check(l.FpsSettingsRow(k-1).yMax<=row.yMin,"FPS settings rows never overlap");
      }
      var diagnostic=l.RunningDiagnostics;
      Check(diagnostic.xMin>=0&&diagnostic.xMax<=l.Width&&diagnostic.yMax<=l.ForkNotice.yMin+.01f,"FPS info clear of route-fork notice");
    }
  Console.WriteLine("PASS: "+count+" frame cohort / help layout checks (numerical; no measured phone performance).");
  return 0;
 }
}
