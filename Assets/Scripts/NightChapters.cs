using UnityEngine;
namespace NeonExpress {
    public enum NightChapter { Station, Plaza, Port }
    // Every authored chapter appends to the same static vertex-coloured tile mesh.
    // No new objects, lights, materials, alpha cards, colliders or per-frame updates.
    public sealed partial class DistrictGeometry {
        public static NightChapter ChapterFor(int variant){
            int d=(variant%12+12)%12;return (NightChapter)(d/4);
        }
        public static string ChapterName(int variant){
            switch(ChapterFor(variant)){
                case NightChapter.Station:return "Служебный вокзал";
                case NightChapter.Plaza:return "Транзитная площадь";
                default:return "Ночной порт";
            }
        }
        static readonly Color32 StationSteel=C(0x384657),StationRoof=C(0x202c3b),
            StationWall=C(0x29343e),StationGold=L(0xffc88a),StationIce=L(0x9fe0df),
            PlazaPurple=C(0x353048),PlazaCyan=L(0x4bd4e4),PlazaPink=L(0xf48bc0),
            PlazaGold=L(0xffc983),PortDeck=C(0x273b4b),PortWater=C(0x183246),
            PortRust=C(0x72594e),PortGold=L(0xffb875),PortBlue=L(0x82cddd);
        void BuildNightChapter(){
            switch(ChapterFor(district)){
                case NightChapter.Station: StationChapter();break;
                case NightChapter.Plaza: PlazaChapter();break;
                default: PortChapter();break;
            }
        }
        void StationRib(float z){
            // Vault legs stand well outside the three lane envelopes; the curved interior
            // clears >6.8m where it crosses a running lane.
            for(int sign=-1;sign<=1;sign+=2){
                Box(sign*5.16f,1.93f,z,.55f,4.31f,.70f,StationSteel);
                Box(sign*5.16f,.12f,z,1.05f,.24f,1.15f,Metal);
                Box(sign*4.86f,2.35f,z-.36f,.07f,2.5f,.046f,StationIce);
            }
            for(int i=0;i<20;i++){
                float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;
                Vector3 p=V(Mathf.Cos(a)*5.15f,4.08f+Mathf.Sin(a)*4.0f,z),
                        q=V(Mathf.Cos(b)*5.15f,4.08f+Mathf.Sin(b)*4.0f,z);
                Beam(p,q,.32f,StationSteel);
                if(i%2==0)Beam(p+V(0,0,-.17f),q+V(0,0,-.17f),.055f,StationGold);
            }
            for(int sign=-1;sign<=1;sign+=2){
                float x=sign*2.15f;
                Beam(V(x,7.6f,z),V(x,6.55f,z),.045f,Steel);
                Box(x,6.48f,z,.98f,.15f,.64f,Ink);
                Box(x,6.394f,z,.84f,.035f,.46f,StationGold);
            }
        }
        void StationChapter(){
            // Continuous enclosed hall, real vaulted ribs and a cool translucent-looking
            // ceiling silhouette; warm hanging lamps define its rhythm.
            StationRib(4f);StationRib(20f);
            for(int i=0;i<5;i++){
                float x=(i-2)*1.95f,y=8.50f-Mathf.Abs(i-2)*.40f;
                Box(x,y,16,1.83f,.14f,32,StationRoof);
                Box(x- .87f,y-.10f,16,.07f,.06f,32,(i%2==0?StationIce:StationGold));
            }
            for(int sign=-1;sign<=1;sign+=2){
                Box(sign*7.65f,-.35f,16,4.75f,.45f,32,StationWall);
                Box(sign*8.15f,2.30f,16,.58f,5.15f,32,StationSteel);
                for(int j=0;j<4;j++){
                    float z=4+j*8;
                    Box(sign*7.79f,2.05f,z,.08f,2.42f,2.93f,Ink);
                    Side(sign,sign*7.735f,2.20f,z,2.60f,1.40f,C(0x507080,32));
                    Box(sign*7.72f,3.00f,z,.035f,.10f,2.80f,StationGold);
                    Box(sign*6.09f,.48f,z,.52f,.18f,2.1f,Trim);
                    Box(sign*6.26f,.75f,z,.07f,.50f,2.1f,Steel);
                }
                // Signal cabinet and stacked pipes on the service platform.
                Box(sign*6.7f,.63f,12.25f,1.02f,1.26f,1.30f,Ink);
                Front(sign*6.7f,1.0f,11.58f,.72f,.08f,StationIce);
                for(int k=0;k<3;k++)Box(sign*8.0f,3.57f+k*.25f,16,.095f,.095f,32,Steel);
            }
            // Portal numbers use geometric stroke lettering, not the poster texture.
            Box(0,6.3f,20f,2.9f,.92f,.37f,Ink);
            Front(0,6.3f,19.80f,2.7f,.75f,StationRoof);
            Glyph(0,-.27f,6.3f,19.785f,.57f,StationGold);
            Glyph(district+1,.27f,6.3f,19.785f,.57f,StationIce);
        }
        void PlazaBlade(int sign,float x,float z,int index){
            float height=6.9f+(index%3)*1.48f;
            Box(x,.25f,z,1.28f,.50f,1.8f,Metal);
            Box(x,height*.50f,z,.78f,height,1.4f,PlazaPurple);
            Color32 light=index%3==0?PlazaCyan:index%3==1?PlazaPink:PlazaGold;
            Side(sign,x-sign*.403f,height*.50f,z,1.34f,height*.89f,C(0x344c66,32));
            Front(x,height*.50f,z-.707f,.70f,height*.89f,Ink);
            for(int i=0;i<5;i++){
                float y=1.30f+i*(height-1.6f)/5f;
                Front(x,y,z-.714f,.63f,.22f,light);
                Side(sign,x-sign*.412f,y,z,1.24f,.13f,light);
            }
            for(int k=0;k<2;k++)Box(x+(.28f-k*.56f),height*.52f,z-.72f,.047f,height*.83f,.044f,light);
            Front(x,height-.24f,z-.716f,.67f,.14f,PlazaGold);
        }
        // Suspended kinetic-looking civic sculpture: two differently pitched, interlocking
        // enamel loops with a dark return edge and separate specular edge. Built into the static tile.
        void Oculus(float z){
            Box(0,8.52f,z,11.8f,.17f,.25f,C(0x566776));
            for(int side=-1;side<=1;side+=2){
                float x=5.84f*side;
                Box(x,4.14f,z,.30f,8.54f,.43f,C(0x52667c));
                Beam(V(x,6.42f,z-.04f),V(x*.72f,8.50f,z-.04f),.14f,Steel);
                Beam(V(side*1.14f,8.47f,z),V(side*1.14f,7.53f,z),.046f,C(0xdbbaa2));
            }
            for(int ring=0;ring<2;ring++){
                float rot=(ring==0?24f:-24f)*Mathf.Deg2Rad;
                float sn=Mathf.Sin(rot),cs=Mathf.Cos(rot);
                int count=36;
                for(int i=0;i<count;i++){
                    float a=2*Mathf.PI*i/count,b=2*Mathf.PI*(i+1)/count;
                    float x0=2.58f*Mathf.Cos(a),x1=2.58f*Mathf.Cos(b);
                    float y0=.93f*Mathf.Sin(a),y1=.93f*Mathf.Sin(b);
                    Vector3 u=V(x0*cs-y0*sn,6.74f+x0*sn+y0*cs,z+.69f*Mathf.Sin(a)*(ring==0?1:-1));
                    Vector3 v=V(x1*cs-y1*sn,6.74f+x1*sn+y1*cs,z+.69f*Mathf.Sin(b)*(ring==0?1:-1));
                    Beam(u,v,.155f,ring==0?C(0xbc8580):C(0x497e8c));
                    Beam(u+V(0,.026f,-.084f),v+V(0,.026f,-.084f),.053f,ring==0?PlazaGold:PlazaCyan);
                }
            }
            // Halo's iconic central enamel disc; open sides preserve visibility.
            Box(0,6.74f,z,.62f,.62f,.17f,Ink);
            Front(0,6.74f,z-.092f,.47f,.47f,C(0x51858d,32));
            Glyph(8,0,6.74f,z-.103f,.31f,PlazaGold);
        }
        void PlazaChapter(){
            for(int sign=-1;sign<=1;sign+=2){
                Box(sign*7.6f,-.32f,16,6.9f,.57f,32,PlazaPurple);
                // Open peopled-square-like terraces, kiosk canopies and articulated illuminated pillars.
                for(int j=0;j<3;j++){
                    float z=6+j*10.0f,x=sign*(6.6f+(j%2)*1.12f);
                    PlazaBlade(sign,x,z,district+j+(sign>0?1:0));
                    if(sign<0){
                    Box(sign*9.3f,.23f,z,2.4f,.46f,1.53f,Metal);
                    Box(sign*9.3f,.49f,z,2.24f,.07f,1.43f,C(0x5b4558));
                    Box(sign*9.3f,.78f,z+.46f,2.2f,.52f,.14f,Steel);
                    for(int e=-1;e<=1;e+=2)Box(sign*10.8f,1.36f,z+e*.72f,.09f,2.72f,.10f,Trim);
                    Box(sign*10.6f,2.76f,z,2.45f,.13f,1.85f,PlazaPurple);
                    Front(sign*10.6f,2.76f,z-.94f,2.38f,.055f,j%2==0?PlazaPink:PlazaCyan);
                    }
                }
                for(int j=0;j<4;j++)Ground(sign*(5.2f+j*.52f),16,.052f,32,-.027f,j%2==0?C(0x5e3b59):C(0x376074));
                Reflection(sign*2.94f,11,7.5f,.65f,sign,sign<0?PlazaPink:PlazaCyan);
            }
            NightMarketStreet();
            if(district==4||district==6)Oculus(24.2f);
            if(district==5)AirRailBridge();
            // Separate landmark in the second half of the square, with a bright line
            // spanning the route high above a jump.
            if(district==5){
                for(int sign=-1;sign<=1;sign+=2)Box(sign*5.2f,3.0f,24,.38f,6.1f,.42f,PlazaPurple);
                Box(0,6.04f,24,10.6f,.49f,.65f,Metal);
                Front(0,6.04f,23.666f,9.95f,.14f,PlazaPink);
                Front(0,6.22f,23.663f,9.95f,.065f,PlazaCyan);
            }
        }
        void Crane(float x,float z,bool large){
            float h=large?15.6f:12.9f;
            // Triangular truss between four legs, boom points out over the open water.
            for(int dx=-1;dx<=1;dx+=2)for(int dz=-1;dz<=1;dz+=2){
                Vector3 foot=V(x+dx*1.7f,-.65f,z+dz*1.25f),peak=V(x+dx*.66f,h-1.95f,z+dz*.66f);
                Beam(foot,peak,.28f,PortRust);
            }
            for(int i=0;i<5;i++){
                float y=1.5f+i*2.2f,wa=1.6f-i*.17f;
                Beam(V(x-wa,y,z-1.08f),V(x+wa,y+2.10f,z-1.08f),.13f,Steel);
                Beam(V(x+wa,y,z+1.08f),V(x-wa,y+2.10f,z+1.08f),.13f,Steel);
            }
            Vector3 a=V(x-1f,h-2.0f,z),b=V(x-10.0f,h+.33f,z);
            Beam(a,b,.30f,PortRust);Beam(a+V(0,.84f,0),b+V(0,.84f,0),.18f,Steel);
            for(int i=0;i<6;i++){
                Vector3 p=Vector3.Lerp(a,b,i/6f),q=Vector3.Lerp(a,b,(i+1f)/6f);
                Beam(p,q+V(0,.84f,0),.11f,PortRust);
            }
            Beam(a+V(0,-.045f,-.165f),b+V(0,-.045f,-.165f),.072f,PortGold);
            for(int j=0;j<4;j++){
                float t=.11f+j*.225f;Vector3 v=Vector3.Lerp(a,b,t);
                Box(v.x,v.y-.19f,v.z-.13f,.24f,.11f,.17f,PortGold);
            }
            Beam(b,b+V(0,-5.7f,0),.045f,Steel);
            Box(b.x,b.y-5.8f,b.z,.49f,.18f,.54f,PortGold);
            Box(x,h-2.1f,z,1.2f,.83f,1.2f,Ink);
            Front(x,h-2.1f,z-.613f,1.02f,.56f,C(0xa6c2c3,32));
            Box(x,h+.16f,z,.15f,.15f,.15f,Rose);
        }
        void PortBridge(float z){
            for(int sign=-1;sign<=1;sign+=2){
                Box(sign*5.1f,3.03f,z,.49f,6.34f,.78f,Metal);
                Box(sign*5.1f,.34f,z,1.18f,.68f,1.22f,PortDeck);
            }
            // Open luminous truss, not an obstruction: lower chord is above 5.65m.
            for(int i=0;i<8;i++){
                float a=-5.0f+i*1.25f,b=a+1.25f;
                Beam(V(a,5.95f,z-.34f),V(b,5.95f,z-.34f),.12f,PortBlue);
                Beam(V(a,7.0f,z+.34f),V(b,7.0f,z+.34f),.14f,Steel);
                Beam(V(a,5.95f,z),V(b,7f,z),.14f,PortRust);
                Beam(V(a,7f,z),V(b,5.95f,z),.12f,Steel);
            }
        }
        // A staffed harbour signal tower, with a bright glazed lantern, tapering
        // louvres and alternating ceramic bands. Warm key versus the cold shipyard.
        void HarbourBeacon(float x,float z){
            Box(x,-1.7f,z,3.8f,1.8f,4.65f,C(0x5c737c));
            for(int i=0;i<5;i++){
                float w=2.03f-i*.15f;
                Box(x,-.06f+1.23f*i,z,w,1.24f,w,i%2==0?C(0xdbbca0):C(0x914f45));
            }
            Box(x,5.76f,z,2.38f,.19f,2.37f,Steel);
            Box(x,6.55f,z,1.49f,1.45f,1.49f,C(0xedca95,32));
            Front(x,6.53f,z-.761f,1.18f,.61f,PortGold);
            for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)Box(x+a*.79f,6.55f,z+b*.79f,.085f,1.58f,.085f,Metal);
            Box(x,7.43f,z,2.11f,.24f,2.11f,C(0x915c4c));
            Box(x,7.64f,z,1.45f,.18f,1.43f,C(0xb78a64));Box(x,7.97f,z,.11f,.60f,.11f,PortGold);
            for(int k=0;k<4;k++)Box(x,6.02f+k*.33f,z-.79f,1.6f,.036f,.056f,C(0x52483d));
        }
        void PortChapter(){
            Ground(-32f,16,54,32,-2.62f,PortWater);
            Box(-7.65f,-.77f,16,5.9f,.64f,32,PortDeck);
            Box(-10.68f,-.32f,16,.35f,.48f,32,Steel);
            for(int j=0;j<5;j++){
                float z=3.0f+j*6.2f;
                Box(-10.2f,-.12f,z,.52f,.46f,.40f,PortGold);
                for(int k=0;k<3;k++)Ground(-13f-k*5.6f,z+.31f*k,.08f,2.3f,-2.608f,C(0x2d5067));
            }
            Crane(-16.7f,8.2f,district%2==0);if(district%2==1)Crane(-18.5f,23.3f,false);
            if(district==9||district==11)HarbourBeacon(-11.85f,21.5f);
            // Beacon strips follow the actual diagonal crane boom, not floating screen effects.
            // A real cargo hull silhouette with containers, bridge and navigation markers.
            if(district%2==0){
                Box(-31.6f,-1.34f,17.4f,5.9f,2.1f,21.8f,Ink);
                Box(-31.6f,-.24f,17.4f,5.4f,.22f,20.5f,PortDeck);
                for(int row=0;row<2;row++)for(int j=0;j<4;j++){
                    float x=-33.0f+row*2.25f,z=9.5f+j*3.32f;
                    Color32 c=(row+j)%3==0?PortRust:(row+j)%3==1?C(0x355d63):C(0x56556a);
                    Box(x,.48f,z,2.06f,1.22f,3.06f,c);
                    for(int f=0;f<3;f++)Box(x+1.04f,.48f,z-1.1f+f*1.08f,.04f,1.08f,.06f,Trim);
                }
                Box(-31.6f,1.01f,25.9f,4.21f,2.44f,2.98f,StationWall);
                Front(-31.6f,1.85f,24.40f,3.82f,.35f,C(0xa0b9c3,32));
                Box(-31.6f,2.31f,25.8f,.14f,.22f,.13f,PortGold);
            }
            // Low warehouses on the land side, leaving the view across the water open.
            Box(9.9f,1.94f,16,8.45f,4.2f,28.0f,PortDeck);
            Box(9.9f,4.16f,16,8.82f,.40f,28.4f,Metal);
            for(int i=0;i<4;i++){
                float z=5.5f+i*7.0f;
                Side(1,5.64f,1.76f,z,3.85f,2.90f,Ink);
                Box(5.60f,3.35f,z,.06f,.13f,3.92f,PortBlue);
                Box(6.20f,.30f,z,.93f,.60f,1.28f,PortRust);
            }
            if(district==8||district==10)PortBridge(23.1f);
            Reflection(-3.03f,18,8.5f,.54f,-1,PortGold);
        }
    }
}
