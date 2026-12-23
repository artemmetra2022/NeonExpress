namespace NeonExpress{
    public enum RunPhase { Ready, Running, Paused, Crashed }
    public sealed class RunRules{
        public RunPhase Phase{get;private set;}=RunPhase.Ready;
        public double EndDistance{get;private set;}
        public HazardKind HitKind{get;private set;}
        public bool Begin(){if(Phase!=RunPhase.Ready)return false;Phase=RunPhase.Running;return true;}
        public bool Pause(){if(Phase!=RunPhase.Running)return false;Phase=RunPhase.Paused;return true;}
        public bool Resume(){if(Phase!=RunPhase.Paused)return false;Phase=RunPhase.Running;return true;}
        public bool Crash(HazardKind kind,double distance){
            if(Phase!=RunPhase.Running||kind==HazardKind.None)return false;
            HitKind=kind;EndDistance=System.Math.Max(0,distance);Phase=RunPhase.Crashed;return true;
        }
    }
}
