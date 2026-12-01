using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Tracks;

namespace TougeDrift.Vehicle
{
    /// <summary>
    /// Top-down car on a Rigidbody2D. Forces come from the pure VehicleModel (SI units); world units are converted with WorldScale.
    /// Rotation 0 = nose up (+Y), positive rotation = counter-clockwise.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController2D : MonoBehaviour
    {
        public CarDataSO data;
        public ICarInput InputSource;
        public bool inputLocked;
        public ISurfaceQuery surfaces;
        public float assistLevel = 1f, tractionControl, abs, boostMul = 1f;

        public HandlingTuning Tune = HandlingTuning.Realism();
        public VehicleModel Model { get; private set; }
        public Rigidbody2D Body { get; private set; }
        /// <summary>Display speed (km/h on the HUD, used by scoring) = m/s * 3.6 * SpeedDisplayMul.</summary>
        public float SpeedKmh { get { return WorldScale.DisplayKmh(SpeedMps); } }
        public float SpeedMps { get; private set; }
        /// <summary>Speed in the legacy design units (HUD x2) used by drift scoring and the tandem judge thresholds.</summary>
        public float ScoreSpeedKmh { get { return WorldScale.ScoreKmh(SpeedMps); } }
        public float YawRateDeg { get; private set; }
        /// <summary>Signed angle between velocity and nose in degrees (+ = velocity to the left of the nose); 0 when slow or reversing.</summary>
        public float SlipAngleDeg { get; private set; }
        public float Rpm { get; private set; }
        public int Gear { get; private set; }
        public bool RearSliding { get; private set; }
        public bool IsGrounded { get { return true; } }
        public SurfaceInfo Surface { get; private set; } = SurfaceInfo.Default;
        public float SteerAngleDeg { get; private set; }
        public float Throttle { get; private set; }
        public float Handbrake { get; private set; }
        public float Brake { get; private set; }
        /// <summary>Set every frame by the race session while the car runs over a kerb / rumble strip; a lowered car scrapes there.</summary>
        public bool OnKerb;
        /// <summary>True while the underbody scrapes a kerb (ride height below -10 mm); CarFX draws sparks.</summary>
        public bool Scraping { get; private set; }
        public float LongAccel { get; private set; }
        public Vector2 ForwardDir { get { float a = Body.rotation * Mathf.Deg2Rad; return new Vector2(-Mathf.Sin(a), Mathf.Cos(a)); } }
        public event System.Action<CarController2D> ResetRequested;
        public event System.Action<CarController2D, Collision2D> Crashed;

        void Awake() { Body = GetComponent<Rigidbody2D>(); }

        /// <summary>Applies car data (or a tuned spec) and configures the rigidbody. Call after AddComponent / on spawn.</summary>
        public void Initialize(CarDataSO car, VehicleSpec spec = null)
        {
            if (Body == null) Body = GetComponent<Rigidbody2D>();
            data = car;
            var s = spec ?? car.ToSpec();
            Model = new VehicleModel(s) { tune = Tune, assistScale = assistLevel, tractionControl = tractionControl, abs = abs };
            Body.bodyType = RigidbodyType2D.Dynamic;
            Body.gravityScale = 0f; Body.linearDamping = 0f; Body.angularDamping = 0f;
            Body.useAutoMass = false;
            Body.mass = s.massKg;
            Body.inertia = s.massKg * s.wheelbase * s.wheelbase * 0.25f / (WorldScale.MetersPerUnit * WorldScale.MetersPerUnit);
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        public void Teleport(Vector2 pos, float rotationDeg)
        {
            Body.position = pos; Body.rotation = rotationDeg;
            Body.linearVelocity = Vector2.zero; Body.angularVelocity = 0f;
            transform.position = pos; transform.rotation = Quaternion.Euler(0, 0, rotationDeg);
        }

        public void RequestReset() { if (ResetRequested != null) ResetRequested(this); }

        void FixedUpdate()
        {
            if (Model == null) return;
            float dt = Time.fixedDeltaTime;
            float rot = Body.rotation * Mathf.Deg2Rad;
            Vector2 fwd = new Vector2(-Mathf.Sin(rot), Mathf.Cos(rot)), left = new Vector2(-Mathf.Cos(rot), -Mathf.Sin(rot));
            Vector2 v = Body.linearVelocity * WorldScale.MetersPerUnit;
            var st = new BodyState { vx = Vector2.Dot(v, fwd), vy = Vector2.Dot(v, left), w = Body.angularVelocity * Mathf.Deg2Rad };

            Surface = surfaces != null ? surfaces.At(Body.position) : SurfaceInfo.Default;
            Model.gripScale = SurfaceGrip(Surface, Model.spec); Model.assistScale = assistLevel; Model.tractionControl = tractionControl; Model.abs = abs;

            var inp = new VehicleInput();
            if (!inputLocked && InputSource != null)
            {
                inp.steer = -InputSource.Steer; inp.throttle = InputSource.Throttle; inp.brake = InputSource.Brake;
                inp.handbrake = InputSource.Handbrake; inp.clutchKick = InputSource.ClutchKick;
            }
            else { inp.brake = inputLocked ? 1f : 0f; inp.noReverse = true; }
            Throttle = inp.throttle; Handbrake = inp.handbrake; Brake = inp.brake;

            float before = st.vx;
            st = Model.Step(inp, st, dt);
            if (Surface.drag > 0f) { float f = Mathf.Max(0f, 1f - Surface.drag * dt); st.vx *= f; st.vy *= f; }
            float scrape = KerbScrapeDrag(Model.spec, OnKerb); Scraping = scrape > 0f;
            if (Scraping) { float f = Mathf.Max(0f, 1f - scrape * dt); st.vx *= f; st.vy *= f; }
            if (boostMul > 1f) { st.vx += Mathf.Max(0f, inp.throttle) * (boostMul - 1f) * Model.spec.accelMps2 * dt; }
            Vector2 vWorld = fwd * st.vx + left * st.vy;
            var guide = surfaces as IRoadGuide; Vector2 pullDir; float pullDepth;
            if (guide != null && Tune.roadAssist > 0f && SpeedMps > 3f && inp.handbrake < 0.5f && guide.Pull(Body.position, out pullDir, out pullDepth))
                vWorld += pullDir * (pullDepth * Tune.roadAssist * 3.5f * dt);
            Body.linearVelocity = vWorld / WorldScale.MetersPerUnit;
            Body.angularVelocity = st.w * Mathf.Rad2Deg;

            SpeedMps = Mathf.Sqrt(st.vx * st.vx + st.vy * st.vy); YawRateDeg = st.w * Mathf.Rad2Deg;
            SlipAngleDeg = st.vx > 2f ? Model.Beta * Mathf.Rad2Deg : 0f;
            Rpm = Model.Rpm; Gear = Model.Gear; RearSliding = Model.RearSliding; SteerAngleDeg = Model.Delta * Mathf.Rad2Deg;
            LongAccel = (st.vx - before) / Mathf.Max(dt, 1e-4f);
        }

        void OnCollisionEnter2D(Collision2D c) { if (Crashed != null) Crashed(this, c); }

        static bool IsRough(SurfaceKind k) { return k == SurfaceKind.Grass || k == SurfaceKind.Sand || k == SurfaceKind.Snow; }

        /// <summary>Tyre grip multiplier on a surface: stiff suspension (spec.roughGrip &lt; 1) loses a little more grip off the tarmac.</summary>
        public static float SurfaceGrip(SurfaceInfo s, VehicleSpec spec) { return s.grip * (IsRough(s.kind) && spec != null ? spec.roughGrip : 1f); }

        /// <summary>Extra speed-proportional drag (1/s) while a lowered car scrapes a kerb: 0 down to -10 mm, -20 mm = 0.02, -30 mm = 0.04.</summary>
        public static float KerbScrapeDrag(VehicleSpec spec, bool onKerb) { return onKerb && spec != null ? Mathf.Max(0f, -spec.rideHeightMm - 10f) * 0.002f : 0f; }

        /// <summary>Speed (km/h) of the impact along the contact normal.</summary>
        public static float NormalSpeedKmh(Collision2D c)
        {
            if (c.contactCount == 0) return 0f;
            return WorldScale.ScoreKmh(Mathf.Abs(Vector2.Dot(c.relativeVelocity, c.GetContact(0).normal)) * WorldScale.MetersPerUnit);
        }
    }
}
