using SpaceBattle.Lib.Interfaces;

namespace SpaceBattle.Lib.Command;

/// <summary>A single-threaded battle. Install rule registrations when constructing the battle.</summary>
public sealed class Battle
{
    private readonly object _scope;
    private readonly Game _game;
    private readonly string[] _fleets;
    private readonly List<Action<Battle>> _beforeTick = new();
    private readonly List<Exception> _errors = new();
    private readonly Dictionary<Guid, IDictionary<string, object>> _objects;

    public int Tick { get; private set; }
    public bool Finished { get; private set; }
    public string? Winner { get; private set; }
    public IReadOnlyList<Exception> LastTickErrors => _errors.AsReadOnly();

    public Battle(string firstFleet, string secondFleet, params Action[] configureRules)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstFleet);
        ArgumentException.ThrowIfNullOrWhiteSpace(secondFleet);
        if (firstFleet == secondFleet) throw new ArgumentException("Two different fleets are required.");
        _fleets = [firstFleet, secondFleet];

        using var defaults = Ioc.Enter(Ioc.CreateScope());
        BattleComposition.Register(_beforeTick, _errors, () => _fleets.Any(fleet => !HasShips(fleet)));
        _objects = Ioc.Resolve<Dictionary<Guid, IDictionary<string, object>>>("Game.Registry");

        _scope = Ioc.CreateScope();
        _game = new Game(_scope);
        using var active = Ioc.Enter(_scope);
        foreach (var configure in configureRules) configure();
    }

    public Guid AddShip(string fleet, Vector position, Vector velocity, Angle angle, Angle angularVelocity,
        int fuel = 0, int missiles = 0, bool tanker = false)
    {
        if (Tick != 0 || !_fleets.Contains(fleet)) throw new InvalidOperationException("Invalid fleet setup.");
        ArgumentNullException.ThrowIfNull(angle);
        ArgumentNullException.ThrowIfNull(angularVelocity);
        if (angle.Denominator != angularVelocity.Denominator)
            throw new ArgumentException("Heading and angular velocity must use the same scale.");
        ArgumentOutOfRangeException.ThrowIfNegative(fuel);
        ArgumentOutOfRangeException.ThrowIfNegative(missiles);
        return AddBody(position, velocity, new Dictionary<string, object>
        {
            ["Type"] = "Ship", ["Fleet"] = fleet, ["Angle"] = angle, ["AngularVelocity"] = angularVelocity,
            ["Fuel"] = fuel, ["Missiles"] = missiles, ["Tanker"] = tanker
        });
    }

    internal Guid AddBody(Vector position, Vector velocity, IDictionary<string, object> item)
    {
        if (position.Dimension != 2 || velocity.Dimension != 2) throw new ArgumentException("Battle geometry is 2D.");
        using var active = Ioc.Enter(_scope);
        var id = Guid.NewGuid();
        item["Id"] = id;
        item["Position"] = new Vector(position.Coordinates);
        item["Velocity"] = new Vector(velocity.Coordinates);
        item["Receiver"] = Ioc.Resolve<ICommandReceiver>("Game.Receiver", id);
        Ioc.Resolve<ICommand>("Game.Registry.Add", id, item).Execute();
        return id;
    }

    public IReadOnlyCollection<Guid> ObjectIds => _objects.Keys.ToArray();
    public bool Contains(Guid id) => _objects.ContainsKey(id);
    public Vector Position(Guid id) => new(((Vector)_objects[id]["Position"]).Coordinates);
    public int Fuel(Guid id) => (int)_objects[id]["Fuel"];
    public int Missiles(Guid id) => (int)_objects[id]["Missiles"];
    public Angle Heading(Guid id) => (Angle)_objects[id]["Angle"];

    /// <summary>Queue a single order. Its effects and any rejection are observable after Advance.</summary>
    public void Order(Guid id, string command, params object[] arguments)
    {
        if (Finished) throw new InvalidOperationException("The battle has ended.");
        using var active = Ioc.Enter(_scope);
        var item = _objects[id];
        var actions = Ioc.Resolve<IDictionary<string, string>>("Battle.ActionKeys");
        var key = actions.TryGetValue(command, out var configured) ? configured : $"Commands.{command}";
        var order = Ioc.Resolve<ICommand>(key, [item, .. arguments]);
        ((ICommandReceiver)item["Receiver"]).Receive(order);
    }

    public void Start(Guid id, string action) => Run(id, "Actions.Start", action);
    public void Stop(Guid id, string action) => Run(id, "Actions.Stop", action);

    private void Run(Guid id, string key, params object[] arguments)
    {
        if (Finished) throw new InvalidOperationException("The battle has ended.");
        using var active = Ioc.Enter(_scope);
        Ioc.Resolve<ICommand>(key, [_objects[id], .. arguments]).Execute();
    }

    public void Advance()
    {
        if (Finished) throw new InvalidOperationException("The battle has ended.");
        if (Tick == 0 && _fleets.Any(fleet => !HasShips(fleet)))
            throw new InvalidOperationException("Each fleet needs a ship.");
        using var active = Ioc.Enter(_scope);
        Tick++;
        _errors.Clear();
        foreach (var handler in _beforeTick) handler(this);
        Ioc.Resolve<ICommand>("Collision.SnapshotPositions").Execute();
        _game.Execute();
        Ioc.Resolve<ICommand>("Collision.CheckAll").Execute();
        var surviving = _fleets.Where(HasShips).ToArray();
        Finished = surviving.Length < 2;
        Winner = Finished ? surviving.SingleOrDefault() : null;
    }

    private bool HasShips(string fleet) =>
        _objects.Values.Any(item => item.TryGetValue("Fleet", out var owner) && Equals(owner, fleet));

}
