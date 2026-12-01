using System.Text;
using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>Reports wall hits and car-to-car contacts of the two duel cars to the BossDuel judge.</summary>
    public class DuelSensor : MonoBehaviour
    {
        public static BossDuel Duel;
        public RacerState Racer;
        float wallCool, contactCool;

        void Update() { wallCool -= Time.deltaTime; contactCool -= Time.deltaTime; }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (Duel == null || c.contactCount == 0) return;
            var other = c.collider.GetComponentInParent<CarController2D>();
            if (other != null)
            {
                if (contactCool <= 0f && WorldScale.DisplayKmh(c.relativeVelocity.magnitude * WorldScale.MetersPerUnit) >= 5f) { contactCool = 2.5f; Duel.OnContact(); }
                return;
            }
            if (CarController2D.NormalSpeedKmh(c) >= 15f && wallCool <= 0f) { wallCool = 1f; Duel.OnWall(Racer); }
        }
    }
}
