using System;
namespace NeonExpress {
    public enum GadgetKind {None,Magnet,Shield,JetShoes}
    // Pure per-run gadget state. Pauses never call Advance; each new session creates a fresh state.
    public sealed class GadgetState {
        public const double MagnetPeriod=12, MagnetDuration=4;
        public const float MagnetRadius=2.6f, JetHeightMultiplier=1.25f;
        public GadgetKind Kind{get;private set;}
        public double Elapsed{get;private set;}
        public int ShieldBlocks{get;private set;}
        public int MagnetCharges{get;private set;}
        public bool JetAirborne{get;private set;}
        public bool ShieldReady=>Kind==GadgetKind.Shield&&ShieldBlocks==0;
        public bool Active=>Kind==GadgetKind.Magnet?MagnetAt(Elapsed):Kind==GadgetKind.Shield?ShieldReady:Kind==GadgetKind.JetShoes&&JetAirborne;
        public float Status01{
            get {
                if(Kind==GadgetKind.Magnet){
                    double cycle=Elapsed%MagnetPeriod;
                    return (float)(cycle<MagnetDuration?1-cycle/MagnetDuration:(cycle-MagnetDuration)/(MagnetPeriod-MagnetDuration));
                }
                return Kind==GadgetKind.JetShoes||ShieldReady?1:0;
            }
        }
        public bool Select(GadgetKind kind){
            if(kind<GadgetKind.None||kind>GadgetKind.JetShoes)return false;
            Kind=kind;Elapsed=0;ShieldBlocks=MagnetCharges=0;JetAirborne=false;return true;
        }
        public void Advance(float dt){if(dt>0&&!float.IsInfinity(dt))Elapsed+=dt;}
        public bool MagnetAt(double at)=>Kind==GadgetKind.Magnet&&at>=0&&at%MagnetPeriod<MagnetDuration;
        public bool MagnetSweep(double before,double after,float x0,float x1,float y0,float y1,float height,ChargeSpec charge,float dt){
            // Evaluate exactly where the actual swept chainage crosses the charge. Checking
            // cycle phase at that interpolated time avoids frame-rate-dependent pulse edges.
            if(Kind!=GadgetKind.Magnet||after<=before||charge.Z<before||charge.Z>after||dt<=0)return false;
            double t=(charge.Z-before)/(after-before);
            if(!MagnetAt(Elapsed+dt*t))return false;
            double x=x0+(x1-x0)*t-charge.Lane*2.25;
            double y=y0+(y1-y0)*t+height*.5-.88;
            return x*x+y*y<=MagnetRadius*MagnetRadius;
        }
        public void RecordMagnetCharge(){if(Kind==GadgetKind.Magnet&&MagnetCharges<int.MaxValue)MagnetCharges++;}
        public bool TryAbsorb(){if(!ShieldReady)return false;ShieldBlocks=1;return true;}
        public float JumpHeight(float baseHeight)=>Kind==GadgetKind.JetShoes?baseHeight*JetHeightMultiplier:baseHeight;
        public void ObserveJump(bool launched,bool grounded){JetAirborne=Kind==GadgetKind.JetShoes&&!grounded&&(launched||JetAirborne);}
    }
}
