namespace NeonExpress {
    public sealed class SwipeTracker {
        public int Finger{get;private set;}=-1;
        float startX,startY;bool used;
        public void Reset(){Finger=-1;used=false;}
        public void Begin(int finger,float x,float y){if(Finger>=0)return;Finger=finger;startX=x;startY=y;used=false;}
        public Gesture Poll(int finger,float x,float y,float threshold,bool ended,bool canceled){
            if(finger!=Finger||Finger<0)return Gesture.None;
            Gesture command=Gesture.None;
            if(!used&&!canceled){
                command=RunnerLogic.Swipe(x-startX,y-startY,threshold);
                if(command!=Gesture.None)used=true;
            }
            if(ended||canceled)Reset();return command;
        }
    }
}
