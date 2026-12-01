using UnityEngine;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>Trigger gate across the road (BoxCollider2D). Index is set by CheckpointSystem.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Checkpoint : MonoBehaviour
    {
        public int Index;
        public float bonusSec;
        public CheckpointSystem system;

        void Reset() { GetComponent<BoxCollider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (system == null) return;
            var car = other.GetComponentInParent<CarController2D>();
            if (car != null) system.OnCheckpointHit(this, car);
        }
    }
}
