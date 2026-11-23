using SpaceBattle.Lib;
using SpaceBattle.Lib.Command;

namespace SpaceBattle.Tests;

public class SnapshotPositionsCommandTests : SpaceBattle.Tests.ScopedTest
{
    [Fact]
    public void Execute_SavesPositionsToIoC()
    {
        // Arrange
        var registry = new Dictionary<Guid, IDictionary<string, object>>();
        var objId = Guid.NewGuid();
        var obj = new Dictionary<string, object> { ["Position"] = new Vector(1, 2) };
        registry[objId] = obj;

        Ioc.Resolve<ICommand>("IoC.Register", "Game.Registry", (Func<object[], object>)(_ => registry)).Execute();

        var storage = new Dictionary<Guid, Vector>();
        Ioc.Resolve<ICommand>("IoC.Register", "Collision.Snapshot", (object[] _) => storage).Execute();
        var command = new SnapshotPositionsCommand();

        // Act
        command.Execute();

        // Assert
        var snapshot = Ioc.Resolve<Dictionary<Guid, Vector>>("Collision.Snapshot");
        Assert.NotNull(snapshot);
        Assert.Equal(new Vector(1, 2), snapshot[objId]);
    }

    [Fact]
    public void Execute_ObjectsWithoutPosition_AreIgnored()
    {
        var registry = new Dictionary<Guid, IDictionary<string, object>>();
        var objId = Guid.NewGuid();
        var obj = new Dictionary<string, object> { ["Name"] = "NoPosition" };
        registry[objId] = obj;

        Ioc.Resolve<ICommand>("IoC.Register", "Game.Registry", (Func<object[], object>)(_ => registry)).Execute();

        var storage = new Dictionary<Guid, Vector>();
        Ioc.Resolve<ICommand>("IoC.Register", "Collision.Snapshot", (object[] _) => storage).Execute();
        var command = new SnapshotPositionsCommand();

        command.Execute();

        var snapshot = Ioc.Resolve<Dictionary<Guid, Vector>>("Collision.Snapshot");
        Assert.False(snapshot.ContainsKey(objId));
    }
}
