using System;
namespace NeonExpress {
    // Measured frame intervals from the monotonic realtime clock, not simulation dt.
    public sealed class FrameDiagnostics {
        const int Capacity=512;
        public static bool CanSample(bool enabled,bool hasFocus,bool appPaused,bool ignoreFocus=false)
            =>enabled&&!appPaused&&(hasFocus||ignoreFocus);
        readonly double[] ring=new double[Capacity],sorted=new double[Capacity];
        int start,count; double total,last=double.NaN,refresh;
        public int SampleCount=>count;
        public int Width{get;private set;}
        public int Height{get;private set;}
        public bool Ultra{get;private set;}
        public int TargetFps{get;private set;}
        public double PanelHz{get;private set;}
        public void SetPanelHz(double hz){PanelHz=NormalizePanelHz(hz);}
        public static double NormalizePanelHz(double hz)=>hz>0&&!double.IsInfinity(hz)&&!double.IsNaN(hz)?hz:0;
        public bool HasReading{get;private set;}
        public double Fps{get;private set;}
        public double P95Milliseconds{get;private set;}
        public int Revision{get;private set;}
        void Clear(){
            start=count=0;total=refresh=0;last=double.NaN;PanelHz=0;HasReading=false;Fps=P95Milliseconds=0;Revision++;
        }
        public void Observe(bool running,double realtime,int width,int height,bool ultra,int target=60){
            if(!running||width<=0||height<=0||double.IsNaN(realtime)||double.IsInfinity(realtime)){
                if(!double.IsNaN(last)||count!=0)Clear();return;
            }
            if(Width!=width||Height!=height||Ultra!=ultra||TargetFps!=target){Clear();Width=width;Height=height;Ultra=ultra;TargetFps=target;}
            if(double.IsNaN(last)){last=realtime;return;}
            double dt=realtime-last;
            if(dt<=0){Clear();last=realtime;return;}
            last=realtime;
            if(count==Capacity)RemoveFirst();
            ring[(start+count)%Capacity]=dt;count++;total+=dt;refresh+=dt;
            // Keep the entire old interval crossing the 2s window edge, even a long stall.
            while(count>1&&total-ring[start]>=2)RemoveFirst();
            if(refresh>=.5){
                refresh=0;HasReading=count>0&&total>=.9;
                if(HasReading){
                    for(int i=0;i<count;i++)sorted[i]=ring[(start+i)%Capacity];
                    Array.Sort(sorted,0,count);
                    Fps=count/total;
                    P95Milliseconds=1000*sorted[Math.Max(0,(int)Math.Ceiling(count*.95)-1)];
                }else{Fps=P95Milliseconds=0;}
                Revision++;
            }
        }
        void RemoveFirst(){total-=ring[start];start=(start+1)%Capacity;count--;}
    }
}
