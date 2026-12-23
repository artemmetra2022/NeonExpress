using System;
using NeonExpress;
public static class GaitVisualChecks {
    static int checks,clamps;static double maxPositionError,maxStanceError,minSwing=1,maxSwing;
    static void Check(bool state,string why){checks++;if(!state)throw new Exception(why);}
    static void Rotate(double y,double z,double deg,out double outY,out double outZ){
        double r=deg*Math.PI/180.0;outY=y*Math.Cos(r)-z*Math.Sin(r);outZ=y*Math.Sin(r)+z*Math.Cos(r);
    }
    static void TestFoot(float cycle,float speed,int side,bool original,bool idle){
        var plan=GaitVisual.Foot(cycle,speed,idle,side);
        const float hip=.84f, player=.021f;
        float drop=idle?-.030f:GaitVisual.PelvisDrop(cycle),rootY=player+drop;
        float targetY=-rootY-GaitVisual.SoleLow(plan.Pitch,original)+.005f+plan.Lift;
        var angles=GaitVisual.Solve(targetY-hip,plan.Z,plan.Pitch);
        if(angles.ReachClamped)clamps++;
        Rotate(GaitVisual.KneeY,GaitVisual.KneeZ,angles.Hip,out double ky,out double kz);
        Rotate(GaitVisual.AnkleY,GaitVisual.AnkleZ,angles.Hip+angles.Knee,out double ay,out double az);
        double solvedY=hip+ky+ay,solvedZ=kz+az;
        maxPositionError=Math.Max(maxPositionError,Math.Sqrt((solvedY-targetY)*(solvedY-targetY)+(solvedZ-plan.Z)*(solvedZ-plan.Z)));
        Check(Math.Abs(solvedY-targetY)<.00015&&Math.Abs(solvedZ-plan.Z)<.00015,"two-bone reach");
        Check(!angles.ReachClamped,"target within physical bone lengths");
        Check(angles.Knee>0&&angles.Knee<140,"knee bend range");
        Check(Math.Abs(angles.Hip+angles.Knee+angles.Ankle-plan.Pitch)<.0001,"independent sole pitch");
        double bottom=rootY+solvedY+GaitVisual.SoleLow(plan.Pitch,original);
        Check(bottom>=.0047,"no foot penetrates deck");
        if(plan.Stance){
            maxStanceError=Math.Max(maxStanceError,Math.Abs(bottom-.005));
            Check(Math.Abs(bottom-.005)<.00015,"stance heel/toe rests on road");
        }else{
            minSwing=Math.Min(minSwing,bottom);maxSwing=Math.Max(maxSwing,bottom);
            Check(bottom<.196,"bounded swing height");
        }
    }
    public static void Main(){
        foreach(bool original in new[]{true,false}){
            TestFoot(.0f,13,-1,original,true);TestFoot(.0f,13,1,original,true);
            foreach(float speed in new[]{8f,13f,18f,24f,30f}){
                for(int phase=0;phase<2400;phase++){
                    float t=phase/2400f;
                    var left=GaitVisual.Foot(t,speed,false,-1);var right=GaitVisual.Foot(t,speed,false,1);
                    Check(left.Stance||right.Stance,"at least one visual contact every running frame");
                    TestFoot(t,speed,-1,original,false);TestFoot(t,speed,1,original,false);
                }
                foreach(float boundary in new[]{0f,.53f}){
                    var before=GaitVisual.Foot(boundary-.000003f,speed,false,-1);
                    var after=GaitVisual.Foot(boundary+.000003f,speed,false,-1);
                    Check(Math.Abs(before.Z-after.Z)<.0001&&Math.Abs(before.Pitch-after.Pitch)<.01&&Math.Abs(before.Lift-after.Lift)<.0001,"continuous toe-off/heel strike");
                }
            }
        }
        Check(clamps==0,"no clamped reach in any tested running phase");
        Console.WriteLine("[PASS] "+checks+" pure gait/footplant assertions, old and adult shoes, 5 speeds, 2400 phases each.");
        Console.WriteLine("Max endpoint error "+(maxPositionError*1000).ToString("F4")+" mm; max support error "+(maxStanceError*1000).ToString("F4")+" mm; swing bottom "+minSwing.ToString("F4")+".."+maxSwing.ToString("F4")+" m.");
        Console.WriteLine("No phone, actual Unity collider, running speed or measured foot-slip claim.");
    }
}
