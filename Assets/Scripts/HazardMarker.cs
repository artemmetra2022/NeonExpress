using UnityEngine;
namespace NeonExpress {
    // Lives on the same transform as the solid collision box and visible module.
    public sealed class HazardMarker : MonoBehaviour {
        public HazardKind Kind { get; private set; }
        public int Row { get; private set; }
        public int Lane { get; private set; }
        public void Set(HazardKind kind,int row,int lane){
            Kind=kind; Row=row; Lane=lane;
        }
    }
}
