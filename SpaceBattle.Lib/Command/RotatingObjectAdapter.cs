namespace SpaceBattle.Lib.Command;

public sealed class RotatingObjectAdapter(IDictionary<string, object> data) : IRotatingObject
{
    public Angle? Angle
    {
        get => (Angle?)data["Angle"];
        set => data["Angle"] = value ?? throw new ArgumentNullException(nameof(value));
    }
    public Angle? AngularVelocity => (Angle?)data["AngularVelocity"];
}
