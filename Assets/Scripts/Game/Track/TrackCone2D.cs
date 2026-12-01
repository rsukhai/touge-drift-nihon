using UnityEngine;
using TougeDrift.Vehicle;

namespace TougeDrift.Tracks
{
    /// <summary>Light dynamic cone: the first car hit reports a penalty (race_02 -100 points, race_04 +0.3 s).</summary>
    public class TrackCone2D : MonoBehaviour
    {
        public static System.Action<TrackCone2D, CarController2D> Hit;
        bool hit;
        internal static void ResetStatics() { Hit = null; }

        void OnCollisionEnter2D(Collision2D c)
        {
            var car = c.collider.GetComponentInParent<CarController2D>();
            if (hit || car == null) return;
            hit = true;
            if (Hit != null) Hit(this, car);
        }
    }
}
