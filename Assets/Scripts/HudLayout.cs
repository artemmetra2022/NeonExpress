using UnityEngine;
namespace NeonExpress {
    // All coordinates below are safe-area-local, top-left logical units.
    // The same layout object drives display rectangles and touch ownership.
    public struct HudLayout {
        public Rect Safe;
        public float Scale,Width,Height,RequestedTarget,Target;
        public float ButtonHeight=>Mathf.Max(58,Target);
        public float PhysicalDp(float length,float dpi)=>length*Scale*160/(dpi>0?dpi:160);
        public float CenterWidth=>Mathf.Min(Width-30,380);
        public bool CompactDepot=>NormalHero(0).width<Target ||
                                  NormalMenu.y<NormalHeader.yMax+8;
        public bool CompactPause=>168+3*ButtonHeight+18>Height-12 ||
                                  (CenterWidth-42)*.5f<Target;
        public bool CompactCrash=>348+2*ButtonHeight>Height-12;
        public static HudLayout Create(Rect safe,float dpi){
            float scale=Mathf.Max(.22f,Mathf.Min(safe.width/365f,safe.height/620f));
            float w=safe.width/scale,h=safe.height/scale;
            float requested=48*(dpi>0?dpi:160)/160/scale;
            // Keep the 48dp target whenever four rows and two columns can fit.
            // Physically impossible tiny windows degrade gracefully, never overlap.
            float available=Mathf.Max(30,Mathf.Min((w-30)*.5f,(h-40)/4));
            return new HudLayout{Safe=safe,Scale=scale,Width=w,Height=h,
                                 RequestedTarget=requested,Target=Mathf.Min(requested,available)};
        }
        public Vector2 LocalPoint(Vector2 screenBottomLeft)=>new Vector2((screenBottomLeft.x-Safe.x)/Scale,(Safe.yMax-screenBottomLeft.y)/Scale);
        public Vector2 ScreenPoint(Vector2 logical)=>new Vector2(Safe.x+logical.x*Scale,Safe.yMax-logical.y*Scale);
        public Rect PauseButton {
            get {
                float width=Mathf.Max(64,Target),height=ButtonHeight;
                return new Rect(Width-14-width,14,width,height);
            }
        }
        public Rect DashButton {
            get {
                float width=Mathf.Max(128,Target),height=Mathf.Max(56,Target);
                return new Rect(Width-14-width,Height-64-height,width,height);
            }
        }
        public Rect ForkNotice {
            get {
                float width=Mathf.Min(230,Width-26);float y=DashButton.height>96?236:DashButton.y-42;return new Rect((Width-width)*.5f,y,width,37);
            }
        }
        public float MetrePanelWidth=>Mathf.Min(188,PauseButton.x-22);
        public float NormalWidth=>Mathf.Min(Width-24,410);
        public float NormalLeft=>(Width-NormalWidth)*.5f;
        public float NormalHelpWidth=>Mathf.Max(49,Target);
        public float NormalSetupWidth=>Mathf.Max(78,Target);
        public float NormalHeaderButtonHeight=>Mathf.Max(60,Target);
        public bool HeaderStacked=>NormalWidth-NormalHelpWidth-NormalSetupWidth-24<185;
        public Rect NormalHeader=>new Rect(NormalLeft,12,NormalWidth,
            HeaderStacked?NormalHeaderButtonHeight+51:Mathf.Max(72,NormalHeaderButtonHeight+12));
        public Rect NormalHeaderQuality=>new Rect(NormalLeft+NormalWidth-NormalHelpWidth-NormalSetupWidth-10,
            12+(HeaderStacked?45:6),NormalSetupWidth,NormalHeaderButtonHeight);
        public Rect NormalHeaderHelp=>new Rect(NormalLeft+NormalWidth-NormalHelpWidth-6,
            12+(HeaderStacked?45:6),NormalHelpWidth,NormalHeaderButtonHeight);
        public Rect NormalMenu {
            get {
                float height=116+3*ButtonHeight;
                return new Rect(NormalLeft,Height-12-height,NormalWidth,height);
            }
        }
        public Rect NormalMap(int i){
            var menu=NormalMenu;float width=(menu.width-28)/2;
            return new Rect(menu.x+(i==0?10:18+width),menu.y+32,width,ButtonHeight);
        }
        public Rect NormalHero(int i){
            var menu=NormalMenu;float width=(menu.width-32)/3;
            return new Rect(menu.x+10+(width+6)*i,menu.y+ButtonHeight+65,width,ButtonHeight);
        }
        public Rect NormalStart {
            get {
                var menu=NormalMenu;
                return new Rect(menu.x+10,menu.y+2*ButtonHeight+102,menu.width-20,ButtonHeight);
            }
        }
        public Rect CompactHeaderQuality {
            get {float width=(Width-18)*.5f;return new Rect(6,26,width,Target);}
        }
        public Rect CompactHeaderHelp {
            get {float width=(Width-18)*.5f;return new Rect(12+width,26,width,Target);}
        }
        public Rect CompactDepotChoice(int index){
            float width=Width-12,height=Target,total=3*height+8;
            return new Rect(6,Height-6-total+(height+4)*index,width,height);
        }
        public Rect HelpPanel {
            get {
                float cw=CenterWidth,hh=Mathf.Min(414+2*ButtonHeight,Height-12);
                return new Rect((Width-cw)*.5f,(Height-hh)*.5f,cw,hh);
            }
        }
        public Rect HelpDiagnostics {
            get {var r=HelpPanel;return new Rect(r.x+12,r.yMax-2*ButtonHeight-16,r.width-24,ButtonHeight);}
        }
        public Rect HelpClose {
            get {var r=HelpPanel;return new Rect(r.x+12,r.yMax-ButtonHeight-8,r.width-24,ButtonHeight);}
        }
        // A separate FPS settings sheet retains the original guide and its touch sizes.
        public Rect FpsSettingsPanel {
            get {
                float cw=Mathf.Max(CenterWidth,2*Target+18),hh=Mathf.Min(156+3*ButtonHeight+24,Height-12);
                return new Rect((Width-cw)*.5f,(Height-hh)*.5f,cw,hh);
            }
        }
        public Rect FpsSettingsRow(int index){
            var r=FpsSettingsPanel;
            return new Rect(r.x+12,r.yMax-8-(3-index)*ButtonHeight-(2-index)*8,r.width-24,ButtonHeight);
        }
        public Rect FpsLightsButton(bool right){
            var r=FpsSettingsRow(1);float gap=8;
            if((r.width-gap)*.5f<Target){
                // Wide hit rectangles for dense compact screens; the safe-area cap
                // leaves 6 units at either side of the panel and between buttons.
                var panel=FpsSettingsPanel;r.x=panel.x+6;r.width=panel.width-12;gap=6;
            }
            float w=(r.width-gap)*.5f;return new Rect(r.x+(right?w+gap:0),r.y,w,r.height);
        }
        public Rect FpsSettingsInfo {
            get {var r=FpsSettingsPanel;return new Rect(r.x+12,r.y+8,r.width-24,Mathf.Max(0,FpsSettingsRow(0).y-r.y-16));}
        }
        public Rect RunningDiagnostics=>new Rect(14,166,156,70);
        public int RunningButtonAt(Vector2 screenBottomLeft){
            Vector2 p=LocalPoint(screenBottomLeft);
            if(PauseButton.Contains(p))return 1;
            return DashButton.Contains(p)?2:0;
        }
    }
}
