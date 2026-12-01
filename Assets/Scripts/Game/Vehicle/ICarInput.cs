namespace TougeDrift.Vehicle
{
    /// <summary>Source of driving commands: Steer -1 (left) .. +1 (right), Throttle/Brake/Handbrake 0..1.</summary>
    public interface ICarInput
    {
        float Steer { get; }
        float Throttle { get; }
        float Brake { get; }
        float Handbrake { get; }
        bool ClutchKick { get; }
    }

    public class ScriptedInput : ICarInput
    {
        public float Steer { get; set; }
        public float Throttle { get; set; }
        public float Brake { get; set; }
        public float Handbrake { get; set; }
        public bool ClutchKick { get; set; }
    }
}
