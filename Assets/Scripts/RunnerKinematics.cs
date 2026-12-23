using System;
namespace NeonExpress {
    // All values are SI units; the motor supplies the real CharacterController contacts.
    public sealed class RunnerKinematics {
        public int Lane {get; private set;}
        public double Distance {get; private set;}
        public bool Grounded {get; private set;}
        public bool Sliding => slideLeft>0;
        public float VerticalSpeed{get;private set;}
        float slideLeft;
        public struct Step { public float X,Y,Z; }
        public Step Advance(RunnerInputFrame command,float x,float dt,bool controllerGrounded,float speed,float width,
                            float laneResponse,float jumpHeight,float gravity,float slideSeconds){
            if(dt<=0)return default;
            Lane=RunnerLogic.Shift(Lane,command.Lane);
            Grounded=controllerGrounded||Grounded;
            slideLeft=Math.Max(0,slideLeft-dt);
            if(RunnerLogic.WantsJump(Grounded,Sliding,command)){
                VerticalSpeed=(float)Math.Sqrt(2*gravity*jumpHeight);Grounded=false;
            }else if(Grounded&&command.Slide&&!Sliding)slideLeft=slideSeconds;
            if(Grounded&&VerticalSpeed<=0)VerticalSpeed=-1.5f;
            float y=VerticalSpeed*dt-.5f*gravity*dt*dt;VerticalSpeed-=gravity*dt;
            return new Step{X=RunnerLogic.ApproachLane(x,Lane*width,dt,laneResponse)-x,Y=y,Z=speed*dt};
        }
        // A fatal analytic sweep can precede the end of one CharacterController displacement.
        // Called only during the crash transition, never during an active run or successful pass.
        public void ClampFatalTravel(double contactDistance){Distance=Math.Max(0,Math.Min(Distance,contactDistance));}
        public void Contact(bool below,bool above,float forwardTravel){
            Grounded=below;
            if(below&&VerticalSpeed<0)VerticalSpeed=-1.5f;
            if(above&&VerticalSpeed>0)VerticalSpeed=0;
            Distance+=Math.Max(0,forwardTravel);
        }
    }
}
