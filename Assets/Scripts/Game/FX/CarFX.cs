using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.FX
{
    /// <summary>Per-car effects: rear tyre smoke and skid marks while sliding, dust off-road, sparks on wall hits,
    /// brake lights, and the tuning feedback: exhaust backfire, turbo blow-off flash, underbody sparks on kerbs.</summary>
    [RequireComponent(typeof(CarController2D))]
    public class CarFX : MonoBehaviour
    {
        CarController2D car; float smokeT, skidT; Vector2[] lastSkid = new Vector2[2]; bool[] had = new bool[2];
        public bool skids = true, smoke = true;
        public System.Action<float> OnImpact;
        float prevThrottle, popT, scrapeT; int popsLeft; bool wasShifting;
        SpriteRenderer brake;

        void Awake() { car = GetComponent<CarController2D>(); car.Crashed += OnCrash; }
        void OnDestroy() { if (car != null) car.Crashed -= OnCrash; if (brake != null) Destroy(brake.gameObject); }

        /// <summary>Lift-off at high revs: backfire pops (tuned exhaust) and the blow-off flash (tuned intake on a turbo car).</summary>
        void TuningFx(FxAssets fx, float dt, Vector2 fwd, Vector2 side)
        {
            var sp = car.Model.spec; float t = car.Throttle; bool lift = prevThrottle > 0.7f && t < 0.2f; prevThrottle = t;
            bool highRevs = car.Rpm > sp.redlineRpm * 0.55f && car.SpeedMps > 5f;
            bool upshift = car.Model.Shifting && !wasShifting && t > 0.8f; wasShifting = car.Model.Shifting;
            if (sp.backfire > 0f && highRevs && (lift || upshift && sp.backfire > 0.5f) && popsLeft == 0)
                popsLeft = upshift ? 1 : 1 + Mathf.RoundToInt(sp.backfire * 2f * Random.value);
            if (popsLeft > 0 && (popT -= dt) <= 0f)
            {
                popsLeft--; popT = Random.Range(0.06f, 0.12f);
                float sc = 0.75f + 0.35f * sp.backfire;   // the flame starts at the top of its 24 px frame, so the frame centre sits behind the bumper
                Vector2 pipe = car.Body.position - fwd * (0.72f + 0.62f * sc) - side * 0.2f;
                SpritePool.I.Puff(fx.backfire, pipe, 0.14f, car.Body.linearVelocity, sc, 11, 1f, 0f, car.Body.rotation);
                TougeDrift.Audio.Sfx.Backfire(sp.backfire);
            }
            if (sp.blowOff > 0f && lift && car.Model.Boost > 0.5f)
            {
                SpritePool.I.Puff(fx.turboFlash, car.Body.position + fwd * 0.35f, 0.25f, car.Body.linearVelocity, 0.45f + 0.3f * sp.blowOff, 11, 0.9f);
                TougeDrift.Audio.Sfx.BlowOff(sp.blowOff);
            }
            if (car.Scraping && (scrapeT -= dt) <= 0f)
            {
                scrapeT = 0.05f;
                SpritePool.I.Puff(fx.sparks, car.Body.position + side * Random.Range(-0.35f, 0.35f) - fwd * Random.Range(-0.3f, 0.5f), 0.25f,
                    car.Body.linearVelocity * 0.6f + Random.insideUnitCircle * 2f, 0.7f, 11, 1f);
            }
        }

        /// <summary>Brake lights: a glow behind the car while the foot brake is held.</summary>
        void LateUpdate()
        {
            var fx = FxAssets.I; if (fx == null || fx.brakeGlow == null || car.Body == null) return;
            if (brake == null) { var go = new GameObject(name + "_brake"); brake = go.AddComponent<SpriteRenderer>(); brake.sprite = fx.brakeGlow; brake.sortingOrder = 11; go.transform.localScale = new Vector3(0.9f, 0.7f, 1f); }
            bool on = car.Brake > 0.1f && car.SpeedMps > 0.5f && car.Model != null;
            brake.enabled = on; if (!on) return;
            Vector2 p = car.Body.position - car.ForwardDir * 0.85f;
            brake.transform.position = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0f);
            brake.transform.rotation = Quaternion.Euler(0, 0, car.Body.rotation);   // bright edge of the sprite faces the car
            brake.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Clamp01(car.Brake));
        }

        void OnCrash(CarController2D c, Collision2D col)
        {
            var fx = FxAssets.I; float kmh = CarController2D.NormalSpeedKmh(col);
            if (OnImpact != null) OnImpact(kmh);
            if (fx == null || kmh < 12f || col.contactCount == 0) return;
            for (int i = 0; i < Mathf.Min(4, 1 + (int)(kmh / 25f)); i++)
                SpritePool.I.Puff(fx.sparks, col.GetContact(0).point + Random.insideUnitCircle * 0.2f, 0.3f, Random.insideUnitCircle * 4f, 1f, 11, 1f);
        }

        void FixedUpdate()
        {
            var fx = FxAssets.I; if (fx == null || car.Model == null) return;
            float dt = Time.fixedDeltaTime; Vector2 fwd = car.ForwardDir, side = new Vector2(-fwd.y, fwd.x);
            Vector2 rear = car.Body.position - fwd * 0.55f; Vector2[] wheels = { rear + side * 0.3f, rear - side * 0.3f };
            float slip = Mathf.Abs(car.Model.AlphaR) * Mathf.Rad2Deg; bool sliding = slip > 9f && car.SpeedMps > 3f;
            TuningFx(fx, dt, fwd, side);
            bool burnout = car.Throttle > 0.9f && car.SpeedMps < 4f && car.Model.RearSliding;
            var kind = car.Surface.kind;
            if ((sliding || burnout) && kind == SurfaceKind.Road && smoke)
            {
                smokeT -= dt;
                if (smokeT <= 0f) { smokeT = 0.05f; foreach (var w in wheels) SpritePool.I.Puff(fx.smoke, w, 0.7f, -fwd * 0.4f + Random.insideUnitCircle * 0.3f, 0.9f, 9, 0.8f, 0.5f); }
            }
            else if (kind == SurfaceKind.Grass || kind == SurfaceKind.Sand || kind == SurfaceKind.Concrete && sliding)
            {
                smokeT -= dt;
                if (smokeT <= 0f && car.SpeedMps > 4f) { smokeT = 0.08f; SpritePool.I.Puff(fx.dust, rear + Random.insideUnitCircle * 0.3f, 0.6f, -car.Body.linearVelocity * 0.1f, 0.8f, 9, 0.7f, 0.6f); }
            }
            if (skids && (sliding || burnout || (car.Handbrake > 0.5f && car.SpeedMps > 3f)) && kind == SurfaceKind.Road)
            {
                skidT -= dt;
                if (skidT <= 0f)
                {
                    skidT = 0.04f;
                    for (int i = 0; i < 2; i++) { if (!had[i] || (wheels[i] - lastSkid[i]).sqrMagnitude > 0.1f) { SpritePool.I.Decal(fx.skid, wheels[i], car.Body.rotation, 9f, 0.35f); lastSkid[i] = wheels[i]; had[i] = true; } }
                }
            }
            else { had[0] = had[1] = false; }
        }
    }
}
