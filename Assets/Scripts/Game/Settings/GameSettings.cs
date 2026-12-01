using System;

namespace TougeDrift.Settings
{
    public enum ControlPreset { Arcade = 0, Drift = 1, Sim = 2 }

    /// <summary>Player settings, stored as JSON in PlayerPrefs. Defaults = the "Drift" preset.</summary>
    [Serializable]
    public class GameSettings
    {
        public int version = 1;
        // steering
        public bool freeTuning;                  // debug: tuning parts and paint cost nothing (default OFF)
        public int inputScheme;                  // 0 keyboard + gamepad, 1 keyboard only, 2 gamepad only
        public bool autoThrottle;                // gas is held automatically (brake still works)
        public float steerSensitivity = 1f;      // 0.5 .. 1.5
        public float steerDeadzone = 0.12f;      // 0 .. 0.35 (gamepad stick)
        public float steerSmoothing = 0.3f;      // 0 (raw) .. 1 (very smooth)
        public float steerReturn = 1f;           // 0.5 .. 2: how fast the wheel centres when released
        // driving aids
        public float driftAssist = 0.7f;         // 0 .. 1
        public bool abs;
        public bool tcs;
        public int difficulty = 1;               // Difficulty: 0 easy, 1 normal, 2 hard (rivals, medal targets, payouts, aids)
        public int damageMode = 1;               // DamageRules.Mode: 0 looks only, 1 normal, 2 realistic
        // gamepad
        public float triggerDeadzone = 0.05f;
        // audio
        public float masterVolume = 1f, engineVolume = 0.8f, sfxVolume = 0.8f, musicVolume = 0.6f;
        // graphics: 0 low, 1 medium, 2 high
        public int quality = 1;
        public int controlPreset = (int)ControlPreset.Drift;
        // Input System binding overrides (JSON from InputActionMap.SaveBindingOverridesAsJson)
        public string bindingsJson = "";

        public void ApplyPreset(ControlPreset p)
        {
            controlPreset = (int)p;
            switch (p)
            {
                case ControlPreset.Arcade:
                    steerSensitivity = 1f; steerDeadzone = 0.12f; steerSmoothing = 0.5f; steerReturn = 1.2f;
                    driftAssist = 1f; abs = true; tcs = true; break;
                case ControlPreset.Sim:
                    steerSensitivity = 0.9f; steerDeadzone = 0.10f; steerSmoothing = 0.15f; steerReturn = 0.8f;
                    driftAssist = 0.2f; abs = true; tcs = false; break;
                default:
                    steerSensitivity = 1f; steerDeadzone = 0.12f; steerSmoothing = 0.3f; steerReturn = 1f;
                    driftAssist = 0.7f; abs = false; tcs = false; break;
            }
        }
    }
}
