using System;

namespace NeonExpress {
    // Pure rules shared by hardware input, the motor and deterministic checks.
    public enum Gesture { None, Left, Right, Jump, Slide }
    public struct RunnerInputFrame {
        public int Lane; public bool Jump; public bool Slide;
        public void Add(Gesture action) {
            switch(action) {
                case Gesture.Left: Lane--; break; case Gesture.Right: Lane++; break;
                case Gesture.Jump: Jump=true; break; case Gesture.Slide: Slide=true; break;
            }
        }
    }
    public static class RunnerLogic {
        public static Gesture Swipe(float x,float y,float threshold) {
            float ax=Math.Abs(x), ay=Math.Abs(y);
            if(Math.Max(ax,ay)<threshold) return Gesture.None;
            if(ax>ay*1.12f) return x>0?Gesture.Right:Gesture.Left;
            if(ay>ax*1.12f) return y>0?Gesture.Jump:Gesture.Slide;
            return Gesture.None;
        }
        public static int Shift(int lane,int input) {return Math.Max(-1,Math.Min(1,lane+Math.Sign(input)));}
        public static float ApproachLane(float x,float target,float dt,float rate) {
            // Frame-rate independent ease-out; snap the last millimetre.
            float result=target+(x-target)*(float)Math.Exp(-Math.Max(0,rate)*Math.Max(0,dt));
            return Math.Abs(target-result)<0.001f?target:result;
        }
        public static bool WantsJump(bool grounded,bool sliding,RunnerInputFrame command) {
            return grounded && !sliding && command.Jump;
        }
    }
}
