namespace SpaceBattle.Lib.Command;

public class SnapshotPositionsCommand : ICommand
{
    public void Execute()
    {
        var registry = Ioc.Resolve<Dictionary<Guid, IDictionary<string, object>>>("Game.Registry");
        var snapshot = Ioc.Resolve<Dictionary<Guid, Vector>>("Collision.Snapshot");
        snapshot.Clear();
        foreach (var kv in registry)
        {
            if (kv.Value.ContainsKey("Position"))
            {
                snapshot[kv.Key] = new Vector(((Vector)kv.Value["Position"]).Coordinates);
            }
        }
    }
}
