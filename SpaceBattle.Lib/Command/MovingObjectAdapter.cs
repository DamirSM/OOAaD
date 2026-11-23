namespace SpaceBattle.Lib.Command;

public class MovingObjectAdapter : IMovingObject
{
    private readonly IDictionary<string, object> _data;
    private readonly Func<IDictionary<string, object>, Vector> _velocity;

    public MovingObjectAdapter(IDictionary<string, object> data)
        : this(data, item => (Vector)item["Velocity"]) { }

    public MovingObjectAdapter(IDictionary<string, object> data, Func<IDictionary<string, object>, Vector> velocity)
    {
        _data = data;
        _velocity = velocity;
    }

    public Vector Position
    {
        get => (Vector)_data["Position"];
        set => _data["Position"] = value;
    }

    public Vector Velocity => _velocity(_data);
}
