using UnityEngine;
namespace NeonExpress {
    // All six world/runner combinations are independent. Same choices survive a quick retry;
    // a fresh player session starts with the new route featured.
    [DefaultExecutionOrder(40)]
    public sealed class PresentationSelection:MonoBehaviour {
        public static bool Sun {get;private set;}=true;
        public static int Hero {get;private set;}=1;
        public static readonly string[] Names={"Курьер 07","Аврора","Гелиос"};
        public static string MapName=>Sun?"Солнечная бухта":"Ночной экспресс";
        public static string HeroName=>Names[Hero];
        RunnerPose pose;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewSession(){Sun=true;Hero=1;}
        void Awake(){pose=FindFirstObjectByType<RunnerPose>();}
        void Start(){Reapply();AirRailPass.Install(FindFirstObjectByType<RunnerMotor>());VisualProfile.Apply();CourierShadow.Install(pose);ForkGantry.Install(FindFirstObjectByType<RunnerMotor>());}
        public void Reapply(){SceneStyle.Apply(Sun);if(pose)SolarHeroes.Apply(pose,Hero);}
        public void Select(bool sun,int hero){
            int next=Mathf.Clamp(hero,0,Names.Length-1);
            if(Sun!=sun){Sun=sun;SceneStyle.Apply(sun);}
            if(Hero!=next){Hero=next;if(pose)SolarHeroes.Apply(pose,Hero);}
        }
    }

}
