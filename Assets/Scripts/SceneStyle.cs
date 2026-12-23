using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress{
    // One route setting controls both the real city geometry and all surface/sky lighting.
    // Components register on enable so route selection also survives scene restart.
    public static class SceneStyle{
        static readonly HashSet<CitySection> sections=new HashSet<CitySection>();
        static readonly int SolarID=Shader.PropertyToID("_NXSolar");
        public static bool Solar{get;private set;}
        internal static void Register(CitySection section){sections.Add(section);}
        internal static void Unregister(CitySection section){sections.Remove(section);}
        public static void Apply(bool sun){
            Solar=sun;
            Shader.SetGlobalFloat(SolarID,sun?1f:0f);
            foreach(CitySection section in sections)if(section)section.SetStyle(sun);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){
            // The new route is the default in PresentationSelection. Build it directly
            // on launch instead of generating twelve night meshes and discarding them.
            Solar=true;
            sections.RemoveWhere(s=>!s);
            Shader.SetGlobalFloat(SolarID,1);
        }
    }
}
