using System;
namespace NeonExpress {
    // Pure progression, score, dash and route rules. No Unity calls; tested with deterministic traces.
    public sealed class RunProgress {
        public const float ChargeValue=.25f, DashDuration=1.35f, ComboWindow=6.5f;
        public const int ComboCap=8;
        public float Energy01{get;private set;}
        public int Score{get;private set;}
        public int Combo{get;private set;}
        public int ChargesCollected{get;private set;}
        public int NearMissCount{get;private set;}
        public int BlocksBroken{get;private set;}
        public double Distance{get;private set;}
        public float Dash01=>Clamp01(dashLeft/DashDuration);
        public bool Dashing=>dashLeft>0;
        public bool CanDash=>!Dashing&&Energy01>=.9999f;
        public int ForkChoice{get;private set;}
        public int ForkIndex{get;private set;}=-1;
        public bool ShowForkChoice=>forkMessage>0;
        public float ForkDistance=>(float)Math.Max(0,EncounterPlan.ForkZ(ForkIndex+1)-Distance);
        public bool UpcomingFork=>ForkDistance<=48;
        public RouteKind CurrentRoute=>ForkChoice==0?RouteKind.Training:ForkChoice>0?RouteKind.Risk:RouteKind.Safe;
        public string RouteName=>CurrentRoute==RouteKind.Risk?"РИСКОВАЯ ВЕТКА":CurrentRoute==RouteKind.Safe?"ТИХАЯ ВЕТКА":"ВВОДНАЯ ЛИНИЯ";
        float dashLeft,comboLeft,forkMessage;bool brokeInDash;
        int distancePoints,previousForkChoice;
        readonly int[] collected={-1,-1,-1},lastNear={-1,-1,-1},nearRow={-1,-1,-1},brokenRow={-1,-1,-1};
        readonly bool[] nearCandidate=new bool[3];
        static float Clamp01(float v)=>Math.Max(0,Math.Min(1,v));
        static int CapCount(int v)=>v==int.MaxValue?v:v+1;
        void AddScore(int amount){Score=(int)Math.Min(int.MaxValue,(long)Score+Math.Max(0,amount));}
        public RouteKind RouteForRow(int row){
            int idx=EncounterPlan.ForkIndexForRow(row);
            if(idx<0)return RouteKind.Training;
            if(idx==ForkIndex)return CurrentRoute;
            if(idx==ForkIndex-1&&previousForkChoice!=0)return previousForkChoice>0?RouteKind.Risk:RouteKind.Safe;
            return RouteKind.Safe; // conservative preview of not-yet-selected future branch
        }
        public HazardKind HazardAt(int row,int lane)=>EncounterPlan.At(row,lane,RouteForRow(row));
        public bool IsChargeCollected(int row,int slot)=>slot>=0&&slot<collected.Length&&row<=collected[slot];
        public bool TryCollect(int row,int slot){
            if(row<0||slot<0||slot>=collected.Length||IsChargeCollected(row,slot))return false;
            collected[slot]=row;ChargesCollected=CapCount(ChargesCollected);Energy01=Clamp01(Energy01+ChargeValue);AddScore(25);return true;
        }
        public bool TryDash(){
            if(!CanDash)return false;
            Energy01=0;dashLeft=DashDuration;brokeInDash=false;return true;
        }
        public bool IsBroken(int row,int lane)=>lane>=-1&&lane<=1&&brokenRow[lane+1]==row;
        public bool TryBreak(HazardKind kind,int row,int lane){
            if(kind!=HazardKind.Block||!Dashing||brokeInDash||row<0||lane< -1||lane>1||IsBroken(row,lane))return false;
            brokeInDash=true;brokenRow[lane+1]=row;BlocksBroken=CapCount(BlocksBroken);AddScore(150);return true;
        }
        // Shield neutralization has no dash break score, block count or precision award.
        public bool TryShield(HazardKind kind,int row,int lane,GadgetState gadget){
            if(kind==HazardKind.None||row<0||lane< -1||lane>1||IsBroken(row,lane)||gadget==null||!gadget.TryAbsorb())return false;
            brokenRow[lane+1]=row;nearCandidate[lane+1]=false;return true;
        }
        public float Speed(float baseSpeed){
            float baseline=Math.Max(3,Math.Min(30,baseSpeed));
            // Tutorial starts at configured speed; progressive acceleration stops below the 30 m/s limit.
            float ramp=(float)Math.Max(0,(Distance-200)*.0035);
            float normal=Math.Min(Math.Max(baseline,23),baseline+ramp);
            return Math.Min(30,normal+(Dashing?7.5f:0));
        }
        public void ObserveNear(int row,int lane,float gap){
            if(row<0||lane< -1||lane>1||IsBroken(row,lane))return;
            int i=lane+1;
            if(nearRow[i]!=row){nearRow[i]=row;nearCandidate[i]=false;}
            // Strictly outside the conservative obstacle envelope, but close enough to be meaningful.
            if(gap>=.015f&&gap<=.65f)nearCandidate[i]=true;
        }
        public void ObservePrecision(int row,int lane,HazardKind kind,float x,float y,float bodyHeight,float halfWidth,float bottom,float top){
            // Successful jump or slide in the actual obstacle lane counts as precise play even
            // when the jump arc has more than 65cm clearance. Distant neighboring lanes do not.
            if(row<0||lane< -1||lane>1||IsBroken(row,lane)||Math.Abs(x-lane*2.25f)>Math.Min(.65f,halfWidth))return;
            bool jump=kind==HazardKind.Barrier&&y>=top+.015f;
            bool under=kind==HazardKind.Beam&&bodyHeight<=.84f&&y+bodyHeight<=bottom-.015f;
            if(!jump&&!under)return;
            int i=lane+1;if(nearRow[i]!=row){nearRow[i]=row;nearCandidate[i]=false;}
            nearCandidate[i]=true;
        }
        public bool FinishNear(int row,int lane){
            if(row<0||lane< -1||lane>1||IsBroken(row,lane))return false;
            int i=lane+1;if(nearRow[i]!=row||!nearCandidate[i]||lastNear[i]>=row)return false;
            lastNear[i]=row;nearCandidate[i]=false;
            NearMissCount=CapCount(NearMissCount);Combo=Math.Min(ComboCap,Combo+1);comboLeft=ComboWindow;AddScore(60*Combo);return true;
        }
        // LavaRun guarantees this is called only once per clean crossed pool, never for a bypass or shield.
        public void AwardLavaJump(){
            NearMissCount=CapCount(NearMissCount);Combo=Math.Min(ComboCap,Combo+1);comboLeft=ComboWindow;AddScore(60*Combo);
        }
        public void Advance(double before,double after,float beforeX,float afterX,float dt){
            if(dt<=0)return;
            dashLeft=Math.Max(0,dashLeft-dt);comboLeft=Math.Max(0,comboLeft-dt);forkMessage=Math.Max(0,forkMessage-dt);
            if(comboLeft<=0)Combo=0;
            Distance=Math.Max(Distance,after);
            int whole=(int)Math.Min(int.MaxValue,Math.Floor(Math.Max(0,Distance)));
            if(whole>distancePoints){AddScore(whole-distancePoints);distancePoints=whole;}
            while(after>=EncounterPlan.ForkZ(ForkIndex+1)){
                float at=EncounterPlan.ForkZ(ForkIndex+1);
                float t=after>before?Clamp01((float)((at-before)/(after-before))):1;
                float x=beforeX+(afterX-beforeX)*t;
                previousForkChoice=ForkChoice;ForkChoice=x>.5f?1:-1;ForkIndex++;forkMessage=2.5f;
            }
        }
        public static bool SweepCharge(double before,double after,float beforeX,float afterX,float beforeY,float afterY,float bodyHeight,ChargeSpec item){
            if(after<=before||after<item.Z-.38||before>item.Z+.38)return false;
            float t=Clamp01((float)((item.Z-before)/(after-before)));
            float x=beforeX+(afterX-beforeX)*t,y=beforeY+(afterY-beforeY)*t;
            return Math.Abs(x-item.Lane*2.25f)<=.62f&&y<1.23f&&y+bodyHeight>.53f;
        }
        public static float Clearance(float x,float y,float bodyHeight,int lane,float halfWidth,float bottom,float top){
            float lateral=Math.Abs(x-lane*2.25f)-(.32f+halfWidth);
            float vertical=Math.Max(y-top,bottom-(y+bodyHeight));
            return Math.Max(lateral,vertical);
        }
    }
}
