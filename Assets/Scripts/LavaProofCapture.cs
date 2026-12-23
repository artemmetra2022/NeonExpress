#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
 public sealed partial class ProofCapture {
  bool lavaProofOK;
  // Conservative exact rectangles from the current real Running overlay, including
  // the largest optional FPS diagnostics panel. No proof-only removal of the UI.
  public static bool FarLavaHudFree(HudLayout l,Vector2 point, bool fork){
   var p=l.PauseButton;var d=l.DashButton;
   return !new Rect(14,14,l.MetrePanelWidth,78).Contains(point)
       &&!new Rect(14,99,152,53).Contains(point)
       &&!l.RunningDiagnostics.Contains(point)
       &&!p.Contains(point)
       &&!new Rect(p.xMax-98,p.yMax+8,98,42).Contains(point)
       &&!new Rect(d.x,d.y,d.width,d.height+30).Contains(point)
       &&!new Rect(14,l.Height-47,150,31).Contains(point)
       &&!new Rect(170,l.Height-33,Mathf.Max(0,l.Width-184),22).Contains(point)
       &&(!fork||!l.ForkNotice.Contains(point));
  }
  static MeshRenderer MoltenRenderer(float z){
   foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
    if(r.name.StartsWith("Canyon molten fissure")&&r.enabled&&r.sharedMaterial&&r.sharedMaterial.shader.name=="NeonExpress/Canyon Lava"&&r.sharedMaterial.shader.isSupported&&Mathf.Abs(r.transform.position.z-z)<.15f)return r;
   return null;
  }
  static bool MoltenRendererPresent(float z)=>MoltenRenderer(z)!=null;
  // A warm background alone does NOT prove lava: require a substantial delta
  // against the same pose, camera, clock and HUD without only this lava renderer.
  public static bool FarLavaPixelChanged(Color on,Color off){
   float delta=Mathf.Max(Mathf.Abs(on.r-off.r),Mathf.Max(Mathf.Abs(on.g-off.g),Mathf.Abs(on.b-off.b)));
   return on.r>.68f&&on.r-on.b>.32f&&on.g>.12f&&on.g-on.b>.045f&&delta>.09f&&(on.r>off.r+.035f||on.g>off.g+.08f);
  }
  public static bool FarLavaDistribution(int changed,int bands,float span,float projectedWidth){
   int required=Mathf.Clamp(Mathf.RoundToInt(projectedWidth*.12f),8,24);
   return changed>=required&&bands>=3&&span>=Mathf.Max(10,projectedWidth*.30f);
  }
  bool SaveLavaNegative(string output,Texture2D off,bool reveal){
   try{
    string probeFolder=System.IO.Path.Combine(output,"lava-probes");System.IO.Directory.CreateDirectory(probeFolder);
    byte[] negative=off.EncodeToPNG();if(negative==null||negative.Length<8192){Fail("Canyon lava negative frame empty");return false;}
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(probeFolder,reveal?"18b-canyon-lava-off.png":"18a-canyon-lava-off.png"),negative);
    return true;
   }catch(System.Exception exc){Fail("Canyon lava negative frame write: "+exc.Message);return false;}
  }
  bool lavaPairOK;
  IEnumerator CaptureLavaPair(string output,RunnerMotor motor,RunSession run,LavaSpec pool,BoxCollider ignoredSolid=null){
   lavaPairOK=false;bool reveal=ignoredSolid!=null;float z=(float)(pool.Z-motor.Distance)+motor.transform.position.z;var renderer=MoltenRenderer(z);
   if(!renderer||!Camera.main){Fail("Missing real Canyon pool for paired framebuffer control");yield break;}
   var camera=Camera.main;float oldScale=Time.timeScale,oldCapture=Time.captureDeltaTime;bool wasEnabled=renderer.enabled;Texture2D off=null;
   double d=motor.Distance;Vector3 player=motor.transform.position,camPosition=camera.transform.position;Quaternion camRotation=camera.transform.rotation;float gameClock=Time.time;
   try{
    // Do not change RunPhase, hide HUD, teleport or change gameplay. Only freeze
    // movement/animation clocks and temporarily suppress this one opaque pool.
    Time.timeScale=0;Time.captureDeltaTime=0;
    renderer.enabled=false;
    yield return null;yield return new WaitForEndOfFrame();
    off=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
    off.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);off.Apply(false,false);
    // Keep the paired negative actual framebuffer as a separately auditable
    // auxiliary artifact, not an ordinary gameplay screenshot or shadow probe.
    if(!SaveLavaNegative(output,off,reveal))yield break;
    renderer.enabled=wasEnabled;
    yield return null;yield return new WaitForEndOfFrame();
    if(!run.Live||run.Phase!=RunPhase.Running||Mathf.Abs(Time.time-gameClock)>.0001f||
       System.Math.Abs(motor.Distance-d)>.00001||(motor.transform.position-player).sqrMagnitude>.000001f||
       (camera.transform.position-camPosition).sqrMagnitude>.000001f||Quaternion.Angle(camera.transform.rotation,camRotation)>.01f){
      Fail("Canyon paired control unexpectedly changed scene state");yield break;
    }
    if(!Save(output,reveal?"18b-canyon-lava-reveal.png":"18a-canyon-lava-far.png",image=>VerifyFarLava(image,off,motor,run,pool,ignoredSolid)))yield break;
    lavaPairOK=true;
   }finally{
    if(renderer)renderer.enabled=wasEnabled;
    if(off)Destroy(off);
    Time.captureDeltaTime=oldCapture;Time.timeScale=oldScale;
   }
  }
  // Actual camera projection + physical ray clearance + incandescent framebuffer
  // pixels in the projected pool, on the very same frame Save writes to PNG.
  static bool VerifyFarLava(Texture2D image,Texture2D off,RunnerMotor motor,RunSession run,LavaSpec pool,BoxCollider ignoredSolid){
   bool reveal=ignoredSolid!=null;
   if(!motor||!run||run.Phase!=RunPhase.Running||!Camera.main||!off||off.width!=image.width||off.height!=image.height)return false;
   double ahead=pool.Z-motor.Distance;
   if(ahead<(reveal?23.0:29.0)||ahead>(reveal?24.01:30.01))return false;
   if(reveal){
    // Ignore precisely the already-proven ShadowsOnly beam in graphical visibility
    // tests, not in gameplay; all other real solid ray hits still obstruct the pool.
    var marker=ignoredSolid.GetComponent<HazardMarker>();
    if(!marker||marker.Row!=1||marker.Lane!=0||!RealSolid(marker,UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly))return false;
   }
   float z=(float)ahead+motor.transform.position.z;
   if(!MoltenRendererPresent(z))return false;
   Camera cam=Camera.main;Rect safe=Screen.safeArea;
   if(safe.width<2||safe.height<2)safe=new Rect(0,0,Screen.width,Screen.height);
   var layout=HudLayout.Create(safe,Screen.dpi);var candidates=new List<Vector2>();bool fork=run.UpcomingFork||run.ShowForkChoice;
   int inside=0,masked=0,blocked=0,shadowOnlyIntercepts=0;
   float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minY=float.PositiveInfinity,maxY=float.NegativeInfinity;
   // Actual interior mesh samples, rather than a synthetic screen rectangle.
   for(int iz=2;iz<=10;iz+=2)for(int ix=2;ix<=18;ix+=2){
    Vector2 uv;Vector3 v=LavaCourse.VisualPoint(ix,iz,pool,z,out uv);Vector3 world=new Vector3(v.x,v.y,z+v.z);
    Vector3 screen=cam.WorldToScreenPoint(world);
    if(screen.z<=0||screen.x<2||screen.y<2||screen.x>=image.width-2||screen.y>=image.height-2)continue;
    inside++;
    if(!FarLavaHudFree(layout,layout.LocalPoint(screen),fork)){masked++;continue;}
    Vector3 delta=world-cam.transform.position;
    bool obstructed=false;
    if(reveal){
     foreach(var hit in Physics.RaycastAll(cam.transform.position,delta.normalized,Mathf.Max(0,delta.magnitude-.03f),~0,QueryTriggerInteraction.Ignore)){
      if(hit.collider==ignoredSolid){shadowOnlyIntercepts++;continue;}
      obstructed=true;break;
     }
    }else obstructed=Physics.Raycast(cam.transform.position,delta.normalized,Mathf.Max(0,delta.magnitude-.03f),~0,QueryTriggerInteraction.Ignore);
    if(obstructed){blocked++;continue;}
    candidates.Add(new Vector2(screen.x,screen.y));
    minX=Mathf.Min(minX,screen.x);maxX=Mathf.Max(maxX,screen.x);minY=Mathf.Min(minY,screen.y);maxY=Mathf.Max(maxY,screen.y);
   }
   if(inside<20||masked!=0||candidates.Count<5||maxX-minX<14||maxY-minY<.5f)return false;
   var pixels=new HashSet<int>();var bands=new HashSet<int>();float hotMin=float.PositiveInfinity,hotMax=float.NegativeInfinity;
   foreach(Vector2 p in candidates){
    int x=Mathf.RoundToInt(p.x),y=Mathf.RoundToInt(p.y);
    // Allow one pixel of raster/sample displacement (.012m shader vertex relief).
    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
     int px=x+dx,py=y+dy;if(px<0||py<0||px>=image.width||py>=image.height)continue;
     if(!FarLavaHudFree(layout,layout.LocalPoint(new Vector2(px,py)),fork))continue;
     Color c=image.GetPixel(px,py),background=off.GetPixel(px,py);
     if(FarLavaPixelChanged(c,background)&&pixels.Add(py*image.width+px)){
      hotMin=Mathf.Min(hotMin,px);hotMax=Mathf.Max(hotMax,px);
      bands.Add(Mathf.Clamp(Mathf.FloorToInt(4*(px-minX)/Mathf.Max(1,maxX-minX)),0,3));
     }
    }
   }
   Debug.Log((reveal?"[NX lava reveal pixels] runner=":"[NX lava far] runner=")+motor.Distance.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+
    " ahead="+ahead.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"m inside="+inside+" masked="+masked+" blocked="+blocked+" shadowOnlyInterceptions="+shadowOnlyIntercepts+
    " clear="+candidates.Count+" pairedHotDelta="+pixels.Count+" bands="+bands.Count+" projected="+(maxX-minX).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+"x"+(maxY-minY).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+"px");
   return FarLavaDistribution(pixels.Count,bands.Count,hotMax-hotMin,maxX-minX);
  }
  static bool RealSolid(HazardMarker marker,UnityEngine.Rendering.ShadowCastingMode mode){
   if(!marker||!marker.gameObject.activeInHierarchy)return false;
   var renderer=marker.GetComponent<MeshRenderer>();var collider=marker.GetComponent<BoxCollider>();
   if(!renderer||!renderer.enabled||renderer.forceRenderingOff||renderer.shadowCastingMode!=mode||
      !collider||!collider.enabled||collider.isTrigger||
      (collider.center-HazardGeometry.ColliderCenter(marker.Kind)).sqrMagnitude>.000001f||
      (collider.size-HazardGeometry.ColliderSize(marker.Kind)).sqrMagnitude>.000001f)return false;
   // Direct native query on the unchanged solid collider, independent of rendering.
   Ray ray=new Ray(collider.bounds.center+Vector3.up*(collider.bounds.extents.y+2),Vector3.down);
   RaycastHit hit;return collider.Raycast(ray,out hit,collider.bounds.extents.y*2+4)&&hit.collider==collider;
  }
  static HazardMarker FirstBeam(){
   foreach(var marker in FindObjectsByType<HazardMarker>(FindObjectsSortMode.None))
    if(marker.Row==1&&marker.Lane==0&&marker.Kind==HazardKind.Beam)return marker;
   return null;
  }
  static bool VerifyPassedBeam(RunnerMotor motor,RunSession run,BoxCollider originalBeam){
   if(!motor||!run||!run.Live||run.Phase!=RunPhase.Running||motor.Lane!=0||
      motor.Distance<EncounterPlan.Z(1)+5||motor.Distance>EncounterPlan.Z(1)+6||
      run.IsBroken(1,0)||run.IsBroken(2,0)||run.HazardAt(2,0)!=HazardKind.Block)return false;
   HazardMarker beam=null,future=null;
   foreach(var marker in FindObjectsByType<HazardMarker>(FindObjectsSortMode.None)){
    if(marker.Row==1&&marker.Lane==0&&marker.Kind==HazardKind.Beam)beam=marker;
    if(marker.Row==2&&marker.Lane==0&&marker.Kind==HazardKind.Block)future=marker;
   }
   if(!beam||!originalBeam||beam.GetComponent<BoxCollider>()!=originalBeam||
      !RealSolid(beam,UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)||
      !RealSolid(future,UnityEngine.Rendering.ShadowCastingMode.On))return false;
   Debug.Log("[NX lava reveal] passed beam row 1 ShadowsOnly with live collider ray hit; future block row 2 On with live collider ray hit; runner remains live at "+
    motor.Distance.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"m.");
   return true;
  }
  // Uses regular input, CharacterController movement and real gameplay state; never teleports.
  IEnumerator LavaProof(string output){
   lavaProofOK=false;LavaSpec pool;
   if(!LavaPlan.TryAt(0,out pool)){Fail("Canyon first lava slot missing");yield break;}
   for(int attempt=0;attempt<2;attempt++){
    var run=RunSession.Current;var motor=FindFirstObjectByType<RunnerMotor>();var select=FindFirstObjectByType<PresentationSelection>();
    if(!run||!motor||!select||run.Phase!=RunPhase.Ready||!run.TrySelectGadget(GadgetKind.None)){Fail("Canyon lava proof not ready");yield break;}
    select.Select(RouteTheme.Canyon,1);yield return null;yield return new WaitForEndOfFrame();
    foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
     if(r.name.StartsWith("Canyon molten fissure")){Fail("Lava rendered on Ready menu");yield break;}
    run.BeginRun();bool firstJump=false,slide=false,lavaJump=false,captured=false,farCaptured=false,archCaptured=false,revealCaptured=false,sideSent=false,centerSent=false;BoxCollider originalBeam=null;int priorNear=-1,lastScore=0;double lastDistance=0;float peak=0;float limit=Time.realtimeSinceStartup+200;
    while(run.Live&&motor.Distance<pool.Z+4&&Time.realtimeSinceStartup<limit){
     double d=motor.Distance;lastDistance=d;lastScore=run.Score;peak=Mathf.Max(peak,motor.transform.position.y);
     if(!firstJump&&d>=EncounterPlan.Z(0)-motor.ForwardSpeed*.4f)firstJump=motor.ProofCommand(Gesture.Jump);
     if(attempt==0&&!archCaptured&&d>=62){
      yield return new WaitForEndOfFrame();
      // Real world section 02 contains the authored Canyon natural arch at ~81m.
      // Keep the normal follow camera and the same physics-run lane, not a cutscene.
      bool sectionVisible=false;
      foreach(var section in FindObjectsByType<CitySection>(FindObjectsSortMode.None)){
       var r=section.GetComponent<MeshRenderer>();var filter=section.GetComponent<MeshFilter>();
       if(r&&r.enabled&&filter&&filter.sharedMesh&&filter.sharedMesh.name.StartsWith("Canyon District 02")&&Mathf.Abs(section.transform.position.z-64)<.1f){
        // The landmark lives at 81.1m. Test representative genuine world
        // points in the unmodified follow camera rather than the whole section AABB.
        if(Camera.main){
         Vector3 centre=RouteRibbon.ToWorld(0,3.8f,81.1f),screen=Camera.main.WorldToViewportPoint(centre);
         sectionVisible=screen.z>0&&screen.x>.08f&&screen.x<.92f&&screen.y>.10f&&screen.y<.85f&&r.bounds.Contains(centre);
        }
        break;
       }
      }
      if(!sectionVisible||motor.Lane!=0||!run.Live){Fail("Canyon natural arch live section absent from follow camera");yield break;}
      if(!Save(output,"17a-canyon-arch.png"))yield break;
      Debug.Log("[NX proof] Canyon natural arch reached through ordinary movement at "+motor.Distance.ToString("F2")+"m.");
      archCaptured=true;
     }
     // At precisely 30m the overhead beam is immediately in front of the runner.
     // Take the ordinary adjacent lane on the pool side so its full projected width
     // is not hidden behind the beam. Return to the original centre approach after
     // clearing row 1; the later unmodified lava jump and grounded crash remain.
     if(attempt==0&&!sideSent&&d>=EncounterPlan.Z(0)+18)sideSent=motor.ProofCommand(pool.X>0?Gesture.Right:Gesture.Left);
     if(!slide&&d>=EncounterPlan.Z(1)-motor.ForwardSpeed*.29f)slide=motor.ProofCommand(Gesture.Slide);
     if(attempt==0&&!farCaptured&&d>=pool.Z-30){
      yield return new WaitForEndOfFrame();
      if(!sideSent||motor.Lane!=(pool.X>0?1:-1)){Fail("Canyon 30m approach did not shift to original free outer lane");yield break;}
      HazardMarker liveBeam=FirstBeam();
      if(!RealSolid(liveBeam,UnityEngine.Rendering.ShadowCastingMode.On)){Fail("Canyon upcoming beam must still be a visible solid at 30m");yield break;}
      originalBeam=liveBeam.GetComponent<BoxCollider>();
      yield return CaptureLavaPair(output,motor,run,pool);if(!lavaPairOK)yield break;
      if(!RealSolid(liveBeam,UnityEngine.Rendering.ShadowCastingMode.On)||liveBeam.GetComponent<BoxCollider>()!=originalBeam){Fail("Canyon freeze changed the original upcoming beam");yield break;}
      farCaptured=true;
     }
     if(attempt==0&&farCaptured&&!centerSent&&d>=EncounterPlan.Z(1)+3)centerSent=motor.ProofCommand(pool.X>0?Gesture.Left:Gesture.Right);
     if(attempt==0&&farCaptured&&!revealCaptured&&d>=pool.Z-24){
      yield return new WaitForEndOfFrame();
      if(!centerSent||!VerifyPassedBeam(motor,run,originalBeam)||!MoltenRendererPresent((float)(pool.Z-motor.Distance)+motor.transform.position.z)){
       Fail("Canyon 24m reveal did not retain passed beam collider and visible future block");yield break;
      }
      yield return CaptureLavaPair(output,motor,run,pool,originalBeam);if(!lavaPairOK)yield break;
      if(!VerifyPassedBeam(motor,run,originalBeam)){Fail("Canyon reveal freeze changed a solid obstacle");yield break;}
      revealCaptured=true;
     }
     if(attempt==0&&!captured&&d>=pool.Z-10){
      yield return new WaitForEndOfFrame();
      if(!centerSent||motor.Lane!=0||!MoltenRendererPresent((float)(pool.Z-motor.Distance)+motor.transform.position.z)){Fail("No active Canyon lava renderer/material or ordinary centre lane");yield break;}
      if(!Save(output,"18-canyon-lava.png"))yield break;captured=true;
     }
     if(d>=pool.Z-9&&priorNear<0){priorNear=run.NearMissCount;peak=0;}
     if(attempt==0&&!lavaJump&&d>=pool.Z-motor.ForwardSpeed*.43f)lavaJump=motor.ProofCommand(Gesture.Jump);
     yield return null;
    }
    if(attempt==0){
     if(!run.Live||!archCaptured||!farCaptured||!revealCaptured||!captured||!lavaJump||motor.Distance<pool.Z+4||peak<1.2f||run.NearMissCount!=priorNear+1||run.ShieldBlocks!=0||run.BlocksBroken!=0){Fail("Canyon clean ordinary lava jump failed: distance="+motor.Distance+", peak="+peak+", near="+run.NearMissCount+", before="+priorNear);yield break;}
     Debug.Log("[NX proof] Canyon lava clean ordinary jump through real movement, one combo and no shield/dash at "+motor.Distance.ToString("F2")+"m.");
     run.PauseRun();
    }else{
     if(run.Phase!=RunPhase.Crashed||run.HitKind!=HazardKind.Lava||run.EndDistance<pool.Z-2||run.EndDistance>pool.Z+.5||
        System.Math.Abs(motor.Distance-run.EndDistance)>.001||
        System.Math.Abs(motor.transform.position.z-run.EndDistance)>.01||
        run.Score-lastScore!=(int)System.Math.Floor(run.EndDistance)-(int)System.Math.Floor(lastDistance)){Fail("Grounded Canyon lava failed to crash: "+run.HitKind+" @ "+run.EndDistance);yield break;}
     Debug.Log("[NX proof] Grounded Canyon lava crash hit correct swept pool at "+run.EndDistance.ToString("F2")+"m.");
    }
    run.ToDepot();yield return null;yield return null;
   }
   lavaProofOK=true;
  }
 }
}
#endif
