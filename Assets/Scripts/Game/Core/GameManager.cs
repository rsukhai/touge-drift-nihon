using UnityEngine;
using TougeDrift.Data;
using TougeDrift.Settings;

namespace TougeDrift.Core
{
    /// <summary>Persistent singleton: database, save, career and the current selection. Auto-created, so any scene can be played directly.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        internal static void ResetStatics() { Instance = null; }

        public GameDatabase Database { get; private set; }
        public SaveSystem Save { get; private set; }
        public CareerProgress Career { get; private set; }
        public TuningService Tuning { get; private set; }
        public RaceResult LastResult { get; private set; }
        public string SelectedTrackId { get; set; }
        public float DriftAssistLevel { get { return Mathf.Clamp01(SettingsManager.Current.driftAssist) * (UnityEngine.InputSystem.Gamepad.current != null ? 1f : 1.2f); } }

        public string SelectedCarId { get { return Career.Data.selectedCarId; } set { Career.SelectCar(value); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AutoCreate()
        {
            if (Instance == null) new GameObject("GameManager").AddComponent<GameManager>();
        }

        /// <summary>True in a test run (Unity batch -runTests, or set by the PlayMode test fixture): saves and settings go to test files.</summary>
        public static bool IsTestRun
        {
            get
            {
                if (testRun == null) testRun = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-runTests") >= 0;
                return testRun.Value;
            }
            set { testRun = value; }
        }
        static bool? testRun;
        public static string SaveFileName { get { return IsTestRun ? "touge_save_tests.json" : "touge_save.json"; } }

        public static GameManager Ensure()
        {
            if (Instance == null) new GameObject("GameManager").AddComponent<GameManager>();
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Database = GameDatabase.Load();
            if (Database == null)
            {
                Debug.LogError("GameManager: Resources/GameDatabase.asset not found. Run menu TougeDrift > Create All Data Assets.");
                Database = ScriptableObject.CreateInstance<GameDatabase>();
            }
            Save = new SaveSystem(SaveFileName);   // tests: a separate file, the player's career is never reset by them
            Career = new CareerProgress(Database, Save);
            Tuning = new TuningService(Career, Database);
            PlayerControls.Ensure();
            SettingsManager.ApplyQuality();
        }

        public void StartRace(string trackId)
        {
            var track = Database.GetTrack(trackId);
            if (track == null) { Debug.LogError("GameManager: unknown track " + trackId); return; }
            SelectedTrackId = trackId;
            SceneLoader.Load(SceneLoader.Race);
        }

        public void SubmitResult(RaceResult r, TrackDataSO track)
        {
            r.reward = Career.RecordResult(r, track);
            r.repGained = Career.LastRepGained;
            if (Career.LastDebt != DebtOutcome.None)
            {
                var d = Career.Debt; int week = (d.nights - 1) / DebtRules.NightsPerWeek + 1;
                string line = Career.LastDebt == DebtOutcome.Paid
                    ? "Тиждень " + week + "/" + DebtRules.Weeks + ": сплачено ¥" + Career.LastDebtAmount + " Накамурі, лишилось ¥" + DebtRules.Remaining(d)
                    : "Тиждень " + week + "/" + DebtRules.Weeks + ": не вистачило ¥" + Career.LastDebtAmount + " - прострочка " + d.missed + " (Окі нервує)";
                r.detail = string.IsNullOrEmpty(r.detail) ? line : r.detail + "\n" + line;
            }
            if (Career.LastTrophy != null)
            {
                string line = "ТРОФЕЙ: фарба «" + CosmeticData.NameOf(Career.LastTrophy) + "» для всіх авто (+" + CareerProgress.SpiritTrophyRep + " REP)";
                r.detail = string.IsNullOrEmpty(r.detail) ? line : r.detail + "\n" + line;
            }
            LastResult = r;
            if (r.rivalBeaten && track != null && !string.IsNullOrEmpty(track.duelRivalId))
            {
                string id = track.duelRivalId; int us = id.LastIndexOf('_');
                Career.SetFlag((us >= 0 ? id.Substring(us + 1) : id) + "_defeated");
            }
        }

        public string NextRaceId(string trackId)
        {
            var t = Database.GetTrack(trackId);
            if (t == null || string.IsNullOrEmpty(t.unlocksRaceId)) return null;
            return Career.CanEnterRace(Database.GetTrack(t.unlocksRaceId)) ? t.unlocksRaceId : null;
        }

        public void ResetSaveForTests() { Career.Reset(); }
    }
}
