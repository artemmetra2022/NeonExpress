using System;
using UnityEngine;

namespace NeonExpress {
    // All screen geometry is explicit (no GUILayout). Interactive buttons are present
    // on every IMGUI event, even when timeScale is zero in the pause menu.
    public sealed class TransitHud : MonoBehaviour {
        [SerializeField] RunnerMotor runner;
        readonly Color ice=new Color(.49f,1f,.88f), paper=new Color(.94f,.96f,.99f),
            muted=new Color(.66f,.73f,.80f), dark=new Color(.024f,.043f,.074f,.98f),
            panel=new Color(.038f,.066f,.100f,.94f), line=new Color(.19f,.32f,.39f,.8f),
            rust=new Color(1f,.63f,.36f), red=new Color(1f,.42f,.39f),
            shade=new Color(.014f,.023f,.047f,.76f);
        GUIStyle textStyle,primaryStyle,secondaryStyle,pauseStyle;
        Texture2D primaryNormal,primaryActive,secondaryNormal,secondaryActive;
        HudLayout layout;float u=1,buttonHeight=58,w,h; int lastMeters=int.MinValue;
        string meterText="0 м";

        Rect R(float x,float y,float width,float height)=>new Rect(x*u,y*u,width*u,height*u);
        Texture2D Swatch(Color c){
            var t=new Texture2D(1,1,TextureFormat.RGBA32,false){hideFlags=HideFlags.DontSave,filterMode=FilterMode.Point};
            t.SetPixel(0,0,c);t.Apply(false,true);return t;
        }
        GUIStyle ButtonStyle(Texture2D normal,Texture2D active,Color color){
            var style=new GUIStyle(GUI.skin.button){
                fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false,
                padding=new RectOffset(0,0,0,0),margin=new RectOffset(0,0,0,0),
                border=new RectOffset(0,0,0,0)
            };
            style.normal.background=style.focused.background=normal;
            style.hover.background=style.active.background=active;
            style.onNormal.background=style.onFocused.background=normal;
            style.onHover.background=style.onActive.background=active;
            style.normal.textColor=style.hover.textColor=style.active.textColor=style.focused.textColor=color;
            style.onNormal.textColor=style.onHover.textColor=style.onActive.textColor=style.onFocused.textColor=color;
            return style;
        }
        void EnsureStyles(){
            if(textStyle!=null)return;
            textStyle=new GUIStyle(GUI.skin.label){
                padding=new RectOffset(0,0,0,0),margin=new RectOffset(0,0,0,0),
                richText=false,wordWrap=false,clipping=TextClipping.Clip
            };
            primaryNormal=Swatch(ice);primaryActive=Swatch(new Color(.29f,.77f,.68f));
            secondaryNormal=Swatch(new Color(.12f,.20f,.25f,.99f));secondaryActive=Swatch(new Color(.21f,.33f,.37f,.99f));
            primaryStyle=ButtonStyle(primaryNormal,primaryActive,new Color(.022f,.075f,.085f));
            secondaryStyle=ButtonStyle(secondaryNormal,secondaryActive,paper);
            pauseStyle=ButtonStyle(secondaryNormal,secondaryActive,ice);
        }
        void OnDestroy(){
            if(activeHud==this)activeHud=null;
            if(primaryNormal)Destroy(primaryNormal); if(primaryActive)Destroy(primaryActive);
            if(secondaryNormal)Destroy(secondaryNormal); if(secondaryActive)Destroy(secondaryActive);
        }
        void ScreenFill(Rect rect, Color color){
            if(Event.current.type!=EventType.Repaint)return;
            Color saved=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=saved;
        }
        void Fill(float x,float y,float width,float height,Color color){ScreenFill(R(x,y,width,height),color);}
        void Text(float x,float y,float width,float height,string s,int font,Color c,
                FontStyle weight=FontStyle.Normal,TextAnchor anchor=TextAnchor.MiddleLeft){
            textStyle.fontSize=Mathf.RoundToInt(font*u);
            textStyle.fontStyle=weight;textStyle.alignment=anchor;textStyle.normal.textColor=c;
            GUI.Label(R(x,y,width,height),s,textStyle);
        }
        bool Button(float x,float y,float width,float height,string s,bool primary){
            GUIStyle style=primary?primaryStyle:secondaryStyle;style.fontSize=Mathf.RoundToInt(17*u);
            // Do not skip input or layout events here.
            bool clicked=GUI.Button(R(x,y,width,height),s,style);
            if(!primary){
                Fill(x,y,width,1,line);Fill(x,y+height-1,width,1,line);
            }
            return clicked;
        }
        bool Button(Rect r,string s,bool primary)=>Button(r.x,r.y,r.width,r.height,s,primary);
        // The narrowest physical devices need the full requested touch rectangle,
        // but the visible face need not conceal the live character preview.
        bool CompactButton(Rect target,string label,bool primary){
            bool clicked=GUI.Button(R(target.x,target.y,target.width,target.height),GUIContent.none,GUIStyle.none);
            float bh=Mathf.Min(target.height,68),yy=target.center.y-bh*.5f;
            Fill(target.x,target.y,target.width,target.height,new Color(.014f,.023f,.047f,.20f));
            Fill(target.x,target.y,target.width,1,line);Fill(target.x,target.yMax-1,target.width,1,line);
            Fill(target.x,target.y,1,target.height,line);Fill(target.xMax-1,target.y,1,target.height,line);
            Fill(target.x+4,yy,target.width-8,bh,primary?ice:panel);
            Text(target.x+8,yy,target.width-16,bh,label,16,primary?dark:paper,FontStyle.Bold,TextAnchor.MiddleCenter);
            return clicked;
        }
        string Meters(double distance){
            int d=(int)Math.Min(int.MaxValue,Math.Max(0,Math.Floor(distance)));
            if(d!=lastMeters){lastMeters=d;meterText=d.ToString("N0",System.Globalization.CultureInfo.InvariantCulture).Replace(","," ")+" м";}
            return meterText;
        }
        void LaneMarker(float x,float y,float width,float height,int lane,Color accent){
            Fill(x,y,width,height,panel);
            float track=(width-12)/3f;
            for(int i=-1;i<=1;i++){
                float xx=x+6+(i+1)*track;
                Fill(xx+2,y+5,track-4,height-10,i==lane?accent:line);
                if(i==lane)Fill(xx+track*.44f,y+height-10,track*.12f,4,dark);
            }
        }
        // Graphic hazard icons are miniature instruction diagrams, with no external sprites.
        void HazardIcon(float x,float y,int kind){
            Fill(x,y,54,50,dark);Fill(x+5,y+42,44,2,line);
            if(kind==0){
                // low barrier and raised trajectory
                Fill(x+30,y+25,15,16,rust);Fill(x+30,y+25,15,3,paper);
                Fill(x+12,y+23,3,14,ice);Fill(x+15,y+20,3,4,ice);Fill(x+18,y+15,3,6,ice);
                Fill(x+21,y+12,12,3,ice);Fill(x+33,y+15,4,3,ice);Fill(x+37,y+18,3,4,ice);
            }else if(kind==1){
                // suspended beam and horizontal slide
                Fill(x+5,y+12,44,8,rust);Fill(x+9,y+20,3,21,line);Fill(x+42,y+20,3,21,line);
                Fill(x+16,y+34,22,6,ice);Fill(x+37,y+30,6,8,ice);
            }else{
                Fill(x+6,y+9,13,31,line);Fill(x+20,y+9,14,31,rust);Fill(x+36,y+9,12,31,line);
                Fill(x+11,y+31,15,3,ice);Fill(x+9,y+28,4,9,ice);
                Fill(x+6,y+30,4,5,ice);
            }
        }
        void Instruction(float x,float y,float width,int kind,string title,string hint){
            Fill(x,y,width,56,panel);Fill(x+65,y+55,width-72,1,line);
            HazardIcon(x+5,y+3,kind);
            Text(x+72,y+4,width-80,25,title,14,paper,FontStyle.Bold);
            Text(x+72,y+29,width-80,22,hint,12,muted);
        }
        float CenterWidth()=>Mathf.Min(w-30,380f);

        // Preview the next row while already near it. Three cells mirror lane order;
        // colour AND shape communicate the action. Never hides the route beneath the hero.
        int lastApproach=-1; string approachText="";
        void Approach(float x,float y) {
            int row=EncounterPlan.Upcoming(runner.Distance);
            double remain=EncounterPlan.Z(row)-runner.Distance;
            if(remain<0 || remain>32)return;
            int metres=(int)System.Math.Ceiling(remain);
            if(lastApproach!=metres){lastApproach=metres;approachText="ВПЕРЕДИ   "+metres+" м";}
            Fill(x,y,152,53,panel);Text(x+8,y+1,140,20,approachText,10,muted,FontStyle.Bold);
            for(int lane=-1;lane<=1;lane++){
                var kind=RunSession.Current.HazardAt(row,lane);float xx=x+7+(lane+1)*47;
                bool selected=runner.Lane==lane;
                var color=kind==HazardKind.Barrier?rust:kind==HazardKind.Beam?ice:kind==HazardKind.Block?red:muted;
                Fill(xx,y+22,43,23,dark);
                string mark=kind==HazardKind.Barrier?"↑":kind==HazardKind.Beam?"↓":kind==HazardKind.Block?"×":"·";
                Text(xx,y+19,43,27,mark,18,color,FontStyle.Bold,TextAnchor.MiddleCenter);
                if(selected)Fill(xx+3,y+46,37,2,paper);
            }
        }

        static readonly string[] CoastStops={"I  /  ЯХТЕННАЯ ГАВАНЬ","II  /  ОРАНЖЕРЕИ","III  /  БЕЛЫЙ ВИАДУК"};
        static readonly string[] NightStops={"I  /  НОЧНОЙ ВОКЗАЛ","II  /  ПЛОЩАДЬ","III  /  НОЧНОЙ ПОРТ"};
        static string DistrictLabel(float z,bool sun){return (sun?CoastStops:NightStops)[RouteRibbon.Section(z)/4];}
        void Running(RunSession session){
            Stats(session);const float m=14;
            Rect pauseRect=layout.PauseButton;
            float meterW=layout.MetrePanelWidth;
            Fill(m,m,meterW,78,panel);Fill(m,m,3,78,ice);
            Text(m+13,m+3,meterW-19,23,DistrictLabel(runner.transform.position.z,PresentationSelection.Sun),meterW<165?9:11,ice,FontStyle.Bold);
            Text(m+13,m+26,meterW-19,45,Meters(runner.Distance),meterW<165?23:28,paper,FontStyle.Bold);
            Approach(m,m+85);
            pauseStyle.fontSize=Mathf.RoundToInt(13*u);
            bool pause=GUI.Button(R(pauseRect.x,pauseRect.y,pauseRect.width,pauseRect.height),"",pauseStyle);
            float cx=pauseRect.center.x,cy=pauseRect.center.y;
            Fill(cx-9,cy-19,6,16,ice);Fill(cx+3,cy-19,6,16,ice);
            Text(pauseRect.x,cy+3,pauseRect.width,23,"Пауза",11,paper,FontStyle.Bold,TextAnchor.MiddleCenter);
            float laneW=98,laneX=pauseRect.xMax-laneW,laneY=pauseRect.yMax+10;
            Text(laneX,laneY-2,laneW,16,"ПОЛОСА",10,muted,FontStyle.Bold,TextAnchor.MiddleCenter);
            LaneMarker(laneX,laneY+14,laneW,24,runner.Lane,ice);
            string state=runner.IsSliding?"ПОДКАТ":!runner.IsGrounded?"ПРЫЖОК":"АВТОБЕГ";
            Fill(m,h-47,120,31,panel);
            Fill(m,h-47,3,31,runner.IsGrounded?ice:rust);
            Text(m+9,h-47,110,31,state,12,paper,FontStyle.Bold);
            Text(m+128,h-33,w-2*m-128,22,"РЕКОРД СЕССИИ  "+bestText,10,ice,FontStyle.Bold,TextAnchor.MiddleRight);
            RunExtras(session);
            if(pause&&MouseAllowed())session.PauseRun();
        }

        PresentationSelection selection;
        bool help; int lastScore=-1,lastBest=-1,lastCombo=-1;
        string scoreText="",bestText="",comboText="";
        readonly Color gold=new Color(1f,.79f,.42f);
        static TransitHud activeHud;
        public static bool GuideOpen=>activeHud && activeHud.help;
        static int AtButton(Vector2 finger){
            if(!activeHud)return 0;
            Rect safe=Screen.safeArea;
            if(safe.width<2||safe.height<2)safe=new Rect(0,0,Screen.width,Screen.height);
            return HudLayout.Create(safe,Screen.dpi).RunningButtonAt(finger);
        }
        public static bool OwnsPress(Vector2 finger)=>AtButton(finger)!=0;
        float lastFinger=-10;
        bool MouseAllowed()=>Time.unscaledTime-lastFinger>.35f && Input.touchCount==0;
        const string DiagnosticPreference="nx.frameDiagnostics.v1";
        public static bool DiagnosticsEnabled {get;private set;}
        readonly FrameDiagnostics frames=new FrameDiagnostics();
        public FrameDiagnostics FrameReading=>frames;
        public static void SetDiagnostics(bool enabled){
            DiagnosticsEnabled=enabled;PlayerPrefs.SetInt(DiagnosticPreference,enabled?1:0);PlayerPrefs.Save();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void LoadDiagnostics(){DiagnosticsEnabled=PlayerPrefs.GetInt(DiagnosticPreference,0)!=0;}
        bool hasFocus=true,appPaused;
        void OnApplicationPause(bool paused){appPaused=paused;if(paused)StopSampling();}
        void OnApplicationFocus(bool focused){hasFocus=focused;if(!focused)StopSampling();}
        void StopSampling(){frames.Observe(false,0,0,0,false);}
        void LateUpdate(){
            if(!DiagnosticsEnabled){StopSampling();return;}
            bool ignoreFocus=false;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            // Xvfb has no window manager; only the explicitly launched proof process
            // may ignore focus. OS application pause always disables sampling.
            ignoreFocus=ProofCapture.Enabled;
#endif
            if(!FrameDiagnostics.CanSample(DiagnosticsEnabled,hasFocus,appPaused,ignoreFocus)){StopSampling();return;}
            var session=RunSession.Current;
            if(!session||!session.Live){StopSampling();return;}
            frames.Observe(true,Time.realtimeSinceStartupAsDouble,Screen.width,Screen.height,VisualProfile.Ultra);
        }
        void Update(){
            if(help&&Input.GetKeyDown(KeyCode.Escape))help=false;
            var session=RunSession.Current;if(!session||!session.Live)return;
            // Direct finger-ID input lets a second thumb activate dash while the first one swipes.
            for(int i=0;i<Input.touchCount;i++){
                Touch finger=Input.GetTouch(i);if(finger.phase!=TouchPhase.Began)continue;
                int action=AtButton(finger.position);if(action==0)continue;
                lastFinger=Time.unscaledTime;if(action==1)session.PauseRun();else session.TryDash();
                break;
            }
        }
        void Awake(){activeHud=this;selection=gameObject.AddComponent<PresentationSelection>();}
        void Stats(RunSession session){
            if(lastScore!=session.Score){lastScore=session.Score;scoreText=lastScore.ToString();}
            if(lastBest!=session.BestScore){lastBest=session.BestScore;bestText=lastBest.ToString();}
            if(lastCombo!=session.Combo){lastCombo=session.Combo;comboText=lastCombo>1?"×"+lastCombo:"–";}
        }
        void Pick(float x,float y,float width,float height,string s,bool active,bool isHero,int value){
            bool click=Button(x,y,width,height,s,active);
            if(active)Fill(x+4,y+height-4,width-8,3,gold);
            if(click && !active){if(isHero)selection.Select(PresentationSelection.Sun,value);else selection.Select(value==1,PresentationSelection.Hero);}
        }
        void Pick(Rect r,string s,bool active,bool isHero,int value)=>Pick(r.x,r.y,r.width,r.height,s,active,isHero,value);
        void Ready(RunSession session){
            if(help){
                Rect card=layout.HelpPanel;float cw=card.width,x=card.x,y=card.y;
                float content=layout.HelpDiagnostics.y-y-8;
                Fill(x,y,cw,card.height,panel);Fill(x,y,cw,3,gold);
                Text(x+12,y+6,cw-24,27,"ПАМЯТКА КУРЬЕРА",18,paper,FontStyle.Bold);
                if(content>=375){
                    Instruction(x+10,y+44,cw-20,0,"БАРЬЕР","Прыгни: свайп вверх / пробел");
                    Instruction(x+10,y+104,cw-20,1,"БАЛКА","Подкат: свайп вниз / S или ↓");
                    Instruction(x+10,y+164,cw-20,2,"БЛОК","Смени полосу: свайп / A D");
                    Text(x+12,y+227,cw-24,22,"ЭНЕРГИЯ / РЫВОК",13,gold,FontStyle.Bold);
                    Text(x+12,y+254,cw-24,20,"Собери заряды, нажми РЫВОК или Shift.",12,paper);
                    Text(x+12,y+280,cw-24,20,"Точный манёвр у преграды даёт комбо.",12,muted);
                    Text(x+12,y+306,cw-24,20,"Развилки: тихий путь или больше зарядов.",12,muted);
                    Text(x+12,y+339,cw-24,24,"FPS: 2 с реальных кадров в забеге.",12,ice);
                }else{
                    string[] lines={"↑    БАРЬЕР: свайп вверх / пробел","↓    БАЛКА: свайп вниз / S","← → БЛОК: свайп вбок / A D","РЫВОК: накопи заряды / Shift","Развилки: тихий путь или риск","FPS: 2 с реальных кадров в забеге."};
                    float row=Mathf.Min(30,(content-34)/lines.Length);
                    for(int i=0;i<lines.Length;i++)
                        Text(x+12,y+34+i*row,cw-24,row,lines[i],12,i==5?ice:paper);
                }
                if(Button(layout.HelpDiagnostics,DiagnosticsEnabled?"FPS / p95: ВКЛ":"FPS / p95: ВЫКЛ",false))SetDiagnostics(!DiagnosticsEnabled);
                if(Button(layout.HelpClose,"К ВЫБОРУ",true))help=false;
                return;
            }
            if(layout.CompactDepot){
                Text(6,0,w-12,24,"НЕОНОВЫЙ ЭКСПРЕСС",14,gold,FontStyle.Bold,TextAnchor.MiddleCenter);
                if(CompactButton(layout.CompactHeaderQuality,VisualProfile.Ultra?"Ультра • 4×":"Баланс • 2×",false))VisualProfile.Toggle();
                if(CompactButton(layout.CompactHeaderHelp,"Управление ?",false))help=true;
                Rect map=layout.CompactDepotChoice(0),hero=layout.CompactDepotChoice(1),start=layout.CompactDepotChoice(2);
                if(CompactButton(map,"МАРШРУТ  •  "+PresentationSelection.MapName+"   ›",false))
                    selection.Select(!PresentationSelection.Sun,PresentationSelection.Hero);
                if(CompactButton(hero,"КУРЬЕР  •  "+PresentationSelection.HeroName+"   ›",false))
                    selection.Select(PresentationSelection.Sun,(PresentationSelection.Hero+1)%PresentationSelection.Names.Length);
                if(CompactButton(start,"НАЧАТЬ ЗАБЕГ  →",true))session.BeginRun();
                return;
            }
            Rect header=layout.NormalHeader;
            float margin=header.y,cw2=header.width,left=header.x;
            float helpW=layout.NormalHelpWidth,setupW=layout.NormalSetupWidth;
            bool stacked=layout.HeaderStacked;float capH=header.height;
            Fill(left,margin,cw2,capH,panel);Fill(left,margin,3,capH,gold);
            Text(left+12,margin+4,stacked?cw2-24:cw2-helpW-setupW-24,19,"NX   /   КОЛЛЕКЦИЯ 04",10,gold,FontStyle.Bold);
            Text(left+12,margin+21,stacked?cw2-24:cw2-helpW-setupW-24,stacked?26:38,"Неоновый экспресс",18,paper,FontStyle.Bold);
            if(Button(layout.NormalHeaderQuality,VisualProfile.Ultra?"Ультра":"Баланс",false))VisualProfile.Toggle();
            if(Button(layout.NormalHeaderHelp,"?",false))help=true;
            // Small degree of opacity above and below; the centre remains fully transparent for the live preview.
            Rect menu=layout.NormalMenu;float bh=layout.ButtonHeight,total=menu.height;
            float yy=menu.y;Fill(left,yy,cw2,total,panel);Fill(left,yy,cw2,2,gold);
            Text(left+10,yy+7,cw2-20,21,"01   МАРШРУТ",11,gold,FontStyle.Bold);
            Pick(layout.NormalMap(0),"Ночной",!PresentationSelection.Sun,false,0);
            Pick(layout.NormalMap(1),"Солнечный",PresentationSelection.Sun,false,1);
            float y2=yy+bh+39;
            Text(left+10,y2,cw2-20,21,"02   КУРЬЕР",11,gold,FontStyle.Bold);
            for(int i=0;i<3;i++)Pick(layout.NormalHero(i),PresentationSelection.Names[i],PresentationSelection.Hero==i,true,i);
            float y3=y2+bh+37;
            Text(left+12,y3,cw2-24,20,PresentationSelection.MapName+"   /   "+PresentationSelection.HeroName,12,muted);
            if(Button(layout.NormalStart,"НАЧАТЬ ЗАБЕГ  →",true))session.BeginRun();
        }
        int diagRevision=-1;string diagFrame="",diagSurface="";
        void RunExtras(RunSession session){
            float m=14;
            Fill(m,166,156,62,panel);
            if(DiagnosticsEnabled){
                if(diagRevision!=frames.Revision){
                    diagRevision=frames.Revision;
                    var culture=System.Globalization.CultureInfo.InvariantCulture;
                    diagFrame=frames.HasReading
                        ?"FPS "+frames.Fps.ToString("0.#",culture)+" | p95 "+frames.P95Milliseconds.ToString("0.#",culture)+" ms"
                        :"FPS / p95: замер...";
                    diagSurface=frames.Width+"×"+frames.Height+"  "+(frames.Ultra?"Ультра":"Баланс")+(frames.HasReading&&frames.SampleCount<8?"  n="+frames.SampleCount:"");
                }
                Text(m+8,168,140,19,"Очки "+scoreText+"  /  "+comboText,12,paper,FontStyle.Bold);
                Text(m+8,188,140,18,diagFrame,10,ice,FontStyle.Bold);
                Text(m+8,207,140,18,diagSurface,11,muted);
            }else{
                Text(m+8,169,140,21,"ОЧКИ  "+scoreText,15,paper,FontStyle.Bold);
                Text(m+8,193,142,24,"КОМБО  "+comboText,12,gold,FontStyle.Bold);
            }
            Rect dash=layout.DashButton;
            Color color=session.CanDash||session.Dashing?gold:muted;
            if(Button(dash,session.Dashing?"РЫВОК!":"РЫВОК",session.CanDash)&&MouseAllowed())session.TryDash();
            Fill(dash.x,dash.yMax+3,dash.width,5,line);Fill(dash.x,dash.yMax+3,Mathf.Clamp01(session.Dashing?session.Dash01:session.Energy01)*dash.width,5,color);
            Text(dash.x,dash.yMax+9,dash.width,18,session.Dashing?"АКТИВЕН":session.CanDash?"ЗАРЯЖЕН   /   SHIFT":"ЭНЕРГИЯ",9,color,FontStyle.Bold,TextAnchor.MiddleCenter);
            if(session.Dashing){Fill(0,0,4,h,gold);Fill(w-4,0,4,h,gold);}
            if(session.UpcomingFork || session.ShowForkChoice){
                Rect notice=layout.ForkNotice;
                Fill(notice.x,notice.y,notice.width,notice.height,panel);Fill(notice.x,notice.y,2,notice.height,gold);
                Text(notice.x+8,notice.y+1,notice.width-16,16,"РАЗВИЛКА",9,gold,FontStyle.Bold,TextAnchor.MiddleCenter);
                Text(notice.x+8,notice.y+14,notice.width-16,20,session.UpcomingFork?"← Тихая      Риск →":session.RouteName,12,paper,FontStyle.Bold,TextAnchor.MiddleCenter);
            }
        }

        void Pause(RunSession session){
            if(layout.CompactPause){
                float cp_cw=w-12,cp_bh=buttonHeight,cp_height=124+2*cp_bh,cp_x=6,cp_y=(h-cp_height)*.5f;
                Fill(cp_x,cp_y,cp_cw,cp_height,panel);Fill(cp_x,cp_y,cp_cw,3,ice);
                Text(cp_x+12,cp_y+13,cp_cw-24,38,"ПАУЗА",27,paper,FontStyle.Bold);
                Text(cp_x+12,cp_y+53,cp_cw-24,32,Meters(runner.Distance),21,ice,FontStyle.Bold);
                float cp_ww=(cp_cw-18)*.5f;
                bool cp_resume=Button(cp_x+6,cp_y+100,cp_ww,cp_bh,"Продолжить",true);
                bool cp_restart=Button(cp_x+12+cp_ww,cp_y+100,cp_ww,cp_bh,"Заново",false);
                bool cp_depot=Button(cp_x+6,cp_y+108+cp_bh,cp_ww,cp_bh,"В депо",false);
                bool cp_quality=Button(cp_x+12+cp_ww,cp_y+108+cp_bh,cp_ww,cp_bh,VisualProfile.Ultra?"Ультра • 4×":"Баланс • 2×",false);
                if(cp_resume)session.ResumeRun();else if(cp_restart)session.RestartRun();else if(cp_depot)session.ToDepot();else if(cp_quality)VisualProfile.Toggle();
                return;
            }
            float cw=CenterWidth(),height=168+3*buttonHeight+18,x=(w-cw)*.5f,y=(h-height)*.5f;
            Fill(x,y,cw,height,panel);Fill(x,y,cw,3,ice);
            Text(x+20,y+12,cw-40,20,"NX / ОСТАНОВКА",12,ice,FontStyle.Bold);
            Text(x+19,y+44,cw-38,43,"ПАУЗА",33,paper,FontStyle.Bold);
            Text(x+20,y+87,cw-40,31,Meters(runner.Distance),21,ice,FontStyle.Bold);
            bool resume=Button(x+18,y+130,cw-36,buttonHeight,"ПРОДОЛЖИТЬ  →",true);
            bool restart=Button(x+18,y+142+buttonHeight,cw-36,buttonHeight,"Начать заново",false);
            float ww=(cw-42)*.5f;float y3=y+151+2*buttonHeight;
            bool home=Button(x+18,y3,ww,buttonHeight,"В депо",false);
            bool quality=Button(x+24+ww,y3,ww,buttonHeight,VisualProfile.Ultra?"Ультра • 4×":"Баланс • 2×",false);
            if(resume)session.ResumeRun();else if(restart)session.RestartRun();else if(home)session.ToDepot();else if(quality)VisualProfile.Toggle();
        }

        void Crash(RunSession session){
            if(layout.CompactCrash){
                Stats(session);float cp_cw=w-12,cp_bh=buttonHeight,cp_height=268+2*cp_bh,cp_x=6,cp_y=(h-cp_height)*.5f;
                Fill(cp_x,cp_y,cp_cw,cp_height,panel);Fill(cp_x,cp_y,cp_cw,3,red);
                Text(cp_x+12,cp_y+12,cp_cw-24,36,"ЗАБЕГ ОКОНЧЕН",23,paper,FontStyle.Bold);
                Text(cp_x+12,cp_y+52,cp_cw-24,44,Meters(session.EndDistance),29,ice,FontStyle.Bold);
                Text(cp_x+12,cp_y+101,cp_cw-24,24,"Очки: "+scoreText,16,paper,FontStyle.Bold);
                Text(cp_x+12,cp_y+126,cp_cw-24,24,"Рекорд сессии: "+bestText,15,paper,FontStyle.Bold);
                string cause=session.HitKind==HazardKind.Barrier?"БАРЬЕР  •  Прыгай":session.HitKind==HazardKind.Beam?"БАЛКА  •  Подкат":"ПРЕГРАДА  •  Смена полосы";
                Text(cp_x+12,cp_y+165,cp_cw-24,35,cause,14,rust,FontStyle.Bold);
                Text(cp_x+12,cp_y+204,cp_cw-24,27,"Ещё одна попытка. Ты сможешь.",12,ice);
                if(Button(cp_x+8,cp_y+244,cp_cw-16,cp_bh,"ЕЩЁ РАЗ  →",true))session.RestartRun();
                if(Button(cp_x+8,cp_y+252+cp_bh,cp_cw-16,cp_bh,"В депо: карта и курьер",false))session.ToDepot();
                return;
            }
            Stats(session);float bh=buttonHeight;float cw=CenterWidth(),height=348+2*bh,x=(w-cw)*.5f,y=(h-height)*.5f;
            Fill(x,y,cw,height,panel);Fill(x,y,cw,3,red);
            Text(x+16,y+13,cw-32,20,"NX / МАРШРУТ ПРЕРВАН",11,red,FontStyle.Bold);
            Text(x+16,y+40,cw-32,39,"ЗАБЕГ ОКОНЧЕН",24,paper,FontStyle.Bold);
            Text(x+16,y+94,cw-32,20,"ПРОЙДЕНО",11,muted,FontStyle.Bold);
            Text(x+15,y+116,cw-30,49,Meters(session.EndDistance),35,ice,FontStyle.Bold);
            Fill(x+16,y+176,cw-32,1,line);
            switch(session.HitKind){
                case HazardKind.Barrier:
                    Instruction(x+12,y+190,cw-24,0,"СТОЛКНОВЕНИЕ: БАРЬЕР","Прыгни перед препятствием.");break;
                case HazardKind.Beam:
                    Instruction(x+12,y+190,cw-24,1,"СТОЛКНОВЕНИЕ: БАЛКА","Сделай подкат под балкой.");break;
                case HazardKind.Block:
                    Instruction(x+12,y+190,cw-24,2,"СТОЛКНОВЕНИЕ: ПРЕГРАДА","Заранее уйди на соседнюю полосу.");break;
                default:
                    Text(x+16,y+192,cw-32,29,"СТОЛКНОВЕНИЕ",14,paper,FontStyle.Bold);
                    Text(x+16,y+223,cw-32,24,"Следи за полосой и препятствиями.",12,muted);break;
            }
            Text(x+16,y+256,cw-32,24,"Ещё одна попытка. Ты сможешь.",12,ice);
            Text(x+16,y+284,cw-32,28,"Очки: "+scoreText+"   /   Рекорд сессии: "+bestText,16,paper,FontStyle.Bold);
            if(Button(x+16,y+322,cw-32,bh,"ЕЩЁ РАЗ  →",true))session.RestartRun();
            if(Button(x+16,y+330+bh,cw-32,bh,"В депо: карта и курьер",false))session.ToDepot();
        }

        void OnGUI(){
            if(!runner)return;
            var session=RunSession.Current;if(session==null)return;
            EnsureStyles();
            Rect safe=Screen.safeArea;
            if(safe.width<2||safe.height<2)safe=new Rect(0,0,Screen.width,Screen.height);
            layout=HudLayout.Create(safe,Screen.dpi);u=layout.Scale;w=layout.Width;h=layout.Height;buttonHeight=layout.ButtonHeight;
            RunPhase phase=session.Phase; // snapshot so control tree is stable for the current event
            if(phase==RunPhase.Paused||phase==RunPhase.Crashed||phase==RunPhase.Ready&&help)ScreenFill(new Rect(0,0,Screen.width,Screen.height),shade);
            GUI.BeginGroup(new Rect(safe.x,Screen.height-safe.yMax,safe.width,safe.height));
            try{
                switch(phase){
                    case RunPhase.Ready:Ready(session);break;
                    case RunPhase.Running:Running(session);break;
                    case RunPhase.Paused:Pause(session);break;
                    case RunPhase.Crashed:Crash(session);break;
                }
            } finally { GUI.EndGroup(); }
        }
    }
}
