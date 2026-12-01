using System;
using System.Collections.Generic;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Vehicle;

namespace TougeDrift.Drift
{
    /// <summary>
    /// Runtime wrapper around the pure scoring logic (TougeDrift.Core.DriftMath / DriftChain /
    /// ComboMultiplier). A chain stays open for chainGraceSec after a drift ends; a new drift within
    /// linkWindowSec of the previous one is a link (+1.0 M). Closing the chain banks pending (+5% if clean).
    /// Wall impacts use the speed component along the contact normal (half-open intervals, see DriftChain).
    /// </summary>
    public class DriftScoreSystem : MonoBehaviour
    {
        public DriftDetector detector;
        public float chainGraceSec = 2f;
        public float linkWindowSec = 1.5f;
        public float handicap = 1f;                    // CarDataSO.scoreHandicap
        public bool zonesOnly;

        readonly DriftChain chain = new DriftChain();
        /// <summary>Zone multiplier set by the race session from the track position (1 = outside any zone).</summary>
        public float zoneMul = 1f;
        /// <summary>Event rule multiplier set each frame by the race session (PacerRival: x1.2 next to Kenji, Aiko's round rules); 1 = none. Unlike zoneMul it may go below 1.</summary>
        public float ruleMul = 1f;
        float idleTime;
        bool clean = true;

        public float TotalScore => chain.Bank;
        public float PendingScore => chain.Pending;
        public float Multiplier => chain.Combo.Value;
        public float MaxMultiplier { get; private set; } = 1f;
        public int ComboCount { get; private set; }   // drifts in the current chain
        public int LinkCount { get; private set; }
        public int MaxCombo { get; private set; }
        public bool ChainActive { get; private set; }
        public float FinalScore => chain.Bank + chain.Pending;

        public event Action<float> ChainBanked;
        public event Action ChainLost;

        void Awake() { if (detector == null) detector = GetComponent<DriftDetector>(); }

        void OnEnable()
        {
            if (detector == null) return;
            detector.DriftStarted += OnStarted;
            detector.DriftTick += OnTick;
            detector.DriftEnded += OnEnded;
        }

        void OnDisable()
        {
            if (detector == null) return;
            detector.DriftStarted -= OnStarted;
            detector.DriftTick -= OnTick;
            detector.DriftEnded -= OnEnded;
        }

        float ZoneMultiplier() { return Mathf.Max(1f, zoneMul); }

        void OnStarted()
        {
            if (ChainActive && idleTime <= linkWindowSec) { chain.Combo.Link(); LinkCount++; }
            ComboCount++;
            MaxCombo = Mathf.Max(MaxCombo, ComboCount);
            ChainActive = true;
            idleTime = 0f;
        }

        void OnTick(DriftSample s)
        {
            if (zonesOnly && zoneMul <= 1f) return;
            chain.Combo.AddDriftTime(s.dt);
            MaxMultiplier = Mathf.Max(MaxMultiplier, chain.Combo.Value);
            chain.AddPending(DriftMath.PointsPerSecond(s.angle, s.speedKmh, ZoneMultiplier(), handicap, chain.Combo.Value) * Mathf.Max(0f, ruleMul) * s.dt);
        }

        void OnEnded(DriftSummary s)
        {
            idleTime = 0f;
            if (s.spinout) Lose();
        }

        void Update()
        {
            if (!ChainActive || detector.IsDrifting) return;
            idleTime += Time.deltaTime;
            if (idleTime >= chainGraceSec) Bank();
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (!ChainActive || c.contactCount == 0) return;
            float normalKmh = CarController2D.NormalSpeedKmh(c);
            if (normalKmh >= DriftChain.HitIgnoreBelowKmh) clean = false;
            float before = chain.Pending;
            chain.WallImpact(normalKmh);
            if (before > 0f && chain.Pending <= 0f) ChainLost?.Invoke();
            if (normalKmh >= DriftChain.LightHitUpToKmh) LinkCount = 0;
        }

        /// <summary>Bank pending points now (chain end, round end, race end).</summary>
        public void Bank()
        {
            float pending = chain.Pending;
            chain.Complete(clean);
            if (pending > 0f) ChainBanked?.Invoke(pending);
            ResetState();
        }

        /// <summary>Spin-out or reset to track: pending is lost, bank is kept.</summary>
        public void Lose()
        {
            if (chain.Pending > 0f) ChainLost?.Invoke();
            chain.ResetToTrack();
            ResetState();
        }

        void ResetState()
        {
            ComboCount = 0; LinkCount = 0;
            ChainActive = false; clean = true; idleTime = 0f;
        }
    }
}
