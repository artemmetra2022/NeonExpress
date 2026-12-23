using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
    // One static vertex-coloured draw mesh per street section; no texture loads or per-frame allocations.
    [ExecuteAlways,RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class CitySection:MonoBehaviour{
        [SerializeField,Range(0,11)] int district;
        Mesh generated,solarHigh,solarLow,night,snowHigh,snowLow,canyonHigh,canyonLow;
        MeshFilter filter;
        RouteTheme currentTheme;bool currentUltra,regionNear,regionInitialized;
        void OnEnable(){filter=GetComponent<MeshFilter>();SceneStyle.Register(this);SetStyle(SceneStyle.Theme);
            // A recycled/generated geometry section keeps these renderer flags across LODs.
            if(Application.isPlaying){var r=GetComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;r.receiveShadows=true;}
        }
        internal void SetStyle(bool sun)=>SetStyle(sun?RouteTheme.Coast:RouteTheme.Night);
        void Show(Mesh mesh){if(generated==mesh)return;generated=mesh;if(filter)filter.sharedMesh=mesh;}
        Mesh RegionalMesh(RouteTheme theme,bool ultra){
            bool snow=theme==RouteTheme.Snow;
            Mesh requested=snow?(ultra?snowHigh:snowLow):(ultra?canyonHigh:canyonLow);
            if(!requested){
                var draft=new ExpandedWorld(district,ultra,snow);
                requested=DistrictMesh.Create((snow?"Winter District ":"Canyon District ")+district.ToString("00")+(ultra?" / Ultra":" / Balanced"),draft.pos,draft.norm,draft.colors,draft.indices,district);
                if(snow){if(ultra)snowHigh=requested;else snowLow=requested;}
                else{if(ultra)canyonHigh=requested;else canyonLow=requested;}
            }
            return requested;
        }
        // A prewarm step creates a single cached mesh but never touches the visible renderer.
        internal void Prewarm(RouteTheme theme,bool ultra){
            if(RegionalLodPolicy.IsRegional(theme)){RegionalMesh(theme,ultra);return;}
            if(theme==RouteTheme.Coast){
                Mesh requested=ultra?solarHigh:solarLow;
                if(!requested){
                    var draft=new SolarDistrict(district,ultra);
                    requested=DistrictMesh.Create("Solar District "+district.ToString("00")+(ultra?" / Ultra":" / Balanced"),draft.pos,draft.norm,draft.colors,draft.indices,district,draft.motions);
                    if(ultra)solarHigh=requested;else solarLow=requested;
                }
            }else if(!night){
                var draft=new DistrictGeometry(district);
                night=DistrictMesh.Create("Nightglass District "+district.ToString("00"),draft.pos,draft.norm,draft.colors,draft.indices,district,draft.motions);
            }
        }
        internal bool IsPrepared(RouteTheme theme,bool ultra){
            if(theme==RouteTheme.Coast)return ultra?solarHigh:solarLow;
            if(theme==RouteTheme.Night)return night;
            return theme==RouteTheme.Snow?(ultra?snowHigh:snowLow):(ultra?canyonHigh:canyonLow);
        }
        internal void SetStyle(RouteTheme theme){
            bool ultra=VisualProfile.Ultra;
            if(generated!=null&&currentTheme==theme&&(theme==RouteTheme.Night||currentUltra==ultra))return;
            currentTheme=theme;currentUltra=ultra;regionNear=regionInitialized=false;
            // Exactly one indexed static section draw, shared original theme-aware material.
            if(theme==RouteTheme.Coast){
                Prewarm(theme,ultra);Show(ultra?solarHigh:solarLow);
            }else if(theme==RouteTheme.Night){
                Prewarm(theme,false);Show(night);
            }else{
                // Synchronous path for scene restore/programmatic selection; depot button
                // has prewarmed both references, so this path here just reads the caches.
                Mesh low=RegionalMesh(theme,false);
                if(ultra)RegionalMesh(theme,true);
                Show(low);
            }
        }
        internal void UpdateRegionalLod(float runnerZ,float sectionZ){
            if(!RegionalLodPolicy.IsRegional(currentTheme)||!generated)return;
            bool near=RegionalLodPolicy.High(currentTheme,currentUltra,regionInitialized,regionNear,runnerZ,sectionZ);
            if(regionInitialized&&near==regionNear)return;
            regionInitialized=true;regionNear=near;
            Mesh selected=currentTheme==RouteTheme.Snow?(near?snowHigh:snowLow):(near?canyonHigh:canyonLow);
            // Only cached references can be selected here: no build fallback in the game loop.
            if(selected)Show(selected);
        }
        void Release(Mesh mesh){
            if(!mesh)return;if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);
        }
        void OnDisable(){
            SceneStyle.Unregister(this);if(filter)filter.sharedMesh=null;
            Release(solarHigh);Release(solarLow);Release(night);Release(snowHigh);Release(snowLow);Release(canyonHigh);Release(canyonLow);
            generated=solarHigh=solarLow=night=snowHigh=snowLow=canyonHigh=canyonLow=null;
            filter=null;regionNear=regionInitialized=false;
        }
    }
    // CPU-side authored geometry; can be audited without an editor or renderer.
    public sealed partial class DistrictGeometry {
        public readonly List<Vector3> pos=new List<Vector3>(), norm=new List<Vector3>();
        public readonly List<int> indices=new List<int>(); public readonly List<Color32> colors=new List<Color32>();
        readonly int district; System.Random prng;
        public DistrictGeometry(int variant){district=variant; Build();}
        // A tightly controlled nocturnal palette. Vertex alpha is lighting data, never opacity:
        // 0 = solid surface, 64 = diffuse light reflected on wet tarmac, 255 = lamp or signage.
        static Color32 C(int hex,byte l=0) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,l);
        static Color32 L(int hex) => C(hex,255);
        static readonly Color32 Road=C(0x263244),Outer=C(0x28394c),Metal=C(0x1f3144),Steel=C(0x475c72),
            Ink=C(0x101827),Blue=C(0x243b53),Glass=C(0x192b43),Mauve=C(0x33344a),
            Aqua=L(0x65e3dc), Ice=L(0xa6ecdf),Amber=L(0xffc18a),Rose=L(0xff7191),
            Chalk=C(0x98b2bb),Trim=C(0x405a67);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color) {
            Quad(a,b,c,d,color,color,color,color);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 aColor,Color32 bColor,Color32 cColor,Color32 dColor){
            int k=pos.Count; Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
            for(int j=0;j<4;j++)norm.Add(n);
            colors.Add(aColor);colors.Add(bColor);colors.Add(cColor);colors.Add(dColor);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        void Box(float x,float y,float z,float w,float h,float l,Color32 color){
            float a=x-w*.5f,b=x+w*.5f,c=y-h*.5f,d=y+h*.5f,e=z-l*.5f,f=z+l*.5f;
            Vector3 p000=V(a,c,e),p001=V(a,c,f),p010=V(a,d,e),p011=V(a,d,f),
              p100=V(b,c,e),p101=V(b,c,f),p110=V(b,d,e),p111=V(b,d,f);
            Quad(p010,p011,p111,p110,color);Quad(p000,p100,p101,p001,color);Quad(p000,p010,p110,p100,color);
            Quad(p001,p101,p111,p011,color);Quad(p000,p001,p011,p010,color);Quad(p100,p110,p111,p101,color);
        }
        // Thin planes are used for glazing, paint and luminous inserts, rather than 3D boxes for every pixel.
        void Ground(float x,float z,float width,float length,float y,Color32 color){
            Quad(V(x-width*.5f,y,z-length*.5f),V(x-width*.5f,y,z+length*.5f),
                 V(x+width*.5f,y,z+length*.5f),V(x+width*.5f,y,z-length*.5f),color);
        }
        void Front(float x,float y,float z,float w,float h,Color32 color,bool rear=false) {
            Vector3 a=V(x-w*.5f,y-h*.5f,z),b=V(x-w*.5f,y+h*.5f,z),c=V(x+w*.5f,y+h*.5f,z),d=V(x+w*.5f,y-h*.5f,z);
            if(rear)Quad(d,c,b,a,color);else Quad(a,b,c,d,color);
        }
        void Side(int sign,float x,float y,float z,float depth,float height,Color32 color){
            Vector3 a=V(x,y-height*.5f,z-depth*.5f),b=V(x,y-height*.5f,z+depth*.5f),
                c=V(x,y+height*.5f,z+depth*.5f),d=V(x,y+height*.5f,z-depth*.5f);
            if(sign>0)Quad(a,b,c,d,color);else Quad(d,c,b,a,color);
        }
        void Beam(Vector3 a,Vector3 b,float width,Color32 color){
            Vector3 length=(b-a).normalized;
            Vector3 across=Vector3.Cross(length,Mathf.Abs(length.z)>.95f?Vector3.right:Vector3.forward).normalized*width*.5f;
            Vector3 deep=Vector3.Cross(length,across).normalized*width*.5f;
            Vector3[] ring={across+deep,-across+deep,-across-deep,across-deep};
            for(int i=0;i<4;i++){int j=(i+1)%4; Quad(a+ring[i],a+ring[j],b+ring[j],b+ring[i],color);}
            Quad(a+ring[0],a+ring[3],a+ring[2],a+ring[1],color);
            Quad(b+ring[0],b+ring[1],b+ring[2],b+ring[3],color);
        }
        float R(float min,float max)=>min+(float)prng.NextDouble()*(max-min);
        // Rectangular building slab with two glazed faces (towards rail and camera), window groups,
        // black mullions and slab-edge fins. Lighting follows coherent occupancy zones, not random pixels.
        void Facade(int sign,float x,float z,float w,float bottom,float top,float d,int style,int phase,Color32 shell,int setback=0){
            float h=top-bottom;Box(x,bottom+h*.5f,z,w,h,d,shell);
            float grid=style==1?3.2f:style==2?2.45f:2.75f;
            int floors=Mathf.Max(1,(int)(h/grid));
            int cols=Mathf.Clamp((int)(w/1.5f),2,8), sideCols=Mathf.Clamp((int)(d/1.65f),2,7);
            float cw=w/cols,cd=d/sideCols,frontZ=z-d*.5f-.012f,insideX=x-sign*(w*.5f+.012f);
            for(int f=0;f<floors;f++){
                float y=bottom+(f+.61f)*grid;
                if(y+grid*.34f>top)continue;
                // Horizontal glass bands are recessed behind the matte cladding and pale structural ribs.
                Front(x,y,frontZ,w-.15f,grid*.62f,Glass);
                Side(sign,insideX,y,z,d-.15f,grid*.62f,Glass);
                int zone=(f/3+phase)%5;
                Color32 lit=zone<=1?L(0x8caaa9):zone==2?L(0xb7a58d):L(0x668b9f);
                for(int c=0;c<cols;c++){
                    bool occupied=(c/2+zone+phase)%4!=3 && ((f+phase+c/2)%6)!=5;
                    if(!occupied)continue;
                    float wx=x-w*.5f+(c+.50f)*cw;
                    // Large soft window and slim interior ceiling strip. The strip establishes depth.
                    Front(wx,y,frontZ-.004f,cw*.67f,grid*.48f,C((zone==2?0x92745f:0x52768a),32));
                    if((f+phase)%4!=2)Front(wx,y+grid*.23f,frontZ-.009f,cw*.57f,grid*.055f,lit);
                }
                for(int c=0;c<sideCols;c++){
                    if((c/2+phase+zone)%4==2||(f+c/2+phase)%7==5)continue;
                    float wz=z-d*.5f+(c+.50f)*cd;
                    Side(sign,insideX-sign*.004f,y,wz,cd*.67f,grid*.48f,C(zone==2?0x92745f:0x52768a,32));
                    if((c+f+phase)%6!=4) Side(sign,insideX-sign*.01f,y+grid*.23f,wz,cd*.56f,grid*.055f,lit);
                }
                if((f+1)%3==0 || style==1){
                    Box(x,bottom+(f+.99f)*grid,z,w+.14f,.095f,d+.14f,style==1?Trim:Steel);
                }
            }
            // Vertical fins provide real volumes and silhouettes when viewed at grazing angle.
            for(int c=0;c<=cols;c+=style==2?2:1){
                Box(x-w*.5f+c*cw,bottom+h*.5f,z-d*.5f-.065f,.082f,h,.13f,style==2?Steel:Trim);
                if(c==0||c==cols)Box(x-w*.5f+c*cw,bottom+h*.5f,z,.18f,h,d+.06f,Metal);
            }
            for(int c=0;c<=sideCols;c+=2)
                Box(x-sign*w*.5f,bottom+h*.5f,z-d*.5f+c*cd,.125f,h,.085f,Trim);
            Box(x,top+.105f,z,w+.28f,.21f,d+.28f,Trim);
            // Mechanical headhouse and a thinner rim emitting muted ivory or teal.
            if(setback==0)Box(x+w*.05f,top+.64f,z,w*.67f,1.08f,d*.68f,Ink);
            if(style==1||((phase+district)%4)==0)Front(x,top+.045f,z-d*.5f-.145f,w*.9f,.062f,style==1?Aqua:Amber);
        }
        void Tower(int sign,float x,float z,float w,float h,float d,int tier,int style,int phase){
            float baseY=-10, top=baseY+h;
            Color32 shell=tier==1?C(0x22263c):style==1?C(0x293d53):style==2?Mauve:Blue;
            if(style==0){
                Facade(sign,x,z,w,baseY,top,d,style,phase,shell);
                if(tier==0){
                    Box(x-w*.2f,top+1.65f,z,w*.42f,2.1f,d*.33f,Glass);
                    Box(x-w*.2f,top+2.9f,z,.065f,1.65f,.065f,Steel);
                    Box(x-w*.2f,top+3.75f,z,.135f,.14f,.135f,Rose);
                }
            }else if(style==1){
                float shoulder=baseY+h*.56f;
                Facade(sign,x,z,w,baseY,shoulder,d,style,phase,shell,1);
                Facade(sign,x+sign*.2f,z+.33f,w*.82f,shoulder,top,d*.76f,style,phase+2,shell);
                Box(x+sign*.2f,top+1.1f,z+.33f,w*.07f,2.2f,d*.08f,Steel);
            }else{
                float podium=baseY+h*.28f;
                Facade(sign,x,z,w*1.10f,baseY,podium,d,style,phase,shell,1);
                Facade(sign,x-sign*.15f,z,w*.76f,podium,top,d*.90f,style,phase+3,shell);
                Box(x+sign*.05f,top+.68f,z,w*.60f,1.27f,d*.65f,Trim);
                Box(x,top+1.45f,z,w*.66f,.27f,d*.68f,Ink);
            }
            float accentH=Mathf.Min(h*.61f,18f),cy=baseY+h*.46f;
            if(tier==0 && phase%3==0){
                float edge=x-sign*(w*.50f+.065f);
                Box(edge,cy,z-d*.34f,.07f,accentH,.08f,C(0x205d61,32));
                Box(edge-sign*.01f,cy,z-d*.34f,.025f,accentH,.032f,Aqua);
            }
        }
        // Short signed text built from a handful of strokes; no font texture or extra drawcalls.
        static readonly string[] Seven={"abcdef","bc","abged","abgcd","fgbc","afgcd","afgecd","abc","abcdefg","abfgcd"};
        void Glyph(int id,float x,float y,float z,float unit,Color32 light){
            string segs=Seven[id%10];float w=unit*.53f,h=unit,b=unit*.085f;
            for(int i=0;i<segs.Length;i++){
                switch(segs[i]){
                    case 'a':Front(x,y+h*.50f,z,w,b,light);break;
                    case 'd':Front(x,y-h*.50f,z,w,b,light);break;
                    case 'g':Front(x,y,z,w,b,light);break;
                    case 'b':Front(x+w*.50f,y+h*.26f,z,b,h*.39f,light);break;
                    case 'c':Front(x+w*.50f,y-h*.26f,z,b,h*.39f,light);break;
                    case 'e':Front(x-w*.50f,y-h*.26f,z,b,h*.39f,light);break;
                    case 'f':Front(x-w*.50f,y+h*.26f,z,b,h*.39f,light);break;
                }
            }
        }
        void Landmark(){
            // "Gate 07": sculptural double halo, suspended central route glyph, flared concrete legs.
            // Arch lies far above player and remains independent of all gameplay colliders.
            float z=24,cy=2.3f;
            for(int sign=-1;sign<=1;sign+=2){
                Box(sign*4.68f,.24f,z,.91f,1.55f,1.2f,Metal);
                Beam(V(sign*4.68f,.98f,z),V(sign*4.25f,3.8f,z),.64f,Blue);
                Beam(V(sign*4.80f,1.2f,z-.48f),V(sign*4.40f,3.6f,z-.25f),.085f,Aqua);
            }
            for(int i=0;i<14;i++){
                float a=i*Mathf.PI/14,b=(i+1)*Mathf.PI/14;
                Vector3 p=V(Mathf.Cos(a)*4.54f,cy+Mathf.Sin(a)*4.55f,z),
                        q=V(Mathf.Cos(b)*4.54f,cy+Mathf.Sin(b)*4.55f,z);
                Beam(p,q,.38f,Steel);
                Beam(p+V(0,0,-.23f),q+V(0,0,-.23f),.105f,Ice);
                if(i%3==1)Beam(p+V(0,0,.24f),q+V(0,0,.24f),.065f,Amber);
            }
            Box(0,6.53f,z-.08f,2.18f,.89f,.45f,Metal);
            Front(0,6.53f,z-.312f,2.08f,.77f,Ink);
            Glyph(0,-.24f,6.55f,z-.329f,.51f,Ice);
            Glyph(7,.24f,6.55f,z-.329f,.51f,Ice);
            Front(0,6.14f,z-.328f,1.7f,.042f,Aqua);
        }
        void Reflection(float x,float z,float length,float width,int sign,Color32 source){
            // Wet road reflected light has a finite elongated footprint. Vertex gradient disappears softly.
            Color32 tint=C((source.r*95/255)<<16 | (source.g*95/255)<<8 | source.b*95/255,64);
            float a=Mathf.Max(.08f,z-length*.5f),b=Mathf.Min(31.92f,z+length*.50f);
            float left=x-width*.5f,right=x+width*.5f;
            // Keep the dull reflection close to the verge and never paint over a lane separator.
            Color32 dull=C(0x29374a,0);
            Quad(V(left,.002f,a),V(left,.002f,b),V(x+.12f,.002f,b),V(x-.12f,.002f,a),dull,dull,tint,tint);
            Quad(V(x-.12f,.002f,a),V(x+.12f,.002f,b),V(right,.002f,b),V(right,.002f,a),tint,tint,dull,dull);
        }
        void Build(){
            prng=new System.Random(39600+district*113);
            // One continuous roadway at y=0 per lane, with pale edge marks and low-contrast surface detail.
            Box(0,-.52f,16,8.48f,1.0f,32,Metal);
            Box(0,-.82f,16,7.23f,.22f,32,Steel);
            Box(0,-1.02f,16,5.64f,.38f,32,Ink);
            for(int lane=-1;lane<=1;lane++){
                float x=lane*RunnerMotor.LaneWidth;
                Box(x,-.07f,16,2.24f,.14f,32,lane==0?Road:Outer);
                for(int j=0;j<4;j++){
                    float z=j*8+4;
                    Ground(x-.102f,z,.022f,1.7f,.004f,C(0x455b70));
                    Ground(x+.102f,z,.022f,1.7f,.004f,C(0x455b70));
                    Ground(x,z-2.65f,1.90f,.014f,.001f,C(0x1d2b37));
                }
            }
            for(int sign=-1;sign<=1;sign+=2){
                Ground(sign*1.125f,16,.046f,32,.005f,Chalk);
                for(int j=0;j<8;j++){
                    float z=j*4+.82f;
                    Ground(sign*1.125f,z,.087f,.74f,.009f,Ice);
                    Ground(sign*3.395f,z,.13f,.64f,.009f,Amber);
                }
                Ground(sign*3.395f,16,.043f,32,.005f,C(0xc0ad87));
                Box(sign*3.79f,.02f,16,.52f,.20f,32,Metal);
                Box(sign*4.14f,.39f,16,.115f,.15f,32,Steel);
                Box(sign*4.14f,.16f,16,.045f,.055f,32,Trim);
                Box(sign*3.80f,.133f,16,.48f,.026f,32,Trim);
                for(int j=0;j<4;j++){
                    float z=j*8+2; Box(sign*4.14f,.26f,z,.23f,.52f,.25f,Steel);
                    bool warm=(j+district)%3==0;Color32 lamp=warm?Amber:Aqua;
                    Box(sign*3.81f,.15f,z,.075f,.024f,2.25f,lamp);
                    Reflection(sign*3.05f,z,5.8f,.55f,sign,lamp);
                }
                // Visible infrastructure: periodic deck outriggers and service conduits underneath.
                for(int i=0;i<2;i++){
                    float z=8+i*16f;
                    Box(sign*3.18f,-1.36f,z,.23f,.15f,1.8f,Steel);
                    Beam(V(sign*3.42f,-.79f,z),V(sign*1.9f,-2.14f,z),.25f,Trim);
                    Box(sign*2.7f,-2.22f,z,.44f,.24f,.60f,Steel);
                }
                // Architecture is chapter-specific: the plaza remains dense; the station
                // keeps distant silhouettes; the port opens a real unobstructed waterfront.
                NightChapter chapter=ChapterFor(district);
                for(int b=0;b<2;b++){
                    float z=b*16+R(5.3f,10.7f),w=R(5.6f,9.2f),h=R(17.5f,37.5f);
                    int style=(district+b+(sign>0?1:0))%3;
                    if(chapter==NightChapter.Plaza){
                        float towerX=sign*R(12.5f,16.9f),towerD=R(6.5f,11.1f);
                        if(sign<0)Tower(sign,towerX,z,w,h,towerD,0,style,b+district);
                        float farX=sign*R(26f,39f),farZ=z+R(-2.2f,2.2f),farW=R(8f,13.2f),farH=R(30f,53f),farD=R(9f,13.6f);
                        if(sign<0||b==0)Tower(sign,farX,farZ,farW,farH,farD,1,(style+1)%3,b+district+3);
                    }else if(chapter==NightChapter.Station){
                        Tower(sign,sign*R(26f,34f),z,R(8f,12f),R(25f,40f),R(10f,13f),1,(style+1)%3,b+district+3);
                    }else if(sign>0){
                        Tower(sign,sign*R(29f,39f),z,R(9f,13f),R(17f,29f),R(11f,14f),1,0,b+district);
                    }
                }
                if(district%2==0){
                    float x=sign*5.11f,z=8;
                    Box(x,1.52f,z,.295f,4.2f,.34f,Metal);
                    Beam(V(x,3.55f,z),V(sign*3.80f,4.1f,z),.18f,Steel);
                    Box(sign*3.80f,4.1f,z,.70f,.145f,.39f,Ink);
                    Box(sign*3.80f,4.015f,z,.61f,.025f,.30f,Amber);
                    Reflection(sign*3.07f,z-1.6f,5.5f,.5f,sign,Amber);
                }
                if((district+(sign>0?1:0))%3==0){
                    // Billboard flush to a trackside service mast, subtler than the gate.
                    float x=sign*6.9f,z=13;
                    Box(x,1.8f,z,.28f,4.7f,.37f,Metal);
                    Box(x,3.9f,z,2.22f,1.55f,.26f,Ink);
                    Front(x,3.9f,z-.14f,2.08f,1.41f,C(0x172b44));
                    Front(x,4.58f,z-.145f,2.1f,.036f,Aqua);
                    Glyph(district/10,x-.34f,4.01f,z-.150f,.64f,Ice);
                    Glyph(district%10,x+.34f,4.01f,z-.150f,.64f,Ice);
                    Front(x,3.43f,z-.15f,1.18f,.07f,Amber);
                }
            }
            // Original route posters: same city mesh and same shared material/texture for every stop.
            for(int panel=0;panel<2;panel++){
                if(panel==0 && district%3!=0 || panel==1 && district%4!=0)continue;
                int side=panel==0?-1:1;
                float x=panel==0?-6.1f:7.10f, y=panel==0?5.25f:5.50f, z=panel==0?15.7f:21.3f;
                float w=panel==0?2.85f:3.35f,h=panel==0?5.7f:5.1f;
                int print=panel==0?district/3:(1+district/4)%4;
                Box(x,y,z,w+.14f,h+.17f,.22f,Metal);Front(x,y,z-.122f,w,h,C(0xfafafa,(byte)(121+9*print)));
                Box(x,1f,z+.22f,.19f,3.8f,.26f,Trim);
                Beam(V(side*4.05f,-.79f,z+.22f),V(x,1.34f,z+.22f),.15f,Metal);
            }
            if(ChapterFor(district)==NightChapter.Plaza&&district==7)Landmark();
            BuildNightChapter();
        }
    }
}
