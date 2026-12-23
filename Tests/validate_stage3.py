"""Static Stage 3 integration / baseline / HUD-geometry checks (Python 3 stdlib).

Reads actual project files; no Unity license, PlayerPrefs or physical Android device.
This supplements, not replaces, C# unit/geometry checks and real Unity Play Mode.
Run: python3 Tests/validate_stage3.py
Optional: --baseline /path/to/Stage2.zip (or adjacent named archive auto-discovered).
"""
import argparse
import csv
import hashlib
import itertools
import math
import struct
from pathlib import Path
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
SCRIPTS = ASSETS / "Scripts"
count = 0
PROOF_NAMES = ("00-solar-aurora","00-solar-helios","00-night-courier",
               "00-run-aurora","00-run-helios","01-ready","02-first-barrier",
               "03-pause","03-balanced-pause","04-result","05-dash-block",
               "06-solar-marina","07-solar-greenhouses","08-solar-viaduct",
               "09-night-station","10-night-plaza","11-night-port","12-polar-magnet","13-canyon-shield","14-polar-boots","15-vector-canyon","16-canyon-shadows-off","17-canyon-shadows-on","17a-canyon-arch","18a-canyon-lava-far","18b-canyon-lava-reveal","18-canyon-lava")
# Workflow checks the file set in display order. ProofCapture writes chronological
# rows: each new hero runs immediately after its own menu capture.
PROOF_CAPTURE_ORDER = ("00-solar-aurora","00-run-aurora","00-solar-helios",
                       "00-run-helios","00-night-courier",*PROOF_NAMES[5:])
MANIFEST_FIELDS = ("file","map","hero","phase","distance_m","lane",
                   "chapter_0_to_2","score","quality","graphics_device")



def check(ok, label):
    global count
    if not ok:
        raise AssertionError(label)
    count += 1


def read(name):
    return (SCRIPTS / (name + ".cs")).read_text(encoding="utf-8")


def snippets(source, label, expected):
    for item in expected:
        check(item in source, label + ": " + item)


def inspect_baseline(path):
    if path is None or not path.is_file():
        print("SKIP baseline comparison: original Stage2 ZIP not adjacent; pass --baseline to verify")
        return
    with zipfile.ZipFile(path) as old:
        check(old.testzip() is None, "Stage2 baseline archive CRC")
        names = {name for name in old.namelist() if not name.endswith("/")}
        check(len(names) == len([n for n in old.namelist() if not n.endswith("/")]),
              "no duplicate Stage2 archive filenames")
        # These core assets must remain intact even while game systems evolve.
        retained = [
            ".github/workflows/android.yml",
            "ProjectSettings/ProjectVersion.txt",
            "ProjectSettings/EditorBuildSettings.asset",
            "Assets/Scenes/NeonExpress.unity",
            "Assets/Art/TransitPosters.png",
        ]
        for rel in retained:
            check(rel in names and (ROOT / rel).is_file(),
                  "Stage2 retained asset exists " + rel)
            check(old.read(rel) == (ROOT / rel).read_bytes(),
                  "immutable Stage2 scene/toolchain/texture asset " + rel)
        # Ensure previous source workspace, when present next to the new one, was not edited.
        previous = ROOT.parent / "Stage2"
        if previous.is_dir():
            current = {p.relative_to(previous).as_posix()
                       for p in previous.rglob("*") if p.is_file()}
            check(current == names, "Stage2 source has exactly archived files")
            for rel in sorted(names):
                check(hashlib.sha256(old.read(rel)).digest() ==
                      hashlib.sha256((previous / rel).read_bytes()).digest(),
                      "original Stage2 source unchanged " + rel)
        else:
            print("SKIP sibling Stage2 directory; archive and retained Stage3 assets checked")


def hud_geometry():
    # Studio replaces duplicated pixel arithmetic by the production pure HudLayout.
    # Actual numeric geometry, DPI, safe-area inversion and overlap checks run
    # directly against that C# code in HudLayoutChecks.cs; no copied formulas.
    layout,hud=read("HudLayout"),read("TransitHud")
    snippets(layout,"adaptive layout",["RequestedTarget=requested","Target=Mathf.Min(requested,available)",
        "48*(dpi>0?dpi:160)/160/scale","NormalHero(0).width<Target",
        "NormalMenu.y<NormalHeader.yMax+8","CompactDepotChoice(int index)",
        "LocalPoint(Vector2 screenBottomLeft)","Safe.yMax-screenBottomLeft.y",
        "PauseButton.Contains(p)","DashButton.Contains(p)", "Mathf.Max(56,Target)",
        "CompactPause","CompactCrash"])
    snippets(hud,"actual shared rendering / hit targets",["HudLayout.Create(safe,Screen.dpi).RunningButtonAt(finger)",
        "layout=HudLayout.Create(safe,Screen.dpi)", "Rect pauseRect=layout.PauseButton",
        "Rect dash=layout.DashButton","Rect notice=layout.ForkNotice",
        "layout.NormalHeaderQuality","layout.NormalHeaderHelp","layout.NormalHero(1)",
        "layout.NormalMap(0)","layout.NormalMap(1)","layout.NormalStart",
        "layout.CompactHeaderQuality","layout.CompactHeaderHelp","layout.CompactDepotChoice(0)",
        "layout.CompactDepotChoice(1)","layout.CompactDepotChoice(2)",
        "(PresentationSelection.Hero+1)%PresentationSelection.Names.Length",
        "if(layout.CompactPause)","if(layout.CompactCrash)"])
    check((ROOT/"Tests"/"HudLayoutChecks.cs").is_file(),"independent executable numerical layout check supplied")


def hero_geometry():
    # Parse the exact runtime binary format. Validate both distinct mesh sets,
    # eleven bound parts per hero, all finite vertices/normals, and every index.
    resource = ASSETS / "Resources" / "SolarHeroes.bytes"
    data = resource.read_bytes()
    check(struct.unpack_from("<Iii", data) == (0x4e585348, 2, 11), "hero resource magic and counts")
    pos = 12
    mesh_counts = []
    for hero in range(2):
        vc = tc = 0
        for bone in range(11):
            nv,ni = struct.unpack_from("<ii",data,pos); pos+=8
            check(3 <= nv <= 65000 and 3<=ni<=500000 and ni%3==0, "safe hero mesh count")
            vertices=[]
            for _ in range(nv):
                vals=struct.unpack_from("<6f4B",data,pos);pos+=28
                vertices.append(vals[:6])
            check(all(math.isfinite(x) for v in vertices for x in v), "finite hero vertex/normal streams")
            check(all(.999 <= sum(x*x for x in v[3:]) <= 1.001 for v in vertices), "unit normals")
            ix=struct.unpack_from("<%di" % ni,data,pos);pos+=4*ni
            check(all(0 <= i < nv for i in ix), "hero triangle indices in bounds")
            good=True
            for i,j,k in zip(ix[::3],ix[1::3],ix[2::3]):
                a,b,c=vertices[i],vertices[j],vertices[k]
                e=[b[q]-a[q] for q in range(3)];f=[c[q]-a[q] for q in range(3)]
                n=(e[1]*f[2]-e[2]*f[1],e[2]*f[0]-e[0]*f[2],e[0]*f[1]-e[1]*f[0])
                if sum(t*t for t in n)<1e-18 or sum(n[q]*a[3+q] for q in range(3))<0:
                    good=False
                    break
            check(good,"nondegenerate outward-facing hero triangles")
            vc+=nv;tc+=ni//3
        mesh_counts.append((vc,tc))
    check(pos==len(data),"exact mesh resource byte length")
    check(mesh_counts[0]!=mesh_counts[1],"distinct hero geometry, not only a material rename")
    print("Hero resource: Aurora %s vertices/%s triangles; Helios %s/%s" %
          (*mesh_counts[0],*mesh_counts[1]))


def gameplay_integration():
    inp, tracker, logic, motor, session, progress, rules, plan, pool, director, visuals, hud = [
        read(n) for n in ("RunnerInput","SwipeTracker","RunnerLogic","RunnerMotor","RunSession",
                          "RunProgress","RunRules","EncounterPlan","HazardCourse","StageDirector",
                          "CourseVisuals","TransitHud")]
    # Verify both hardware entry points and owner boundaries all the way to movement and run state.
    snippets(inp,"keyboard and Android touch",[
        "Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))frame.Add(Gesture.Left)",
        "Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))frame.Add(Gesture.Right)",
        "Input.GetKeyDown(KeyCode.Space))frame.Add(Gesture.Jump)",
        "Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow))frame.Add(Gesture.Slide)",
        "t.phase!=TouchPhase.Began||TransitHud.OwnsPress(t.position)",
        "tracker.Begin(t.fingerId,t.position.x,t.position.y)",
        "frame.Add(tracker.Poll(t.fingerId,t.position.x,t.position.y,limit,t.phase==TouchPhase.Ended,t.phase==TouchPhase.Canceled))",
        "tracker.Reset();suppressTouches=Input.touchCount>0", "if(suppressTouches)return frame"])
    snippets(tracker,"one swipe per touch",["if(!used&&!canceled)","if(command!=Gesture.None)used=true",
              "if(ended||canceled)Reset()"])
    snippets(logic,"gesture mapping",["case Gesture.Left: Lane--;","case Gesture.Right: Lane++;",
              "case Gesture.Jump: Jump=true;","case Gesture.Slide: Slide=true;"])
    snippets(hud,"same GUI coordinates used for touch exclusion",[
        "HudLayout.Create(safe,Screen.dpi).RunningButtonAt(finger)",
        "help&&Input.GetKeyDown(KeyCode.Escape)", "GuideOpen=>", "session.TryDash()",
        "OwnsPress(Vector2 finger)=>AtButton(finger)!=0", "for(int i=0;i<Input.touchCount;i++)",
        "finger.phase!=TouchPhase.Began", "AtButton(finger.position)",
        "if(action==1)session.PauseRun();else session.TryDash()", "MouseAllowed()",
        "session.UpcomingFork", "← Тихая      Риск →"])
    snippets(session,"state transition / session record",[
        "static int sessionBest", "readonly RunProgress progress=new RunProgress()",
        "RestartRun(){ReloadRun(true);}","ToDepot(){ReloadRun(false);}","startNextScene=retry",
        "System.Math.Max(sessionBest,Score)", "RecordBest()", "sessionBest=0",
        "!TransitHud.GuideOpen","Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift)",
        "TryDash(){return Live&&progress.TryDash();}", "progress.TryBreak(marker.Kind,marker.Row,marker.Lane)",
        "if(!Live||dt<=0)return", "progress.Advance(before,after,start.x,finish.x,dt)",
        "RunProgress.SweepCharge(before,after,start.x,finish.x,start.y,finish.y,height,charge)",
        "progress.TryCollect(row,slot)", "progress.ObserveNear(row,lane,gap)", "progress.ObservePrecision(row,lane,kind",
        "if(!struck&&after>z+extent)progress.FinishNear(row,lane)"])
    snippets(rules,"state guards",["if(Phase!=RunPhase.Ready)return false",
        "if(Phase!=RunPhase.Running)return false","if(Phase!=RunPhase.Paused)return false",
        "if(Phase!=RunPhase.Running||kind==HazardKind.None)return false"])
    snippets(progress,"progression rules",["Energy01>=.9999f","Energy01=0;dashLeft=DashDuration",
        "kind!=HazardKind.Block||!Dashing||brokeInDash","brokeInDash=true",
        "Score=(int)Math.Min(int.MaxValue", "row<=collected[slot]","comboLeft=Math.Max(0,comboLeft-dt)",
        "if(comboLeft<=0)Combo=0","Combo=Math.Min(ComboCap,Combo+1)",
        "ForkChoice=x>.5f?1:-1","EncounterPlan.ForkIndexForRow(row)"])
    snippets(plan,"branch specification",["ForkLead=24f","ForkEvery=8","ChargeSlots=3",
        "route==RouteKind.Risk?-left:left","if(lane==gap)return HazardKind.None",
        "route!=RouteKind.Risk||row<FirstForkRow"])
    snippets(motor,"collision and actual movement integration",["RunnerInputFrame command=input.Sample()",
        "model.Advance(command,", "session.TrySurviveHazard(mark)", "mark.gameObject.SetActive(false)",
        "cc.Move(new Vector3(step.X,step.Y,step.Z))","session.Advance(before,model.Distance,start,end",
        "session.EndRun(pendingHit.Kind,model.Distance)", "Rebased?.Invoke(Cycle)",
        "#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR", "ProofCapture.Enabled",
        "command.Add(queuedProofCommand);queuedProofCommand=Gesture.None"])
    check(motor.index("model.Contact((flags&CollisionFlags.Below)!=0,(flags&CollisionFlags.Above)!=0") <
          motor.index("session.Advance(before,model.Distance,start,end") <
          motor.index("session.EndRun(pendingHit.Kind,model.Distance)"),
          "score uses actual post-collision displacement before freezing crash result")
    snippets(pool,"physical branch pool",["session.RouteForRow(row)","routeTags[slot]==route",
        "EncounterPlan.At(row,c-1,route)","session.IsBroken(row,c-1)",
        "HazardGeometry.ColliderSize(k)","Physics.SyncTransforms()"])
    snippets(director,"live visual integration",["gameObject.AddComponent<CourseVisuals>()",
        "visuals.Initialize(runner,material)","visuals.Refresh()"])
    snippets(visuals,"live charge/fork/dash/shard visual state",["session.IsChargeCollected(row,j)",
        "session.RouteForRow(row)","EncounterPlan.TryCharge(row,j,route,out charge)",
        "EncounterPlan.ForkZ(session.NextForkIndex)","session.Dashing",
        "runner.BlockBroken+=OnBroken","runner.BlockBroken-=OnBroken","runner.Rebased+=Rebase"])
    check("sessionBest=" not in session[session.index("public void RestartRun()"):],
          "Retry preserves session-record field")
    check(session.index("RecordBest();Flush();loading=true;startNextScene=retry") <
          session.index("SceneManager.LoadScene"), "Retry records final score before replacing scene")


def scene_ancestry():
    scene=(ASSETS/"Scenes"/"NeonExpress.unity").read_text()
    raw=re.split(r"^--- !u!(\d+) &(-?\d+)\n",scene,flags=re.M)
    docs={ident:(typ,body) for typ,ident,body in zip(raw[1::3],raw[2::3],raw[3::3])}
    def field(body,name):
        return re.search(r"^  "+name+r": \{fileID: (-?\d+)\}",body,re.M).group(1)
    def script_gameobject(name):
        guid=re.search(r"^guid: (\w+)$",(SCRIPTS/(name+".cs.meta")).read_text(),re.M).group(1)
        hits=[body for typ,body in docs.values() if typ=="114" and
             "m_Script: {fileID: 11500000, guid: "+guid in body]
        check(len(hits)==1,"one scene "+name+" component")
        return field(hits[0],"m_GameObject")
    trans={field(body,"m_GameObject"):(ident,field(body,"m_Father"))
           for ident,(typ,body) in docs.items() if typ=="4"}
    parents={ident:parent for ident,parent in trans.values()}
    session=trans[script_gameobject("RunSession")][0]
    for name in ("RunnerInput","RunnerMotor","TransitHud","RunnerPose","FollowCamera"):
        node=trans[script_gameobject(name)][0]
        visited=set()
        while node!="0" and node!=session and node not in visited:
            visited.add(node);node=parents[node]
        check(node==session,"session's scene hierarchy reaches "+name)


def verify_manifest(manifest):
    """Only checks capture metadata; does not establish that the producer was Unity."""
    check(manifest.is_file(),"capture manifest present")
    with manifest.open(encoding="utf-8",newline="") as stream:
        reader=csv.DictReader(stream,delimiter="\t")
        check(tuple(reader.fieldnames or ())==MANIFEST_FIELDS,"capture manifest schema")
        entries=list(reader)
    check([entry.get("file") for entry in entries]==[n+".png" for n in PROOF_CAPTURE_ORDER],
          "manifest chronological order matches actual ProofCapture sequence")
    zones={
        "06-solar-marina":("Солнечная бухта","Аврора",40,0),
        "07-solar-greenhouses":("Солнечная бухта","Аврора",152,1),
        "08-solar-viaduct":("Солнечная бухта","Аврора",268,2),
        "09-night-station":("Ночной экспресс","Гелиос",6,0),
        "10-night-plaza":("Ночной экспресс","Гелиос",134,1),
        "11-night-port":("Ночной экспресс","Гелиос",263,2)
    }
    for entry in entries:
        name=entry["file"].removesuffix(".png")
        check(entry.get("graphics_device") not in (None,"Null","?",""),"manifest real graphics device "+name)
        expected_quality="Balanced" if name=="03-balanced-pause" else "Ultra"
        check(entry["quality"]==expected_quality,"manifest expected quality "+name)
        if name=="03-balanced-pause":
            prior=entries[PROOF_CAPTURE_ORDER.index("03-pause")]
            check(entry["phase"]==prior["phase"]=="Paused" and
                  all(entry[field]==prior[field] for field in ("map","hero","distance_m","lane","chapter_0_to_2","score")),
                  "Balanced pause changes rendering, not real run state")
        frontiers={"12-polar-magnet":("Полярная линия","Аврора",31,35),"13-canyon-shield":("Красный каньон","Гелиос",58,62),"14-polar-boots":("Полярная линия","Курьер 07",15,30),"15-vector-canyon":("Красный каньон","Вектор",15,30),"16-canyon-shadows-off":("Красный каньон","Вектор",15,30),"17-canyon-shadows-on":("Красный каньон","Вектор",15,30)}
        if name=="17-canyon-shadows-on":
            prior=entries[PROOF_CAPTURE_ORDER.index("16-canyon-shadows-off")]
            check(all(entry[field]==prior[field] for field in ("map","hero","phase","distance_m","lane","chapter_0_to_2","score","quality")),"Ultra shadow pair inconsistent scene state")
        if name=="17a-canyon-arch":
            check(entry["map"]=="Красный каньон" and entry["hero"]=="Аврора" and entry["phase"]=="Running" and entry["lane"]=="0" and entry["chapter_0_to_2"]=="0" and 62<=float(entry["distance_m"])<=63.0,"actual Canyon natural arch approach")
        if name=="18a-canyon-lava-far":
            check(entry["map"]=="Красный каньон" and entry["hero"]=="Аврора" and entry["phase"]=="Running" and entry["lane"]=="1" and entry["chapter_0_to_2"]=="0" and 112<=float(entry["distance_m"])<=113.0,"actual Canyon 29–30m approach, beam-clear outer lane")
        if name=="18b-canyon-lava-reveal":
            check(entry["map"]=="Красный каньон" and entry["hero"]=="Аврора" and entry["phase"]=="Running" and entry["lane"]=="0" and entry["chapter_0_to_2"]=="0" and 118<=float(entry["distance_m"])<=119.0,"actual Canyon 23–24m approach after beam reveal")
        if name=="18-canyon-lava":
            check(entry["map"]=="Красный каньон" and entry["hero"]=="Аврора" and entry["phase"]=="Running" and entry["lane"]=="0" and entry["chapter_0_to_2"]=="1" and 132<=float(entry["distance_m"])<=133.1,"actual Canyon approach with unmodified hero lane")
        if name in frontiers:
            m,h,lo,hi=frontiers[name]
            check(entry["map"]==m and entry["hero"]==h and entry["phase"]=="Running" and entry["quality"]=="Ultra" and lo<=float(entry["distance_m"])<=hi and entry["chapter_0_to_2"]=="0","frontier evidence "+name)
        if name in zones:
            map_name,hero,target,chapter=zones[name]
            check(entry["map"]==map_name and entry["hero"]==hero and entry["phase"]=="Running",
                  "zone real running map and hero "+name)
            check(target-.01<=float(entry["distance_m"])<=target+4.05 and
                  entry["lane"] in ("-1","0","1") and entry["quality"]=="Ultra" and
                  int(entry["score"])>=math.floor(float(entry["distance_m"]))-1 and
                  entry["chapter_0_to_2"]==str(chapter),
                  "zone real running checkpoint/score/quality/chapter "+name)


def verify_proof_dir(folder):
    # This optional post-CI check validates evidence file structure only.
    expected=PROOF_NAMES
    digests=set()
    for name in expected:
        p=folder/(name+".png")
        check(p.is_file(),"proof file "+name)
        img=p.read_bytes()
        check(len(img)>=8192 and img[:8]==b"\x89PNG\r\n\x1a\n" and img[12:16]==b"IHDR",
              "PNG capture header "+name)
        width,height=struct.unpack_from(">II",img,16)
        check(width>=320 and height>=568 and height>width,"portrait capture dimensions "+name)
        digests.add(hashlib.sha256(img).digest())
    # Paired negative is a separately auditable actual frame, never a gameplay
    # manifest row. It must match screen size but differ from the molten pool image.
    for off_name,on_name in (("18a-canyon-lava-off.png","18a-canyon-lava-far.png"),("18b-canyon-lava-off.png","18b-canyon-lava-reveal.png")):
        off=folder/"lava-probes"/off_name
        check(off.is_file(),"paired native lava negative framebuffer present "+off_name)
        off_bytes=off.read_bytes();on_bytes=(folder/on_name).read_bytes()
        check(len(off_bytes)>=8192 and off_bytes[:8]==b"\x89PNG\r\n\x1a\n" and off_bytes[12:16]==b"IHDR","paired lava negative PNG")
        check(off_bytes[16:24]==on_bytes[16:24] and hashlib.sha256(off_bytes).digest()!=hashlib.sha256(on_bytes).digest(),"paired negative must have identical surface dimensions and genuinely different framebuffer "+off_name)
    # Aurora and Ready are the same selection; other frames should not all be duplicated.
    check(len(digests)>=16,"proof sequence has distinct captures")
    verify_manifest(folder/"capture-manifest.tsv")
    print("Proof PNG structure passed; image contents and origin still require manual/log review.")


def quality_and_gantry():
    profile, selection, hud, gantry = [read(n) for n in
        ("VisualProfile","PresentationSelection","TransitHud","ForkGantry")]
    snippets(profile,"actual graphics settings",["PlayerPrefs.GetInt(Pref,1)",
        "PlayerPrefs.SetInt(Pref,Ultra?1:0)","PlayerPrefs.Save();Apply()",
        'Shader.PropertyToID("_NXUltra")',"Shader.SetGlobalFloat(Flag,Ultra?1:0)",
        "QualitySettings.antiAliasing=Ultra?4:2",
        "QualitySettings.globalTextureMipmapLimit=Ultra?0:1",
        "cam.allowMSAA=true","cam.farClipPlane=Ultra?270:145","SceneStyle.Apply(SceneStyle.Theme)"])
    snippets(read("CourierShadow"),"actual articulated shadow",["bool ultra=UseAnalyticSilhouette(VisualProfile.Ultra,RealtimeShadowRig.Active)","UseAnalyticSilhouette(bool ultra,bool realtime)=>ultra&&!realtime","if(lastUltra!=ultra)Profile(ultra)","else{Contact(0,left,sun);Contact(1,right,sun);}","Contact(12,left,sun)","Contact(13,right,sun)",
        "mesh.MarkDynamic()",'Resources.Load<Material>("CourierShadow")'])
    snippets(selection,"graphics and branch setup",["VisualProfile.Apply()","CourierShadow.Install(pose)",
        "ForkGantry.Install(FindFirstObjectByType<RunnerMotor>())"])
    snippets(hud,"depot and settings UI",["VisualProfile.Toggle()","session.ToDepot()",
        "В депо: карта и курьер","Ультра • 4×","Баланс • 2×"])
    for filename in ("Dusk.shader","TransitEnamel.shader"):
        shader=(ASSETS/"Art"/filename).read_text()
        check("_NXUltra" in shader and "if(_NXSolar>.5)" in shader,
              "profile toggles real solar/night shader "+filename)
    snippets(gantry,"real sign and pool",["public static void Install(RunnerMotor r)",
        'g.Text("ТИХАЯ"','g.Text("РИСК"','g.Arrow(-3.04f','g.Arrow(2.94f',
        "EncounterPlan.ForkZ(idx)-runner.Distance","runner.Distance-runner.transform.position.z",
        "boardRenderer.enabled=show","BuildDraft().ToMesh()", "ShowDistance=112f",
        "4.77f","6.12f"])
    check(gantry.count("AddComponent<MeshRenderer>()")==1 and
          gantry.count("AddComponent<MeshFilter>()")==1 and "AddComponent<Collider" not in gantry and
          "BoxCollider" not in gantry, "sign uses one render mesh, without collision hardware")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline", type=Path)
    parser.add_argument("--proof-dir", type=Path, help="optional real Unity CI capture folder")
    args = parser.parse_args()
    baseline = args.baseline or ROOT.parent / "NeonExpress-Nightglass-Stage2-Android-GPT-6.2-Astra-Ultra.zip"
    inspect_baseline(baseline)
    ps = (ROOT / "ProjectSettings" / "ProjectSettings.asset").read_text()
    snippets(ps, "version / Android", ["bundleVersion: 0.4.3", "AndroidBundleVersionCode: 13",
              "AndroidTargetArchitectures: 2", "activeInputHandler: 0",
              "defaultScreenOrientation: 0", "Android: com.neontransit.neonexpress"])
    selection, style, city, camera, hud = [read(n) for n in
        ("PresentationSelection","SceneStyle","CitySection","FollowCamera","TransitHud")]
    snippets(selection,"selection",["Names={","Курьер 07","Аврора","Гелиос",
             "MapName=>RouteCatalog.Name(Theme)","Mathf.Clamp(hero","SceneStyle.Apply(theme)",
             "SolarHeroes.Apply(pose,index)","RuntimeInitializeOnLoadMethod",
             "void Start(){Reapply();"])
    snippets(style,"map switching",["HashSet<CitySection>","Shader.SetGlobalFloat(SolarID",
             "section.SetStyle(theme)","Register(CitySection section)","Unregister(CitySection section)"])
    snippets(city,"actual map mesh",["new SolarDistrict(district,ultra)","new DistrictGeometry(district)",
             "filter.sharedMesh=mesh","DistrictMesh.Create","UpdateRegionalLod(float runnerZ,float sectionZ)",
             "SceneStyle.Register(this)","SceneStyle.Unregister(this)",
             "Mesh requested=ultra?solarHigh:solarLow","if(!requested)",
             "if(ultra)solarHigh=requested;else solarLow=requested",
             "Release(solarHigh);Release(solarLow);Release(night)"])
    snippets(read("SolarDistrict"),"actual Balanced geometry",["bool detailed=true",
             "this.detailed=detailed","if(detailed||j%2==0||j==joints-1)",
             "if(detailed||k%3==0)","if(!detailed&&rx<=.13f&&ry<=.12f)"])
    check((ROOT/"Tests"/"SolarBalanceChecks.cs").is_file(),"independent Balanced geometry audit supplied")
    snippets(camera,"ready preview",["RunPhase.Ready","Showcase();return;","PresentationSelection.Sun",
             "Time.unscaledTime","if(modelling)"])
    snippets(hud,"ready/run HUD",["gameObject.AddComponent<PresentationSelection>()",
             "selection.Select(PresentationSelection.Theme,value)",
             "selection.ChooseMap(RouteCatalog.FromIndex(next))",
             "Rect prevHero=layout.NormalHero(0)","chosenHero=layout.NormalHero(1)","nextHero=layout.NormalHero(2)","PresentationSelection.HeroName",
             "Screen.safeArea","GUI.BeginGroup","GUI.Button","session.BeginRun()",
             "session.PauseRun()","session.ResumeRun()","session.RestartRun()","session.ToDepot()",
             "session.TryDash()","session.Energy01","session.Score",
             "session.BestScore","session.Combo","session.UpcomingFork","session.RouteName"])
    # Actual shader input must have a consumer, not merely be a C# global.
    shader_text = "\n".join(f.read_text() for f in (ASSETS/"Art").rglob("*")
                    if f.suffix in (".shader",".cginc"))
    check(shader_text.count("_NXSolar") >= 2, "map style shader global consumed")
    # Check every new script GUID and scene link through the preceding full graph audit.
    for path in SCRIPTS.glob("*.cs"):
        check(path.with_suffix(".cs.meta").is_file(), "new script has GUID meta " + path.name)
    proof = read("ProofCapture") + "\n" + read("LavaProofCapture")
    snippets(proof,"opt-in Linux proof",["--nx-proof","select.Select(true,1)","select.Select(true,2)",
             "select.Select(false,0)","00-solar-aurora.png","00-solar-helios.png","00-night-courier.png",
             "image.ReadPixels","image.EncodeToPNG","session.RestartRun()",
             "fresh.BestScore<record","fresh.Energy01!=0","fresh.Combo!=0",
             "PresentationSelection.Hero!=hero","PresentationSelection.Sun!=sun",
             "runner.ProofCommand(Gesture.Jump)","runner.ProofCommand(Gesture.Slide)",
             "fresh.TryDash()","fresh.BlocksBroken!=1","fresh.ChargesCollected!=4",
             "fresh.NearMissCount<2","05-dash-block.png","Time.captureDeltaTime=1f/24f"])
    workflow=(ROOT/".github"/"workflows"/"gameplay-preview.yml").read_text()
    required=re.search(r"for name in ([^;]+); do test -s",workflow)
    check(required is not None and tuple(required.group(1).split())==PROOF_NAMES,
          "workflow requires all twenty-seven real-player PNGs")
    check("timeout 1200s xvfb-run" in workflow,"preview timeout covers expanded challenge")
    snippets(workflow,"capture evidence artifact",["test -s proof/capture-manifest.tsv","proof/*.png","proof/capture-manifest.tsv","proof/player.log","Crossed safe fork and real branch obstacle","03-balanced-pause.png"])
    snippets(proof,"real continuous zone tours",["ZoneTour(output,true,1,new float[]{40,152,268}",
             "ZoneTour(output,false,2,new float[]{6,134,263}", "motor.ProofCommand(target<lane?Gesture.Left:Gesture.Right)",
             "SelectTourLane(lane,motor.Distance,run.ForkDistance,run.HazardAt)",
             "RouteRibbon.Section(motor.transform.position.z)/4", "chapter_0_to_2",
             "run.Phase!=RunPhase.Running","run.ToDepot()", "capture-manifest.tsv","File.AppendAllText"])
    for name in PROOF_NAMES: check(name+".png" in proof,"proof code captures "+name)
    snippets(proof,"Canyon actual 30m unobstructed lava evidence",["pool.Z-30","18a-canyon-lava-far.png","VerifyFarLava(image,off,motor,run,pool,ignoredSolid)","FarLavaHudFree","Physics.Raycast","image.GetPixel","off.GetPixel","FarLavaPixelChanged","FarLavaDistribution","renderer.enabled=false","Time.timeScale=0","masked!=0","verifyFrame(image)"])
    check("[NX lava far]" in workflow and "proof/lava-probes/18a-canyon-lava-off.png" in workflow and "proof/lava-probes/*.png" in workflow,"native 30m lava verification evidence retained")
    snippets(proof,"Canyon natural arch live section",["17a-canyon-arch.png","Canyon District 02","Camera.main.WorldToViewportPoint"])
    snippets(proof,"passed-occluder real collision retained",["18b-canyon-lava-reveal.png","pool.Z-24","VerifyPassedBeam(motor,run,originalBeam)","ShadowCastingMode.ShadowsOnly","ShadowCastingMode.On","collider.Raycast(ray","hit.collider==collider"])
    check("[NX lava reveal]" in workflow and "[NX lava reveal pixels]" in workflow and "proof/lava-probes/18b-canyon-lava-off.png" in workflow,"native 24m reveal proof log and paired negative required")
    snippets(proof,"24m real molten reveal and selective graphic occlusion",["CaptureLavaPair(output,motor,run,pool,originalBeam)","Physics.RaycastAll","hit.collider==ignoredSolid","FarLavaDistribution","18b-canyon-lava-off.png"])
    check("run.ToDepot()" in proof and "fresh.Phase!=RunPhase.Ready" in proof,
          "licensed run proof tests return to depot as well as retry")
    atmosphere=(ASSETS/"Art"/"DistrictAtmosphere.cginc").read_text()
    snippets(atmosphere,"local periodic chapter lighting",["frac(z/384.)*384.",
        "smoothstep(116.,140.,q)","smoothstep(244.,268.,q)","smoothstep(372.,396.,wrapped)",
        "if(city<.5)return base","if(ax<3.42&&p.y>.023&&p.y<4.2)return base",
        "nxDistrictPeriodic(p.z-4.,16.)","localZ-6.","localZ-16.","localZ-26.",
        "nxDistrictPeriodic(localZ-3.,6.2)","nxDistrictSky"])
    for filename in ("TransitEnamel.shader","Dusk.shader"):
        check('#include "DistrictAtmosphere.cginc"' in (ASSETS/"Art"/filename).read_text(),
              "chapter atmosphere live integration "+filename)
    transit=(ASSETS/"Art"/"TransitEnamel.shader").read_text()
    check(transit.count("DistrictFinish(")==5 and "nxDistrictSurface(base" in transit,
          "all four existing quality/map branches apply localized chapter lighting")
    # Independent mathematical check of the actual authored transition constants.
    def smooth(a,b,z):
        t=max(0,min(1,(z-a)/(b-a)));return t*t*(3-2*t)
    def weights(z):
        q=(z/384)%1*384
        mid=smooth(116,140,q)*(1-smooth(244,268,q))
        wrapped=q+384 if q<12 else q
        end=smooth(244,268,wrapped)*(1-smooth(372,396,wrapped))
        return 1-mid-end,mid,end
    for i in range(-7680,7680):
        z=i*.1;a=weights(z);b=weights(z+384);c=weights(z+.01)
        check(abs(sum(a)-1)<1e-8 and min(a)>=-1e-8 and
              max(abs(x-y) for x,y in zip(a,b))<1e-8 and
              max(abs(x-y) for x,y in zip(a,c))<.001,
              "periodic smooth normalized chapter weight")
    night=read("NightChapters")
    snippets(night,"three authored static night chapters",["enum NightChapter { Station, Plaza, Port }",
        "StationChapter();break","PlazaChapter();break","PortChapter();break",
        "StationRib(4f);StationRib(20f)","PlazaBlade(sign,x,z","Crane(-16.7f","PortBridge(23.1f)",
        "Служебный вокзал","Транзитная площадь","Ночной порт"])
    check("BuildNightChapter();" in read("CitySection"),"night chapter geometry merged into actual scene mesh")
    check((ROOT/"Tests"/"NightChapterChecks.cs").is_file(),"independent night chapter palette and geometry checks supplied")
    scene_ancestry()
    gameplay_integration()
    quality_and_gantry()
    hero_geometry()
    hud_geometry()
    if args.proof_dir: verify_proof_dir(args.proof_dir)
    print("PASS: %d additional Stage3 static integration/baseline/HUD geometry checks." % count)
    print("LIMIT: no actual UI click, Android multitouch, app-process lifecycle, Unity render, FPS or device measured by this script.")

if __name__ == "__main__":
    main()
