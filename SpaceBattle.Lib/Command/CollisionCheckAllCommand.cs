namespace SpaceBattle.Lib.Command;

public class CollisionCheckAllCommand(Func<bool>? battleOver = null) : ICommand
{
    public void Execute()
    {
        var registry = Ioc.Resolve<Dictionary<Guid, IDictionary<string, object>>>("Game.Registry");
        var snapshot = Ioc.Resolve<Dictionary<Guid, Vector>>("Collision.Snapshot");
        var bodies = registry.Where(entry => entry.Value.ContainsKey("Position")).Select(entry =>
        {
            var item = entry.Value;
            var position = (Vector)item["Position"];
            var shape = Ioc.Resolve<IReadOnlyList<Circle>>("Collision.Shape", item["Type"]);
            var start = snapshot.GetValueOrDefault(entry.Key, position);
            double extent = shape.Select(c => Math.Abs((double)c.Center.Coordinates[0]) + c.Radius).DefaultIfEmpty().Max();
            double left = Math.Min(start.Coordinates[0], position.Coordinates[0]) - extent;
            double right = Math.Max(start.Coordinates[0], position.Coordinates[0]) + extent;
            return (entry.Key, Item: item, Start: start, End: position, Shape: shape, Left: left, Right: right);
        }).OrderBy(body => body.Left).ToArray();

        var contacts = new List<(double Time, int A, int B)>();
        for (int i = 0; i < bodies.Length; i++)
        {
            var a = bodies[i];
            for (int j = i + 1; j < bodies.Length && bodies[j].Left <= a.Right; j++)
            {
                var b = bodies[j];
                if (IsOwner(a.Item, b.Item) || IsOwner(b.Item, a.Item)) continue;
                var time = CollisionDetector.FirstContact(a.Start, a.End, a.Shape, b.Start, b.End, b.Shape);
                if (time.HasValue) contacts.Add((time.Value, i, j));
            }
        }

        foreach (var group in contacts.OrderBy(c => c.Time).GroupBy(c => c.Time))
        {
            foreach (var contact in group)
            {
                var a = bodies[contact.A];
                var b = bodies[contact.B];
                if (registry.ContainsKey(a.Key) && registry.ContainsKey(b.Key)
                    && Equals(a.End, a.Item["Position"]) && Equals(b.End, b.Item["Position"]))
                    Ioc.Resolve<ICommand>("Collision.Handle", a.Key, b.Key).Execute();
            }
            if (battleOver?.Invoke() == true) break;
        }
    }

    internal static bool IsOwner(IDictionary<string, object> projectile, IDictionary<string, object> other) =>
        projectile.TryGetValue("OwnerId", out var owner) && other.TryGetValue("Id", out var id) && Equals(owner, id);
}
