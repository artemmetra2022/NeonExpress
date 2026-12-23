using UnityEngine;
using NeonExpress;
using System;
static class StreetLifeChecks {
 static int checks;
 static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
 static bool RGB(Color32 c,int hex,byte alpha){return c.r==(byte)(hex>>16)&&c.g==(byte)(hex>>8)&&c.b==(byte)hex&&c.a==alpha;}
 static bool Cafe(Color32 c){return RGB(c,0xefcb87,40)||RGB(c,0xb36a52,40)||RGB(c,0x44877c,43)||RGB(c,0xb88358,42)||RGB(c,0x875a50,43);}
 static bool Market(Color32 c){return RGB(c,0x756052,0)||RGB(c,0x916457,0)||RGB(c,0x38666b,0)||RGB(c,0xffdfae,255)||RGB(c,0x4a536b,0);}
 static void Main(){
  int plaza=0,harbour=0;
  for(int id=0;id<12;id++){
   var g=new DistrictGeometry(id);int stock=0,shade=0,light=0,roof=0,near=0;bool[] blocks=new bool[2];
   for(int i=0;i<g.pos.Count;i++){
    Color32 c=g.colors[i];Vector3 p=g.pos[i];if(!Market(c))continue;
    Check(id>=4&&id<=7,"market belongs to plaza only");Check(p.x>=4.8f&&p.z>=0&&p.z<=32&&p.y>-.7f,"market exists around sidewalk; clear of travel and tile seam");
    if(p.y<1.32f)stock++;if(p.y>3.6f)roof++;
    if(p.x<8.5f&&p.y>2.42f&&p.y<3f)shade++;
    if(c.a==255)light++;if(p.x<8.2f&&p.y<2.8f)near++;
    if(p.z<11)blocks[0]=true;if(p.z>21)blocks[1]=true;
   }
   if(id>=4&&id<=7){plaza+=g.pos.Count;Console.WriteLine("Market "+id+": stock="+stock+" roof="+roof+" shade="+shade+" near="+near+" light="+light);Check(stock>500&&roof>=80&&shade>80&&near>150&&light>200&&blocks[0]&&blocks[1],"real market counters, roofs, lit windows, awnings and separate blocks "+id);}
   for(int lod=0;lod<2;lod++){
    var s=new SolarDistrict(id,lod==0);int canopy=0,chairs=0,visitors=0,door=0;
    for(int i=0;i<s.pos.Count;i++){
     Color32 c=s.colors[i];Vector3 p=s.pos[i];if(!Cafe(c))continue;
     // Marked material only occurs in the harbour art. CafeFurniture and CoastVisitor
     // have distinct color and low elevated shapes close to the route.
     Check(id<4,"cafe belongs to marina only");Check(p.x>4.5f&&p.z>0&&p.z<32,"cafe on sidewalk, no lane interference");
     if(p.y>1.7f&&p.y<2.2f&&RGB(c,0xefcb87,40))canopy++;
     if(p.y<.35f&&RGB(c,0xb88358,42))chairs++;
     if(p.x<6.4f&&p.y>.25f&&p.y<.82f&&(p.z>6.8f&&p.z<11.2f||p.z>26.5f))visitors++;
     if(p.x>8.3f&&p.x<8.5f&&p.y>.0f&&p.y<1.4f)door++;
    }
    if(id<4){harbour+=s.pos.Count;Console.WriteLine("Cafe "+id+"/"+lod+": canopy="+canopy+" chairs="+chairs+" visitors="+visitors+" door="+door);Check(canopy>40&&chairs>200&&visitors>28&&door>40,"actual storefront, striped canopy, chairs and pedestrian torso geometry "+id+"/"+lod);}
   }
  }
  Check(plaza<65535,"four tile plaza budget preserved");Console.WriteLine("PASS: "+checks+" street-life checks; plaza "+plaza+" vertices, harbour both LODs "+harbour+" vertices. Actual storefront and furnishings, both LODs, isolated from running lanes and tile seams.");
 }
}
