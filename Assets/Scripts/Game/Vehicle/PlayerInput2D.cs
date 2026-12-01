using UnityEngine;
using TougeDrift.Settings;

namespace TougeDrift.Vehicle
{
    /// <summary>Keyboard / gamepad to ICarInput (smoothing, deadzone, response curve from Settings).</summary>
    public class PlayerInput2D : MonoBehaviour, ICarInput
    {
        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Handbrake { get; private set; }
        public bool ClutchKick { get; private set; }
        public bool ResetHeld { get; private set; }
        public float ResetHoldTime { get; private set; }

        float raw;
        public void ResetHoldTime0() { ResetHoldTime = 0f; }

        void Awake() { PlayerControls.Ensure(); }

        void Update()
        {
            PlayerControls.Ensure();
            var st = SettingsManager.Current;
            float dt = Time.unscaledDeltaTime;
            bool useKb = st.inputScheme != 2, usePad = st.inputScheme != 1;
            float kb = !useKb ? 0f : (PlayerControls.SteerRight.IsPressed() ? 1f : 0f) - (PlayerControls.SteerLeft.IsPressed() ? 1f : 0f);
            float stick = usePad ? PlayerControls.SteerAxis.ReadValue<float>() : 0f;
            float dz = st.steerDeadzone;
            stick = Mathf.Abs(stick) < dz ? 0f : Mathf.Sign(stick) * (Mathf.Abs(stick) - dz) / (1f - dz);
            stick = Mathf.Sign(stick) * Mathf.Pow(Mathf.Abs(stick), 1.4f);
            float target = Mathf.Abs(kb) > 0.01f ? kb : stick;
            float rise = Mathf.Lerp(8f, 2f, st.steerSmoothing), fall = 8f * st.steerReturn;
            float rate = Mathf.Abs(target) > Mathf.Abs(raw) || Mathf.Sign(target) != Mathf.Sign(raw) && Mathf.Abs(target) > 0.01f ? rise : fall;
            raw = Mathf.MoveTowards(raw, target, rate * dt);
            Steer = Mathf.Clamp(raw * st.steerSensitivity, -1f, 1f);
            Throttle = Mathf.Clamp01(PlayerControls.Throttle.ReadValue<float>());
            if (st.autoThrottle) Throttle = Mathf.Max(Throttle, PlayerControls.Brake.ReadValue<float>() > 0.1f ? 0f : 1f);
            Brake = Mathf.Clamp01(PlayerControls.Brake.ReadValue<float>());
            Handbrake = Mathf.Clamp01(PlayerControls.Handbrake.ReadValue<float>());
            ClutchKick = PlayerControls.ClutchKick.IsPressed();
            ResetHeld = PlayerControls.Reset.IsPressed();
            ResetHoldTime = ResetHeld ? ResetHoldTime + dt : 0f;
        }
    }
}
