using System.Collections.Generic;
using UnityEngine;
namespace NeonExpress {
    // All eleven joints are cosmetic. CharacterController physics never reads this rig.
    public sealed class RunnerPose : MonoBehaviour {
        [SerializeField] Transform leftHip=null,rightHip=null,leftArm=null,rightArm=null,body=null;
        [SerializeField] Transform leftKnee=null,rightKnee=null,leftElbow=null,rightElbow=null;
        [SerializeField] RunnerMotor runner;
        [SerializeField] Transform leftSole=null, rightSole=null;
        Transform leftAnkle,rightAnkle;
        internal Renderer[] SolarOriginals;
        internal readonly GameObject[][] SolarInstances=new GameObject[2][];
        internal int ActiveHero=-1;
        internal bool SolarUltra;
        internal Transform HeroBone(int slot){
            switch(slot){
                case 0:return body; case 1:return leftHip; case 2:return rightHip;
                case 3:return leftKnee; case 4:return rightKnee;
                case 5:return leftArm; case 6:return rightArm; case 7:return leftElbow; case 8:return rightElbow;
                case 9:return leftAnkle; case 10:return rightAnkle;
                default:return null;
            }
        }
        public bool IsOriginal=>ActiveHero<=0;
        public struct FootContact {
            public Vector3 Heel,Toe,Ankle;
            public float Clearance, Radius;
            public bool Stance;
        }
        static readonly Vector3[] OriginalSupport={
            new Vector3(-.102f,-.114f,-.132f),new Vector3(.102f,-.114f,-.132f),
            new Vector3(-.102f,-.114f,.194f),new Vector3(.102f,-.114f,.194f)
        };
        static readonly Vector3[] AdultSupport={
            new Vector3(-.050f,-.113f,-.094f),new Vector3(.050f,-.113f,-.094f),
            new Vector3(-.053f,-.114f,0f),new Vector3(.053f,-.114f,0f),
            new Vector3(-.056f,-.108f,.084f),new Vector3(.056f,-.108f,.084f),
            new Vector3(-.038f,-.099f,.128f),new Vector3(.038f,-.099f,.128f)
        };
        float phase,low;Vector3 bodyRest,leftRest,rightRest,rigRest,leftArmRest,rightArmRest;
        bool leftPlanted,rightPlanted,setup;
        void Awake(){leftAnkle=InstallAnkle(leftKnee,leftSole,"Left");rightAnkle=InstallAnkle(rightKnee,rightSole,"Right");}
        static Transform InstallAnkle(Transform knee,Transform sole,string side){
            if(!knee)return null;
            var shoes=new List<Transform>(5);
            // Old Courier built-in boot/sole/heel parts are still original geometry.
            for(int i=0;i<knee.childCount;i++){
                var child=knee.GetChild(i);
                if(child==sole||child.localPosition.y<-.32f)shoes.Add(child);
            }
            var ankle=new GameObject(side+" Ankle / visual pivot").transform;
            ankle.SetParent(knee,false);
            ankle.localPosition=new Vector3(0,GaitVisual.AnkleY,GaitVisual.AnkleZ);
            foreach(var shoe in shoes)shoe.SetParent(ankle,true);
            return ankle;
        }
        void Start(){
            rigRest=transform.localPosition;bodyRest=body.localPosition;
            leftRest=leftHip.localPosition;rightRest=rightHip.localPosition;
            leftArmRest=leftArm.localPosition;rightArmRest=rightArm.localPosition;
            setup=true;
        }
        float Lowest(Transform ankle){
            float y=float.PositiveInfinity;
            foreach(var p in IsOriginal?OriginalSupport:AdultSupport)y=Mathf.Min(y,ankle.TransformPoint(p).y);
            return y;
        }
        public FootContact Contact(bool left){
            var ankle=left?leftAnkle:rightAnkle;if(!ankle)return default;
            return new FootContact{
                Heel=ankle.TransformPoint(0,IsOriginal?-.114f:-.113f,IsOriginal?-.132f:-.094f),
                Toe=ankle.TransformPoint(0,IsOriginal?-.114f:-.099f,IsOriginal?.194f:.128f),
                Ankle=ankle.position, Clearance=Mathf.Max(0,Lowest(ankle)),
                Radius=IsOriginal?.097f:.056f,
                Stance=left?leftPlanted:rightPlanted
            };
        }
        void PoseGroundLeg(Transform hip,Transform knee,Transform ankle,GaitVisual.FootPlan foot,
                           float floorY,float slideHip,float slideKnee,float slidePitch){
            float ankleY=floorY-GaitVisual.SoleLow(foot.Pitch,IsOriginal)+.005f+foot.Lift;
            var angles=GaitVisual.Solve(ankleY-hip.localPosition.y,foot.Z-hip.localPosition.z,foot.Pitch);
            float thigh=Mathf.Lerp(angles.Hip,slideHip,low),shin=Mathf.Lerp(angles.Knee,slideKnee,low);
            float desiredPitch=Mathf.Lerp(foot.Pitch,slidePitch,low);
            hip.localRotation=Quaternion.Euler(thigh,0,0);
            knee.localRotation=Quaternion.Euler(shin,0,0);
            ankle.localRotation=Quaternion.Euler(desiredPitch-thigh-shin,0,0);
        }
        void PoseAirLeg(Transform hip,Transform knee,Transform ankle,float airHip,float airKnee,float slideHip,float slideKnee,float pitch){
            float thigh=Mathf.Lerp(airHip,slideHip,low),shin=Mathf.Lerp(airKnee,slideKnee,low);
            hip.localRotation=Quaternion.Euler(thigh,0,0);
            knee.localRotation=Quaternion.Euler(shin,0,0);
            ankle.localRotation=Quaternion.Euler(pitch-thigh-shin,0,0);
        }
        void LateUpdate(){
            if(PresentationSelection.Hero==3)return; // Only the external rig should evaluate this frame.
            SolarHeroes.SyncProfile(this);if(!setup||!leftAnkle||!rightAnkle)return;
            var session=RunSession.Current;bool idle=session&&session.Phase==RunPhase.Ready;
            float dt=Time.deltaTime,speed=runner.ForwardSpeed;
            if(!idle)phase=Mathf.Repeat(phase+dt*Mathf.Min(speed*1.07f,16f),Mathf.PI*2);
            low=Mathf.MoveTowards(low,runner.IsSliding?1:0,dt*11);
            bool grounded=runner.IsGrounded;
            float phase01=phase/GaitVisual.Tau,wave=Mathf.Sin(phase);
            var left=GaitVisual.Foot(phase01,speed,idle,-1);
            var right=GaitVisual.Foot(phase01,speed,idle,1);
            transform.localScale=new Vector3(1,Mathf.Lerp(1,.50f,low),1);
            float drop=grounded?(idle?-.030f:GaitVisual.PelvisDrop(phase01))*(1-low):0;
            transform.localPosition=rigRest+Vector3.up*drop;
            // Keep the head/torso and hips at the same moving root.
            body.localPosition=bodyRest;
            float hip=ActiveHero==1?.104f:ActiveHero==2?.120f:leftRest.x*-1f;
            float shoulder=ActiveHero==1?.213f:ActiveHero==2?.237f:leftArmRest.x*-1f;
            leftHip.localPosition=new Vector3(-hip,leftRest.y,leftRest.z);
            rightHip.localPosition=new Vector3(hip,rightRest.y,rightRest.z);
            float shoulderY=ActiveHero==1?.623f:ActiveHero==2?.634f:leftArmRest.y;
            leftArm.localPosition=new Vector3(-shoulder,shoulderY,leftArmRest.z);
            rightArm.localPosition=new Vector3(shoulder,shoulderY,rightArmRest.z);
            float reach=Mathf.Max(.17f,GaitVisual.Reach(speed));
            float lSwing=idle?-8f:grounded?left.Z/reach*36f:17f;
            float rSwing=idle?8f:grounded?right.Z/reach*36f:-23f;
            leftArm.localRotation=Quaternion.Euler(Mathf.Lerp(lSwing,28,low),0,-5);
            rightArm.localRotation=Quaternion.Euler(Mathf.Lerp(rSwing,-25,low),0,5);
            leftElbow.localRotation=Quaternion.Euler(Mathf.Lerp(idle?-18f:-67f,-30,low),0,0);
            rightElbow.localRotation=Quaternion.Euler(Mathf.Lerp(idle?-18f:-62f,-24,low),0,0);
            body.localRotation=Quaternion.Euler((idle?2:10)+low*19,Mathf.Lerp(wave*2.7f,0,low),Mathf.Clamp(-runner.LaneVelocity*.65f,-9,9));
            if(grounded){
                // The deck collider's upper surface is actually y=0 across the entire S route.
                // Work in animated rig-local Y; yaw/tangent turns do not change this floor.
                float floorY=transform.InverseTransformPoint(new Vector3(transform.position.x,0,transform.position.z)).y;
                PoseGroundLeg(leftHip,leftKnee,leftAnkle,left,floorY,-66,54,9);
                PoseGroundLeg(rightHip,rightKnee,rightAnkle,right,floorY,-42,40,-5);
                leftPlanted=left.Stance||low>.12f;rightPlanted=right.Stance||low>.12f;
                // Correct only visual support against the real flat floor, every grounded frame.
                // No damped offset lag. Choose the active stance foot; if the swing foot would
                // cross the floor during transitions it participates too. No physical capsule edits.
                float ly=Lowest(leftAnkle),ry=Lowest(rightAnkle);
                float support=Mathf.Min(leftPlanted?ly:float.PositiveInfinity,rightPlanted?ry:float.PositiveInfinity);
                support=Mathf.Min(support,Mathf.Min(ly,ry)<.001f?Mathf.Min(ly,ry):float.PositiveInfinity);
                if(float.IsInfinity(support))support=Mathf.Min(ly,ry);
                transform.localPosition+=Vector3.up*Mathf.Clamp(.005f-support,-.18f,.18f);
            }else{
                leftPlanted=rightPlanted=false;
                PoseAirLeg(leftHip,leftKnee,leftAnkle,-19,43,-66,54,14);
                PoseAirLeg(rightHip,rightKnee,rightAnkle,29,60,-42,40,-8);
            }
        }
    }
}
