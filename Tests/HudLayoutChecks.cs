using System;
using System.Collections.Generic;
using UnityEngine;
using NeonExpress;
static class HudLayoutChecks {
 static int count,compact;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);count++;}
 static bool Overlap(Rect a,Rect b)=>a.xMin<b.xMax-.0001f&&b.xMin<a.xMax-.0001f&&a.yMin<b.yMax-.0001f&&b.yMin<a.yMax-.0001f;
 static void In(Rect r,HudLayout l,string name){
  Check(r.width>0&&r.height>0&&r.xMin>=-.001f&&r.yMin>=-.001f&&
      r.xMax<=l.Width+.001f&&r.yMax<=l.Height+.001f,name+" within safe area");
 }
 static void Hit(Rect r,HudLayout l,float dpi,string name){
  In(r,l,name);
  Check(r.width+.001f>=l.Target&&r.height+.001f>=l.Target,name+" requested tap extent");
  if(l.Target>=l.RequestedTarget-.001f)
   Check(l.PhysicalDp(r.width,dpi)>=47.999f&&l.PhysicalDp(r.height,dpi)>=47.999f,name+" at least 48dp");
 }
 static void Distinct(List<Rect> items){
  for(int i=0;i<items.Count;i++)for(int j=i+1;j<items.Count;j++)Check(!Overlap(items[i],items[j]),"no adjacent tap-region overlap");
 }
 static void Layout(float width,float height,float dpi,float x=0,float y=0){
  var l=HudLayout.Create(new Rect(x,y,width,height),dpi);
  var pause=l.PauseButton;var dash=l.DashButton;var fork=l.ForkNotice;
  Hit(pause,l,dpi,"pause");Hit(dash,l,dpi,"dash");In(fork,l,"fork");
  Check(!Overlap(pause,dash)&&!Overlap(fork,dash)&&!Overlap(fork,pause),"running control separation");
  Check(l.RunningButtonAt(l.ScreenPoint(pause.center))==1,"pause ownership at correct screen position");
  Check(l.RunningButtonAt(l.ScreenPoint(dash.center))==2,"dash ownership at correct screen position");
  Check(l.RunningButtonAt(l.ScreenPoint(new Vector2(l.Width/2,l.Height/2)))==0,"ordinary center swipe not claimed");
  foreach(Rect r in new[]{pause,dash}){
   Check(l.RunningButtonAt(l.ScreenPoint(new Vector2(r.xMin-.05f,r.center.y)))==0,"adjacent left swipe not claimed");
   Check(l.RunningButtonAt(l.ScreenPoint(new Vector2(r.center.x,r.yMin-.05f)))==0,"adjacent top swipe not claimed");
   Vector2 p=new Vector2(r.center.x,r.center.y),back=l.LocalPoint(l.ScreenPoint(p));
   Check((p-back).sqrMagnitude<.0001f,"safe-area origin and top/bottom transform");
  }
  var graphicRows=new List<Rect>{l.FpsLightsButton(false),l.FpsLightsButton(true)};
  foreach(var r in graphicRows)Hit(r,l,dpi,"diagnostics/shadows hit target");Distinct(graphicRows);
  var menu=new List<Rect>();
  if(l.CompactDepot){
   compact++;menu.Add(l.CompactHeaderQuality);menu.Add(l.CompactHeaderHelp);
   for(int i=0;i<3;i++)menu.Add(l.CompactDepotChoice(i));
  }else{
   menu.Add(l.NormalHeaderQuality);menu.Add(l.NormalHeaderHelp);
   for(int i=0;i<2;i++)menu.Add(l.NormalMap(i));
   for(int i=0;i<3;i++)menu.Add(l.NormalHero(i));
   menu.Add(l.NormalStart);
  }
  foreach(Rect r in menu)Hit(r,l,dpi,"depot action");Distinct(menu);
  Check(l.CompactDepot||!Overlap(l.NormalHeader,l.NormalMenu),"normal preview and menu panels are separate");
  var pbuttons=new List<Rect>();float b=l.ButtonHeight;
  if(l.CompactPause){
   float cw=l.Width-12,h=124+2*b,xx=6,yy=(l.Height-h)*.5f,ww=(cw-18)*.5f;
   pbuttons.Add(new Rect(xx+6,yy+100,ww,b));pbuttons.Add(new Rect(xx+12+ww,yy+100,ww,b));
   pbuttons.Add(new Rect(xx+6,yy+108+b,ww,b));pbuttons.Add(new Rect(xx+12+ww,yy+108+b,ww,b));
  }else{
   float cw=l.CenterWidth,h=168+3*b+18,xx=(l.Width-cw)*.5f,yy=(l.Height-h)*.5f,ww=(cw-42)*.5f;
   pbuttons.Add(new Rect(xx+18,yy+130,cw-36,b));pbuttons.Add(new Rect(xx+18,yy+142+b,cw-36,b));
   pbuttons.Add(new Rect(xx+18,yy+151+2*b,ww,b));pbuttons.Add(new Rect(xx+24+ww,yy+151+2*b,ww,b));
  }
  foreach(Rect r in pbuttons)Hit(r,l,dpi,"pause menu action");Distinct(pbuttons);
  var cbuttons=new List<Rect>();
  if(l.CompactCrash){
   float cw=l.Width-12,h=268+2*b,yy=(l.Height-h)*.5f;
   cbuttons.Add(new Rect(14,yy+244,cw-16,b));cbuttons.Add(new Rect(14,yy+252+b,cw-16,b));
  }else{
   float cw=l.CenterWidth,h=348+2*b,xx=(l.Width-cw)*.5f,yy=(l.Height-h)*.5f;
   cbuttons.Add(new Rect(xx+16,yy+322,cw-32,b));cbuttons.Add(new Rect(xx+16,yy+330+b,cw-32,b));
  }
  foreach(Rect r in cbuttons)Hit(r,l,dpi,"crash action");Distinct(cbuttons);
  Hit(new Rect((l.Width-l.CenterWidth)*.5f+12,(l.Height-422-b)*.5f+404,l.CenterWidth-24,b),l,dpi,"help close");
 }
 static int Main(){
  var profiles=new float[][]{
   new[]{720f,1280,260},new[]{1080f,1920,420},new[]{1080f,2400,440},new[]{1260f,2750,460},
   new[]{1170f,2532,460},new[]{768f,1024,180},new[]{1440f,3200,560},new[]{360f,640,160},
   new[]{1920f,1080,160},new[]{960f,600,0},new[]{600f,960,300},new[]{320f,568,160},
   new[]{1080f,2214,480},new[]{360f,620,480},new[]{500f,900,480},new[]{480f,800,400},
   new[]{400f,720,480},new[]{720f,1000,560}
  };
  foreach(var p in profiles)Layout(p[0],p[1],p[2],17,38);
  // Stress portrait dimensions and density while still allowing 48dp in the requested physical space.
  foreach(float w in new[]{360f,400,480,600,720,1080,1260})
   foreach(float aspect in new[]{1.55f,1.8f,2.1f,2.3f})
    foreach(float dpi in new[]{160f,240,320,400,480,560}){
     float h=w*aspect;var l=HudLayout.Create(new Rect(31,52,w,h),dpi);
     if(l.RequestedTarget<=l.Target+.001f)Layout(w,h,dpi,31,52);
    }
  var extreme=HudLayout.Create(new Rect(17,38,360,620),480);
  Check(extreme.CompactDepot&&extreme.PhysicalDp(extreme.DashButton.height,480)>=47.999f,
     "previous 25.6dp extreme now has true 48dp dash and compact depot");
  Console.WriteLine("PASS: "+count+" safe-area/hit/overlap assertions, "+compact+" compact layouts. No engine/input-event or phone claim.");
  return 0;
 }
}
