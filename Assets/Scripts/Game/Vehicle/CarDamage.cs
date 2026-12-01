using UnityEngine;
using TougeDrift.Core;
using TougeDrift.FX;
using TougeDrift.Tracks;

namespace TougeDrift.Vehicle
{
    /// <summary>
    /// Damage of one car in a race (DamageRules): impacts by zone -> handling penalties on the VehicleModel, damaged sprite frames,
    /// smoke from a hurt engine, debris on heavy hits. Every spawned car has one; only the player's state is loaded from / kept in the save.
    /// </summary>
    [RequireComponent(typeof(CarController2D))]
    public class CarDamage : MonoBehaviour
    {
        /// <summary>The live state. For the player it is the saved object itself (TuningService.DamageOf), so the save follows every hit.</summary>
        public DamageState State { get; private set; } = new DamageState();
        public float Strength { get; set; }
        /// <summary>zone, damage added, impact km/h (score units).</summary>
        public event System.Action<DamageZone, float, float> Damaged;

        CarController2D car; CarVisual vis; Texture2D skin;
        readonly int[] stages = new int[4]; readonly float[] cool = new float[4];
        float smokeT;

        void Awake()
        {
            car = GetComponent<CarController2D>(); vis = GetComponent<CarVisual>();
            car.Crashed += OnCrash;
            Strength = DamageRules.Strength(TougeDrift.Settings.SettingsManager.Current.damageMode);
        }

        void OnDestroy() { if (car != null) car.Crashed -= OnCrash; if (skin != null) Destroy(skin); }

        /// <summary>Uses a saved state (the same object keeps being updated) and shows its effects and looks.</summary>
        public void Load(DamageState saved)
        {
            State = saved ?? new DamageState();
            Apply(); RefreshSkin(true);
        }

        void OnCrash(CarController2D c, Collision2D col)
        {
            if (col.contactCount == 0 || col.collider.GetComponentInParent<TrackCone2D>() != null) return;
            float kmh = CarController2D.NormalSpeedKmh(col);
            Vector2 local = transform.InverseTransformPoint(col.GetContact(0).point);
            var size = GetComponent<BoxCollider2D>() != null ? GetComponent<BoxCollider2D>().size * 0.5f : new Vector2(0.4f, 0.75f);
            float x01 = Mathf.Clamp(local.x / size.x, -1f, 1f), y01 = Mathf.Clamp(local.y / size.y, -1f, 1f);
            Hit(DamageRules.ZoneOf(x01, y01), x01, kmh, col.GetContact(0).point);
        }

        /// <summary>One impact (also used by tests). Returns the damage added.</summary>
        public float Hit(DamageZone zone, float x01, float kmh, Vector2 point)
        {
            int z = (int)zone;
            if (cool[z] > 0f) return 0f;
            float a = DamageRules.Hit(State, zone, x01, kmh);
            if (a <= 0f) return 0f;
            cool[z] = 0.2f;
            Apply(); RefreshSkin(false);
            var fx = FxAssets.I;
            if (fx != null && DamageRules.IsHeavy(kmh))
                for (int i = 0; i < 4; i++) SpritePool.I.Puff(fx.dust, point + Random.insideUnitCircle * 0.3f, 0.5f, Random.insideUnitCircle * 3f + car.Body.linearVelocity * 0.3f, 0.6f, 11, 0.9f);
            if (Damaged != null) Damaged(zone, a, kmh);
            return a;
        }

        void Apply() { if (car.Model != null) car.Model.damage = DamageRules.Effects(State, Strength); }

        void RefreshSkin(bool force)
        {
            if (vis == null || !vis.HasArt) return;
            bool changed = force;
            for (int z = 0; z < 4; z++) { int s = DamageRules.Stage(State[(DamageZone)z]); if (s != stages[z]) { stages[z] = s; changed = true; } }
            if (!changed) return;
            if (State.IsClean) { vis.SetFrames(vis.BaseFrames); return; }
            var frames = DamageSkin.Bake(vis.BaseFrames, State, ref skin);
            if (frames != null) vis.SetFrames(frames);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int z = 0; z < 4; z++) cool[z] -= dt;
            if (State.engine < 0.4f || car.Body == null) return;
            var fx = FxAssets.I; if (fx == null) return;
            smokeT -= dt;
            if (smokeT > 0f) return;
            smokeT = Mathf.Lerp(0.3f, 0.08f, (State.engine - 0.4f) / 0.6f);
            Vector2 hood = car.Body.position + car.ForwardDir * 0.45f;
            SpritePool.I.Puff(fx.smoke, hood + Random.insideUnitCircle * 0.12f, 0.9f, car.Body.linearVelocity * 0.5f + Random.insideUnitCircle * 0.4f,
                0.45f + 0.4f * State.engine, 12, 0.35f + 0.35f * State.engine, 0.6f);
        }
    }
}
