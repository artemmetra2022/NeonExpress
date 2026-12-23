using System;
using NeonExpress;
static class FrameRatePolicyChecks {
    static int checks;
    static void Check(bool yes,string what){if(!yes)throw new Exception(what);checks++;}
    static void Main(){
        Check(FrameRatePolicy.Default==60,"migration default");
        for(int i=-1000;i<=2000;i++){
            int result=FrameRatePolicy.Normalize(i);
            Check(result==(i==30||i==120?i:60),"invalid saved preference falls back to 60");
        }
        foreach(int i in new[]{30,60,120}){
            int next=FrameRatePolicy.Next(i);
            Check(next!=i && FrameRatePolicy.Next(next)!=i && FrameRatePolicy.Next(FrameRatePolicy.Next(next))==i,"3 options reachable");
        }
        foreach(uint a in new uint[]{0,30,60,72,90,120,144,240,5994,11988,60000,120000,uint.MaxValue})
        foreach(uint b in new uint[]{0,1,100,1000,1001}){
            double h=FrameRatePolicy.Hertz(a,b);
            Check(!double.IsNaN(h)&&!double.IsInfinity(h)&&h>=0,"finite display reading");
            Check(b==0?h==0:Math.Abs(h*b-a)<.00001,"fractional Hz and unknown fallback");
        }
        foreach(int rate in new[]{30,60,120}){
            var measured=new FrameDiagnostics();int width=1260,height=2750;double t=0;
            measured.Observe(true,t,width,height,true,rate);
            // Android may leave a 120 request at a lower rate. Frame metrics are independent of target / panel.
            measured.SetPanelHz(120);int fps=rate==120?45:rate;
            for(int i=1;i<=180;i++){t+=1.0/fps;measured.Observe(true,t,width,height,true,rate);}
            Check(measured.TargetFps==rate&&measured.PanelHz==120,"keep selected target separate from current panel");
            Check(measured.HasReading&&Math.Abs(measured.Fps-fps)<.001,"measured fps not substituted with target");
            Check(Math.Abs(measured.P95Milliseconds-1000.0/fps)<.001,"measured p95 not substituted with panel interval");
        }
        Console.WriteLine("PASS: "+checks+" target-policy, fractional display and independent measured-FPS checks. No mobile benchmark.");
    }
}
