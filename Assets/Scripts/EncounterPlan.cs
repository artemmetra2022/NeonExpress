namespace NeonExpress {
    public enum HazardKind { None, Barrier, Beam, Block, Lava }
    public enum RouteKind { Training, Safe, Risk }
    public struct ChargeSpec {
        public int Row, Slot, Lane; public float Z;
        public ChargeSpec(int row,int slot,int lane,float z){Row=row;Slot=slot;Lane=lane;Z=z;}
    }
    // Absolute deterministic encounters; independent of pooled transforms / frame rate.
    public static class EncounterPlan {
        public const float First=55f, Spacing=58f;
        public const int FirstForkRow=4, ForkEvery=8, ChargeSlots=3;
        public const float ForkLead=24f;
        public static float Z(int row)=>First+row*Spacing;
        public static float ForkZ(int index)=>Z(FirstForkRow+index*ForkEvery)-ForkLead;
        public static int Upcoming(double distance)=>System.Math.Max(0,(int)System.Math.Ceiling((distance-First)/Spacing));
        public static int ForkIndexForRow(int row)=>row<FirstForkRow?-1:(row-FirstForkRow)/ForkEvery;
        static uint Mix(int row) {unchecked {uint x=(uint)row*2654435761u+2246822519u;x^=x>>13;return x*3266489917u;}}
        // Baseline used during the initial tutorial, retained as a stable plan for older tests.
        public static HazardKind At(int row,int lane) {
            if(row<0 || lane < -1 || lane > 1)return HazardKind.None;
            if(row==0)return lane==0?HazardKind.Barrier:HazardKind.None;
            if(row==1)return lane==0?HazardKind.Beam:HazardKind.None;
            if(row==2)return lane==0?HazardKind.Block:HazardKind.None;
            int step=(row-3)%6;int open=step<3?step-1:4-step;
            if(lane==open)return HazardKind.None;
            uint h=Mix(row);int strong=(open+((h&1)==0?1:2)+1)%3-1;
            if(lane!=strong && (row<6 || (h%5u)==0))return HazardKind.None;
            return (HazardKind)(1+(int)((h/7u+(uint)(lane+1)*5u)%3u));
        }
        public static int SafeLane(int row,RouteKind route){
            if(row<FirstForkRow || route==RouteKind.Training){
                for(int l=-1;l<=1;l++)if(At(row,l)==HazardKind.None)return l;return 0;
            }
            // Every branch starts in the selected lane. Thereafter the preferred gap moves
            // at most one lane per row along a triangle wave. No two-lane surprise.
            int step=(row-FirstForkRow)%ForkEvery;
            int phase=step%4;int left=phase<=2?phase-1:0; // -1,0,1,0
            return route==RouteKind.Risk?-left:left;
        }
        public static HazardKind At(int row,int lane,RouteKind route){
            if(row<0||lane< -1||lane>1)return HazardKind.None;
            if(row<FirstForkRow||route==RouteKind.Training)return At(row,lane);
            // The first visible row is identical before and after the branch decision.
            // Its centre barrier leaves both signed outer lanes safely available.
            if((row-FirstForkRow)%ForkEvery==0)return lane==0?HazardKind.Barrier:HazardKind.None;
            int gap=SafeLane(row,route);if(lane==gap)return HazardKind.None;
            uint h=Mix(row+((int)route)*129);
            int first=(gap+((h&1)==0?1:2)+1)%3-1;
            if(lane!=first){
                if(route==RouteKind.Safe)return HazardKind.None;
                // The risk line becomes busier gradually, but a reserved gap never closes.
                int density=System.Math.Min(9,5+row/12);
                if(h%10u>=(uint)density)return HazardKind.None;
            }
            return (HazardKind)(1+(int)((h/7u+(uint)(lane+1)*5u)%3u));
        }
        public static bool TryCharge(int row,int slot,RouteKind route,out ChargeSpec item){
            item=default;
            if(row<0||slot<0||slot>=ChargeSlots)return false;
            float z=Z(row);int lane=SafeLane(row,route);
            if(row<2){if(slot>1)return false;item=new ChargeSpec(row,slot,0,z-(slot==0?38f:24f));return true;}
            if(slot==0){int initial=ForkIndexForRow(row)>=0&&(row-FirstForkRow)%ForkEvery==0?0:lane;item=new ChargeSpec(row,0,initial,z-33f);return true;}
            if(route!=RouteKind.Risk||row<FirstForkRow)return false;
            // Extra risk-line charge before a single-lane sidestep; the last charge is on the safe line.
            if(slot==1){int adjacent=lane==0?(((Mix(row)&1u)==0)?-1:1):0;item=new ChargeSpec(row,1,adjacent,z-17f);return true;}
            item=new ChargeSpec(row,2,lane,z-8f);return true;
        }
    }
}
