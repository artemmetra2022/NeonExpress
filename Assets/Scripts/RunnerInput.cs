using UnityEngine;
namespace NeonExpress {
    public sealed class RunnerInput : MonoBehaviour {
        readonly SwipeTracker tracker=new SwipeTracker();
        [SerializeField, Range(.035f,.15f)] float swipeFraction=.065f;
        bool suppressTouches;
        public void Flush(){tracker.Reset();suppressTouches=Input.touchCount>0;}
        void OnDisable(){tracker.Reset();suppressTouches=false;}
        public RunnerInputFrame Sample() {
            RunnerInputFrame frame=default;
            if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))frame.Add(Gesture.Left);
            if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))frame.Add(Gesture.Right);
            if(Input.GetKeyDown(KeyCode.Space))frame.Add(Gesture.Jump);
            if(Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow))frame.Add(Gesture.Slide);
            int count=Input.touchCount;
            if(count==0){tracker.Reset();suppressTouches=false;return frame;}
            if(suppressTouches)return frame;
            if(tracker.Finger<0)for(int i=0;i<count;i++){
                Touch t=Input.GetTouch(i);if(t.phase!=TouchPhase.Began||TransitHud.OwnsPress(t.position))continue;
                tracker.Begin(t.fingerId,t.position.x,t.position.y);break;
            }
            float limit=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)*swipeFraction,24f,112f);
            for(int i=0;i<count;i++){
                Touch t=Input.GetTouch(i);if(t.fingerId!=tracker.Finger)continue;
                frame.Add(tracker.Poll(t.fingerId,t.position.x,t.position.y,limit,t.phase==TouchPhase.Ended,t.phase==TouchPhase.Canceled));
                break;
            }
            return frame;
        }
    }
}
