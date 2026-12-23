using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress{
    public static class SceneStyle {
        static readonly HashSet<CitySection> sections=new HashSet<CitySection>();
        static readonly int SolarID=Shader.PropertyToID("_NXSolar"), ThemeID=Shader.PropertyToID("_NXTheme");
        public static RouteTheme Theme{get;private set;}=RouteTheme.Coast;
        public static bool Solar=>RouteCatalog.Daylight(Theme);
        internal static void Register(CitySection section){sections.Add(section);}
        internal static void Unregister(CitySection section){sections.Remove(section);}
        internal static CitySection[] SnapshotSections(){
            var snapshot=new CitySection[sections.Count];sections.CopyTo(snapshot);return snapshot;
        }
        internal static void PrewarmSection(CitySection section,RouteTheme target,bool ultra){
            if(!section)return;
            // Baking needs the target ribbon. This one synchronous CPU step never yields,
            // changes shader globals or publishes a map. Restore before Unity can render/update.
            RouteRibbon.SetTheme(target);
            try{section.Prewarm(target,ultra);}finally{RouteRibbon.SetTheme(Theme);}
        }
        public static void Apply(RouteTheme theme){
            Theme=theme;RouteRibbon.SetTheme(theme);
            Shader.SetGlobalFloat(ThemeID,(float)theme);
            Shader.SetGlobalFloat(SolarID,Solar?1f:0f);
            foreach(CitySection section in sections)if(section)section.SetStyle(theme);
            // Final theme and shader globals are now committed for the matching real key.
            RealtimeShadowRig.Apply(theme);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){Theme=RouteCatalog.Load();RouteRibbon.SetTheme(Theme);sections.RemoveWhere(s=>!s);Shader.SetGlobalFloat(SolarID,Solar?1f:0f);Shader.SetGlobalFloat(ThemeID,(float)Theme);}
    }
}
