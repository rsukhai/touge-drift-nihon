using UnityEngine;

namespace TougeDrift.Data
{
    [CreateAssetMenu(menuName = "TougeDrift/Rival Data", fileName = "rival_new")]
    public class RivalDataSO : ScriptableObject
    {
        public string id = "rival_new";
        public string displayName;
        [Tooltip("Car ID from GameDatabase (boss uses a non-playable car).")]
        public string carId;
        public RivalStyle style;
        public bool isBoss;
        [TextArea] public string introLine;

        [Header("AI tuning")]
        [Range(0f, 1f)] public float aggression = 0.5f;   // later braking, higher cornering speed, drifts more
        [Range(0f, 1f)] public float skill = 0.5f;        // less steering noise, higher speed ceiling
        [Tooltip("Max speed boost (fraction) when behind the player.")]
        [Range(0f, 0.3f)] public float rubberBoostMax = 0.08f;
        [Tooltip("Max speed reduction (fraction) when ahead of the player.")]
        [Range(0f, 0.3f)] public float rubberSlowMax = 0.05f;
        [Tooltip("Gap (m) at which rubber-banding reaches its maximum.")]
        public float rubberDistStart = 40f;
        [Range(0.5f, 1.2f)] public float speedScale = 1f;
        [Tooltip("Body colour of this rival's car; alpha 0 = the car's own colour.")]
        public Color paint = new Color(0f, 0f, 0f, 0f);
        public Color PaintFor(CarDataSO car) { return paint.a > 0f ? paint : (car != null ? car.paintColor : Color.white); }

        [Header("Design values not yet used by RivalAI (see BACKLOG)")]
        public float mistakesPerMin;
        [Range(0f, 1f)] public float mistakeSeverity;
        public float reactionTime;
        [Range(0f, 1f)] public float contactTendency;   // >= 0.8: RivalAI2D leans into the player when close (Kaito and his crew)
        public float targetScore;      // score-duel target (race_01/02)
        public float ghostLapSec;      // ghost lap (race_04)
        public float typicalAngleMinDeg, typicalAngleMaxDeg;
    }
}
