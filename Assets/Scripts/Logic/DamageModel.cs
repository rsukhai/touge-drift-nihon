using System;

namespace TougeDrift.Core
{
    public enum DamageZone { Front, Rear, Left, Right }

    /// <summary>Damage of one car, 0 (clean) .. 1 (wrecked) per zone, plus the engine. Saved per car (CarTuningSave.damage).</summary>
    [Serializable]
    public class DamageState
    {
        public float front, rear, left, right, engine;
        public float pull;   // -1..1 steering pull from bent front suspension: + = to the left

        public float this[DamageZone z]
        {
            get { return z == DamageZone.Front ? front : z == DamageZone.Rear ? rear : z == DamageZone.Left ? left : right; }
            set { value = Math.Max(0f, Math.Min(1f, value)); if (z == DamageZone.Front) front = value; else if (z == DamageZone.Rear) rear = value; else if (z == DamageZone.Left) left = value; else right = value; }
        }

        /// <summary>0..1 overall severity: the four zones plus the engine counted twice.</summary>
        public float Severity { get { return (front + rear + left + right + 2f * engine) / 6f; } }
        public bool IsClean { get { return Severity < 1e-4f; } }
        public void Clear() { front = rear = left = right = engine = pull = 0f; }
        public void CopyFrom(DamageState o) { front = o.front; rear = o.rear; left = o.left; right = o.right; engine = o.engine; pull = o.pull; }
    }

    /// <summary>Multipliers the damage puts on the car (all 1 / 0 = no effect). Applied by VehicleModel each step.</summary>
    public struct DamageEffects
    {
        public float steerLockMul, frontGripMul, steerPull, powerMul, driftHoldMul, rearGripMul;
        public static DamageEffects None { get { return new DamageEffects { steerLockMul = 1f, frontGripMul = 1f, powerMul = 1f, driftHoldMul = 1f, rearGripMul = 1f }; } }
    }

    /// <summary>
    /// Arcade damage rules. Impact speed is the speed along the contact normal in drift-score km/h (same units and thresholds as DriftChain:
    /// below 15 = a touch, 15..50 = a wall hit, 50+ = a heavy hit), so scraping a wall in a drift costs little and a head-on hit costs a lot.
    /// Front = steering (lock, front grip, pull) and the engine (power); rear = how well the car holds a slide; sides = looks only.
    /// </summary>
    public static class DamageRules
    {
        public const float TouchKmh = 15f, HeavyKmh = 50f;
        public enum Mode { Visual = 0, Normal = 1, Realistic = 2 }
        public static readonly string[] ModeNames = { "ЛИШЕ ВИГЛЯД", "ЗВИЧАЙНІ", "РЕАЛІСТИЧНІ" };

        /// <summary>How strongly damage changes the handling: Visual 0, Normal 1, Realistic 1.8.</summary>
        public static float Strength(int mode) { return mode <= 0 ? 0f : mode == 1 ? 1f : 1.8f; }
        /// <summary>Visual-only damage is not kept between races and never needs a repair.</summary>
        public static bool Persists(int mode) { return mode > 0; }

        /// <summary>Zone of a contact point in car space normalised to the collider half-size (x right, y forward, both -1..1).</summary>
        public static DamageZone ZoneOf(float x01, float y01)
        {
            if (y01 > 0.6f) return DamageZone.Front;
            if (y01 < -0.6f) return DamageZone.Rear;
            return x01 < 0f ? DamageZone.Left : DamageZone.Right;
        }

        /// <summary>Damage added to a zone by one impact.</summary>
        public static float Amount(float normalKmh)
        {
            if (normalKmh < TouchKmh) return 0f;
            if (normalKmh < HeavyKmh) return 0.03f + 0.09f * (normalKmh - TouchKmh) / (HeavyKmh - TouchKmh);
            return Math.Min(0.4f, 0.12f + 0.28f * (normalKmh - HeavyKmh) / 150f);
        }

        public static bool IsHeavy(float normalKmh) { return normalKmh >= HeavyKmh; }

        /// <summary>Applies one impact; x01 = lateral contact position (-1 left .. +1 right). Returns the damage added to the zone.</summary>
        public static float Hit(DamageState s, DamageZone z, float x01, float normalKmh)
        {
            float a = Amount(normalKmh);
            if (a <= 0f) return 0f;
            float before = s[z]; s[z] = before + a; a = s[z] - before;
            if (z == DamageZone.Front)
            {
                s.engine = Math.Min(1f, s.engine + a * (IsHeavy(normalKmh) ? 0.8f : 0.3f));
                s.pull = Math.Max(-1f, Math.Min(1f, s.pull - 2f * a * Math.Max(-1f, Math.Min(1f, x01))));   // a hit on the left corner bends the car to the left
            }
            return a;
        }

        /// <summary>Handling penalties for a damage state at a mode strength (0 = none).</summary>
        public static DamageEffects Effects(DamageState s, float strength)
        {
            var e = DamageEffects.None;
            if (s == null || strength <= 0f) return e;
            e.steerLockMul = Math.Max(0.6f, 1f - 0.2f * strength * s.front);
            e.frontGripMul = Math.Max(0.8f, 1f - 0.1f * strength * s.front);   // the arcade turn-in caps yaw by front grip, so this is what is felt at speed
            e.steerPull = Math.Max(-0.15f, Math.Min(0.15f, 0.08f * strength * s.pull));
            e.powerMul = Math.Max(0.3f, 1f - 0.35f * strength * s.engine);
            e.driftHoldMul = Math.Max(0.4f, 1f - 0.3f * strength * s.rear);
            e.rearGripMul = Math.Max(0.85f, 1f - 0.06f * strength * s.rear);
            return e;
        }

        /// <summary>Visual stage of a zone: 0 clean, 1 scratched, 2 dented, 3 smashed.</summary>
        public static int Stage(float d) { return d < 0.1f ? 0 : d < 0.35f ? 1 : d < 0.7f ? 2 : 3; }

        /// <summary>Repair at Oki's: up to 25% of the car's tuning base price for a full wreck, rounded to 100 yen, at least 100.</summary>
        public static int RepairCost(DamageState s, int tuningBasePrice)
        {
            if (s == null || s.IsClean) return 0;
            int c = (int)Math.Round(s.Severity * 0.25 * tuningBasePrice / 100.0, MidpointRounding.AwayFromZero) * 100;
            return Math.Max(100, c);
        }
    }
}
