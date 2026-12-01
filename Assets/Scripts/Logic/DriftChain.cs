using System;

namespace TougeDrift.Core
{
    // Pure logic (no UnityEngine): adopted from docs/03_qa/cases/unit_tests_proposed/QaReference.cs.
    /// <summary>Pending / bank logic with wall penalties (drift_model.md "Pending і банк", "Штрафи").</summary>
    public sealed class DriftChain
    {
        public const float CleanBonus = 0.05f;

        public ComboMultiplier Combo { get; private set; }
        public float Pending { get; private set; }
        public float Bank { get; private set; }

        public DriftChain() { Combo = new ComboMultiplier(); }

        public void AddPending(float points) { if (points > 0f) Pending += points; }

        public const float HitIgnoreBelowKmh = 5f;   // hitIgnoreBelowKmh
        public const float LightHitUpToKmh = 15f;    // lightHit  [5,15)
        public const float WallHitUpToKmh = 50f;     // wallHit   [15,50); heavyHit >= 50

        /// <summary>Wall impact by the wall-normal speed component (km/h), half-open intervals per drift_model.md:
        /// v&lt;5 no penalty | [5,15) M-1 | [15,50) pending -50% and M=1 | v&gt;=50 pending=0 and M=1.</summary>
        public void WallImpact(float normalSpeedKmh)
        {
            if (float.IsNaN(normalSpeedKmh) || normalSpeedKmh < HitIgnoreBelowKmh) return;
            if (normalSpeedKmh < LightHitUpToKmh) { Combo.LightHit(); return; }
            if (normalSpeedKmh < WallHitUpToKmh) { Pending *= 0.5f; Combo.Reset(); return; }
            Pending = 0f; Combo.Reset();
        }

        /// <summary>Reset to track (R): pending lost, bank kept.</summary>
        public void ResetToTrack() { Pending = 0f; Combo.Reset(); }

        /// <summary>Chain finished: pending * (1 + clean bonus) goes to bank; M reset.</summary>
        public void Complete(bool clean)
        {
            Bank += Pending * (1f + (clean ? CleanBonus : 0f));
            Pending = 0f;
            Combo.Reset();
        }
    }
}
