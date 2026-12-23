using UnityEngine;
namespace NeonExpress {
 // Fixed resource-backed visual pool. Analytic sweep in RunSession, no trigger tunnelling.
 public sealed class LavaCourse:MonoBehaviour {
  const int Capacity=3,Columns=20,Rows=12;
  readonly GameObject[] objects=new GameObject[Capacity];readonly Mesh[] meshes=new Mesh[Capacity];
  readonly int[] tags={-1,-1,-1};readonly float[] positions=new float[Capacity];
  readonly Vector3[] vertices=new Vector3[(Columns+1)*(Rows+1)];readonly Vector2[] uv=new Vector2[(Columns+1)*(Rows+1)];
  readonly int[] triangles=new int[Columns*Rows*6];RunnerMotor runner;Material mat;
  public void Initialize(RunnerMotor motor){
   runner=motor;mat=Resources.Load<Material>("CanyonLava");if(!mat){Debug.LogError("Canyon lava material is missing");return;}
   int t=0;for(int z=0;z<Rows;z++)for(int x=0;x<Columns;x++){int a=z*(Columns+1)+x,b=a+Columns+1;triangles[t++]=a;triangles[t++]=b;triangles[t++]=a+1;triangles[t++]=a+1;triangles[t++]=b;triangles[t++]=b+1;}
   for(int z=0;z<=Rows;z++)for(int x=0;x<=Columns;x++)uv[z*(Columns+1)+x]=new Vector2((float)x/Columns,(float)z/Rows);
   for(int i=0;i<Capacity;i++){var obj=new GameObject("Canyon molten fissure "+i);obj.SetActive(false);obj.transform.SetParent(transform,false);objects[i]=obj;
    var mesh=new Mesh{name="NX molten pool "+i,hideFlags=HideFlags.DontSave};mesh.MarkDynamic();meshes[i]=mesh;obj.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
   Refresh();
  }
  // The collision rectangle itself is unchanged: only boundary vertices extend
  // outwards by 0.035..0.12m. UV always refers to the original physical rectangle,
  // so the shader paints basalt only on the extra, safe border, not hidden death.
  public static Vector3 VisualPoint(int i,int j,LavaSpec spec,float z,out Vector2 texcoord){
   float u=(float)i/Columns,v=(float)j/Rows;
   float x=(u*2-1)*LavaPlan.HalfWidth,zz=(v*2-1)*LavaPlan.HalfDepth;
   float phase=(spec.Index%19)*.49f;
   if(i==0||i==Columns){
    float outX=Mathf.Clamp(.075f+.027f*Mathf.Sin(19*v+phase)+.018f*Mathf.Cos(31*v-2*phase),.035f,.12f);
    x+=(i==0?-outX:outX);
   }
   if(j==0||j==Rows){
    float outZ=Mathf.Clamp(.075f+.028f*Mathf.Cos(18*u+phase)+.017f*Mathf.Sin(35*u-2*phase),.035f,.12f);
    zz+=(j==0?-outZ:outZ);
   }
   texcoord=new Vector2(x/(2*LavaPlan.HalfWidth)+.5f,zz/(2*LavaPlan.HalfDepth)+.5f);
   bool stone=(i==0||i==Columns||j==0||j==Rows);
   float height;
   if(stone){
    // Cool basalt apron, never part of the silhouette brightness metric.
    height=.021f+.016f*(.5f+.5f*Mathf.Sin(14*u+9*v+phase));
   }else{
    // Raised molten tongues are part of the tessellated pool, not markers.
    // Two meandering wavefronts and irregular overlapping bubbles give the
    // bright liquid some vertical silhouette at the long chase-camera angle.
    float head=.18f+.061f*Mathf.Sin(15*u+phase)+.043f*Mathf.Sin(39*u-phase);
    float tail=.64f+.08f*Mathf.Cos(13*u+phase*.7f);
    float d1=(v-head)*8.8f,d2=(v-tail)*9.8f;
    float waveFront=Mathf.Exp(-d1*d1)*(.46f+.54f*Mathf.Pow(.5f+.5f*Mathf.Sin(27*u+phase),2));
    float innerWave=Mathf.Exp(-d2*d2)*(.56f+.44f*Mathf.Cos(23*u-phase));
    float swell=.5f+.5f*Mathf.Sin(17*u+13*v+phase)*Mathf.Cos(12*v-7*u);
    float mask=Mathf.Sin(Mathf.PI*u);
    height=Mathf.Min(.154f,.037f+mask*(.106f*waveFront+.090f*innerWave+.022f*swell));
   }
   return new Vector3(spec.X+x+RouteRibbon.Center(z+zz),height,zz);
  }
  void Rebuild(int slot,LavaSpec spec,float z){
   for(int j=0;j<=Rows;j++)for(int i=0;i<=Columns;i++){
    int k=j*(Columns+1)+i;vertices[k]=VisualPoint(i,j,spec,z,out uv[k]);
   }
   var m=meshes[slot];m.Clear();m.vertices=vertices;m.uv=uv;m.triangles=triangles;m.RecalculateNormals();m.RecalculateBounds();
   var b=m.bounds;b.Expand(new Vector3(0,.05f,0));m.bounds=b; // animated liquid remains inside culling bounds
   objects[slot].transform.position=new Vector3(0,0,z);tags[slot]=spec.Index;positions[slot]=z;
  }
  public void Refresh(){
   if(!runner||!mat)return;var session=RunSession.Current;
   bool active=SceneStyle.Theme==RouteTheme.Canyon&&session&&(session.Phase==RunPhase.Running||session.Phase==RunPhase.Crashed||session.Phase==RunPhase.Paused);
   if(!active){for(int i=0;i<Capacity;i++){objects[i].SetActive(false);tags[i]=-1;}return;}
   for(int i=0;i<Capacity;i++){int index=LavaPlan.FirstNear(runner.Distance-8)+i;LavaSpec spec;
    bool visible=LavaPlan.TryAt(index,out spec)&&spec.Z>=runner.Distance-8&&spec.Z<=runner.Distance+160;
    GameObject obj=objects[i];if(obj.activeSelf!=visible)obj.SetActive(visible);if(!visible){tags[i]=-1;continue;}
    float z=(float)(spec.Z-runner.Distance)+runner.transform.position.z;if(tags[i]!=index||Mathf.Abs(positions[i]-z)>.10f)Rebuild(i,spec,z);
   }
  }
  void OnDestroy(){foreach(var mesh in meshes)if(mesh)Destroy(mesh);}
 }
}
