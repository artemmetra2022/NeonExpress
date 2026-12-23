using UnityEngine;
namespace NeonExpress {
    public enum RouteTheme { Night, Coast, Snow, Canyon }
    public static class RouteCatalog {
        public const int Count=4;
        static readonly string[] maps={"Ночной экспресс","Солнечная бухта","Полярная линия","Красный каньон"};
        static readonly string[] descriptions={"Огни города, вокзал и порт.","Море, оранжереи и белый виадук.","Снежные кварталы под северным сиянием.","Железная дорога между террасами красных скал."};
        static readonly string[][] stops={new[]{"I  /  НОЧНОЙ ВОКЗАЛ","II  /  ПЛОЩАДЬ","III  /  НОЧНОЙ ПОРТ"},new[]{"I  /  ЯХТЕННАЯ ГАВАНЬ","II  /  ОРАНЖЕРЕИ","III  /  БЕЛЫЙ ВИАДУК"},new[]{"I  /  СЕВЕРНЫЙ ВОКЗАЛ","II  /  ЛЕДЯНОЙ КАНАЛ","III  /  ХВОЙНОЕ ПРЕДМЕСТЬЕ"},new[]{"I  /  ПУСТЫННАЯ ВЕТКА","II  /  КАМЕННЫЙ ВИАДУК","III  /  ВОДОНАПОРНАЯ БАШНЯ"}};
        public const string ThemePref="nx.runner.route.v4";
        public static RouteTheme Saved(int raw)=>raw>=0&&raw<Count?(RouteTheme)raw:RouteTheme.Coast;
        public static RouteTheme Load()=>Saved(PlayerPrefs.GetInt(ThemePref,(int)RouteTheme.Coast));
        public static RouteTheme FromIndex(int index)=>(RouteTheme)(((index%Count)+Count)%Count);
        public static string Name(RouteTheme theme)=>maps[(int)FromIndex((int)theme)];
        public static string Description(RouteTheme theme)=>descriptions[(int)FromIndex((int)theme)];
        public static string Stop(RouteTheme theme,float z)=>stops[(int)FromIndex((int)theme)][RouteRibbon.Section(z)/4];
        public static bool Daylight(RouteTheme theme)=>theme==RouteTheme.Coast||theme==RouteTheme.Canyon;
    }
    [DefaultExecutionOrder(40)]
    public sealed class PresentationSelection:MonoBehaviour {
        public static RouteTheme Theme {get;private set;}=RouteTheme.Coast;
        public static bool Sun=>RouteCatalog.Daylight(Theme);
        public static int Hero {get;private set;}=1;
        public static readonly string[] Names={"Курьер 07","Аврора","Гелиос","Вектор"};
        public static string MapName=>RouteCatalog.Name(Theme);
        public static string HeroName=>Names[Hero];
        RunnerPose pose;RunnerMotor runner;
        public static bool Preparing {get;private set;}
        public RouteTheme PendingMap{get;private set;}
        public int Prepared{get;private set;}public int BuiltThisSelection{get;private set;}public int PreparationTotal{get;private set;}
        CitySection[] preparationSections;bool preparationUltra;int variants;int preparationFrame;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewSession(){Theme=RouteCatalog.Load();Hero=1;Preparing=false;}
        void Awake(){pose=FindFirstObjectByType<RunnerPose>();runner=FindFirstObjectByType<RunnerMotor>();}
        void Start(){Reapply();AirRailPass.Install(FindFirstObjectByType<RunnerMotor>());VisualProfile.Apply();CourierShadow.Install(pose);ForkGantry.Install(FindFirstObjectByType<RunnerMotor>());}
        public void Reapply(){SceneStyle.Apply(Theme);if(!ShowHero(Hero)&&Hero==3){Hero=0;ShowHero(0);}}
        bool ShowHero(int index){
            if(!pose||!runner)return false;
            if(index==3){
                if(!CC0Courier.Apply(runner,true))return false;
                SolarHeroes.Apply(pose,0);
                if(pose.SolarOriginals!=null)foreach(var part in pose.SolarOriginals)if(part)part.forceRenderingOff=true;
                return true;
            }
            if(!SolarHeroes.Apply(pose,index))return false;
            CC0Courier.Apply(runner,false);
            if(pose.SolarOriginals!=null)foreach(var part in pose.SolarOriginals)if(part)part.forceRenderingOff=false;
            return true;
        }
        // Persist only deliberate depot map changes. QA selections and quality reapplication are transient.
        public void ChooseMap(RouteTheme map){
            var run=RunSession.Current;
            if(Preparing||!run||run.Phase!=RunPhase.Ready)return;
            map=RouteCatalog.FromIndex((int)map);if(map==Theme)return;
            PendingMap=map;preparationSections=SceneStyle.SnapshotSections();Preparing=true;ResetPreparation();
        }
        void ResetPreparation(){
            preparationUltra=VisualProfile.Ultra;variants=RegionalLodPolicy.IsRegional(PendingMap)&&preparationUltra?2:1;
            BuiltThisSelection=0;Prepared=0;PreparationTotal=preparationSections.Length*variants;preparationFrame=Time.frameCount;
        }
        void ClearPreparation(){Preparing=false;preparationSections=null;}
        void OnDisable(){if(preparationSections!=null)ClearPreparation();}
        void Update(){
            if(!Preparing||preparationSections==null)return;
            var run=RunSession.Current;if(!run||run.Phase!=RunPhase.Ready){ClearPreparation();return;}
            // A quality change from an external API restarts the cache plan rather than causing
            // a synchronous build on the final commit. UI itself is locked while preparing.
            if(preparationUltra!=VisualProfile.Ultra){ResetPreparation();return;}
            if(Time.frameCount==preparationFrame)return;preparationFrame=Time.frameCount;
            while(Prepared<PreparationTotal){
                var section=preparationSections[Prepared/variants];
                bool ultra=RegionalLodPolicy.IsRegional(PendingMap)?variants==2&&Prepared%variants==1:preparationUltra;
                // Ready references cost only a lookup: a fully cached return commits next
                // frame, not after 24 artificial no-op frames. At most one heavy build remains.
                if(!section||section.IsPrepared(PendingMap,ultra)){Prepared++;continue;}
                SceneStyle.PrewarmSection(section,PendingMap,ultra);Prepared++;BuiltThisSelection++;return;
            }
            // The previous map remains entirely visible until the final frame. This commit
            // changes theme/ribbon/global shader and all mesh references together, then persists.
            RouteTheme map=PendingMap;ClearPreparation();Select(map,Hero);PlayerPrefs.SetInt(RouteCatalog.ThemePref,(int)Theme);PlayerPrefs.Save();
        }
        public void Select(bool sun,int hero)=>Select(sun?RouteTheme.Coast:RouteTheme.Night,hero);
        public void Select(RouteTheme theme,int hero){
            if(Preparing)return;
            int next=Mathf.Clamp(hero,0,Names.Length-1);theme=RouteCatalog.FromIndex((int)theme);
            if(Theme!=theme){var run=RunSession.Current;if(run&&run.Phase!=RunPhase.Ready)return;Theme=theme;SceneStyle.Apply(theme);}
            if(Hero!=next&&ShowHero(next))Hero=next;
        }
    }
}
