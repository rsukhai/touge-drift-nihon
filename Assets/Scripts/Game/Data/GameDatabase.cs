using System.Collections.Generic;
using UnityEngine;

namespace TougeDrift.Data
{
    /// <summary>Single registry of all data assets; lives at Resources/GameDatabase.asset.</summary>
    [CreateAssetMenu(menuName = "TougeDrift/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public const string ResourceName = "GameDatabase";

        public List<CarDataSO> cars = new List<CarDataSO>();
        public List<TrackDataSO> tracks = new List<TrackDataSO>();
        public List<RivalDataSO> rivals = new List<RivalDataSO>();
        public List<TuningPartSO> parts = new List<TuningPartSO>();

        public static GameDatabase Load() => Resources.Load<GameDatabase>(ResourceName);

        public CarDataSO GetCar(string id) => cars.Find(c => c != null && c.id == id);
        public TrackDataSO GetTrack(string id) => tracks.Find(t => t != null && t.id == id);
        public TuningPartSO GetPart(string id) => parts.Find(p => p != null && p.id == id);
        public RivalDataSO GetRival(string id) => rivals.Find(r => r != null && r.id == id);
    }
}
