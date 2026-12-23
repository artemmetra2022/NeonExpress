using System;
namespace NeonExpress {
    // Pure sagittal-plane runner gait. Visual only: collision, speed, score and lane
    // movement never depend on the pose. Positive pitch points the toe downward.
    public static class GaitVisual {
        public const float Tau=6.28318530718f, StanceFraction=.53f;
        const double Rad=Math.PI/180.0;
        public const float KneeY=-.379f,KneeZ=.014f,AnkleY=-.35f,AnkleZ=.025f;
        public struct FootPlan {
            public float Z,Lift,Pitch;
            public bool Stance;
            public FootPlan(float z,float lift,float pitch,bool stance){Z=z;Lift=lift;Pitch=pitch;Stance=stance;}
        }
        public struct LegAngles {
            public float Hip,Knee,Ankle;
            public bool ReachClamped;
        }
        static readonly float[,] AdultSupport={
            {-.113f,-.094f},{-.114f,0f},{-.108f,.084f},{-.099f,.128f}
        };
        static readonly float[,] CourierSupport={
            {-.114f,-.132f},{-.114f,.194f}
        };
        static float Clamp(float x,float a,float b)=>Math.Max(a,Math.Min(b,x));
        static float Smooth(float x){x=Clamp(x,0,1);return x*x*(3-2*x);}
        public static float Repeat(float phase)=>phase-(float)Math.Floor(phase);
        public static float Reach(float speed)=>.22f+.067f*Smooth((speed-6f)/15f);
        public static float PelvisDrop(float phase) {
            // Compression before push-off. Bounded and continuous at all frame rates.
            float wave=(float)Math.Sin(phase*Tau);
            return -.064f-.017f*wave*wave;
        }
        public static FootPlan Foot(float phase,float speed,bool idle,int side){
            if(idle)return new FootPlan(side<0?-.048f:.048f,0,0,true);
            float t=Repeat(phase+(side>0?.5f:0f)), reach=Reach(speed);
            float front=reach,back=reach*.91f;
            if(t<StanceFraction){
                float s=t/StanceFraction;
                float z=front-(front+back)*s;
                float pitch=-10*(1-Smooth(s/.18f))+22*Smooth((s-.72f)/.28f);
                return new FootPlan(z,0,pitch,true);
            }
            float swing=(t-StanceFraction)/(1-StanceFraction),blend=Smooth(swing);
            float sin=(float)Math.Sin(Math.PI*swing);
            return new FootPlan(-back+(front+back)*blend,.19f*sin*sin,22f-32f*blend,false);
        }
        // Lowest envelope of actual sole samples after ankle pitch, in ankle-local metres.
        public static float SoleLow(float pitch,bool original){
            float[,] points=original?CourierSupport:AdultSupport;
            double a=pitch*Rad,c=Math.Cos(a),s=Math.Sin(a);
            double best=1;
            for(int i=0;i<points.GetLength(0);i++)best=Math.Min(best,c*points[i,0]-s*points[i,1]);
            return (float)best;
        }
        // Solve real articulated rest offsets, including their small forward offsets.
        public static LegAngles Solve(float deltaY,float deltaZ,float pitch){
            double L1=Math.Sqrt(KneeY*KneeY+KneeZ*KneeZ), L2=Math.Sqrt(AnkleY*AnkleY+AnkleZ*AnkleZ);
            double distance=Math.Sqrt(deltaY*deltaY+deltaZ*deltaZ);
            double d=Math.Max(Math.Abs(L1-L2)+.002,Math.Min(distance,L1+L2-.001));
            double beta1=Math.Atan2(-KneeZ,-KneeY),beta2=Math.Atan2(-AnkleZ,-AnkleY);
            double k=Math.Acos(Math.Max(-1,Math.Min(1,(d*d-L1*L1-L2*L2)/(2*L1*L2))));
            double direction=Math.Atan2(-deltaZ,-deltaY);
            double alpha=direction-Math.Atan2(L2*Math.Sin(k),L1+L2*Math.Cos(k));
            float hip=(float)((alpha-beta1)/Rad),knee=(float)((k+beta1-beta2)/Rad);
            return new LegAngles{Hip=hip,Knee=knee,Ankle=pitch-hip-knee,ReachClamped=Math.Abs(d-distance)>.0005};
        }
    }
}
