using SpaceBattle.Lib.Interfaces;

namespace SpaceBattle.Lib.Command;

public class FireCommand : ICommand
{
    private readonly IDictionary<string, object> _ship;

    public FireCommand(IDictionary<string, object> ship)
    {
        _ship = ship;
    }

    public void Execute()
    {
        var movingShip = Ioc.Resolve<IMovingObject>("Adapters.IMovingObject", _ship);
        var shipPos = movingShip.Position;

        var rotatingShip = Ioc.Resolve<IRotatingObject>("Adapters.IRotatingObject", _ship);
        var angle = rotatingShip.Angle
            ?? throw new InvalidOperationException("Ship angle is null");

        var velocity = Ioc.Resolve<Vector>("Fire.Velocity", angle, _ship);

        var torpedoId = Guid.NewGuid();
        var torpedo = new Dictionary<string, object>
        {
            ["Position"] = shipPos,
            ["Velocity"] = velocity,
            ["Id"] = torpedoId,
            ["Type"] = "Torpedo",
            ["Receiver"] = Ioc.Resolve<ICommandReceiver>("Game.Receiver", torpedoId)
        };

        if (_ship.TryGetValue("Id", out var ownerId))
            torpedo["OwnerId"] = ownerId;
        Ioc.Resolve<ICommand>("Game.Registry.Add", torpedoId, torpedo).Execute();

        try
        {
            Ioc.Resolve<ICommand>("Actions.Start", torpedo, "Move").Execute();
        }
        catch
        {
            Ioc.Resolve<ICommand>("Game.Registry.Delete", torpedoId).Execute();
            throw;
        }
    }
}
