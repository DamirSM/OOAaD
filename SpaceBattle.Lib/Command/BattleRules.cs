namespace SpaceBattle.Lib.Command;

/// <summary>Independent registrations installed in the scope of the participating fleets.</summary>
public static class BattleRules
{
    public static Action FuelLimit(int unitsPerMove)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitsPerMove);
        return () => Ioc.Register("Commands.Move", args =>
        {
            var move = Ioc.Resolve<ICommand>("Motion.Translate", args);
            var item = (IDictionary<string, object>)args[0];
            return item.ContainsKey("Fleet") ? Spend(item, "Fuel", unitsPerMove, move) : move;
        });
    }

    public static void AmmunitionLimit() => Ioc.Register("Commands.Fire", args =>
        Spend((IDictionary<string, object>)args[0], "Missiles", 1, Ioc.Resolve<ICommand>("Fire.Launch", args)));

    private static ICommand Spend(IDictionary<string, object> item, string resource, int cost, ICommand action) =>
        new DelegateCommand(() =>
        {
            int available = (int)item[resource];
            if (available < cost) throw new InvalidOperationException($"Insufficient {resource}.");
            action.Execute();
            item[resource] = available - cost;
        });

    public static Action Refuelling(double range)
    {
        if (!double.IsFinite(range) || range < 0) throw new ArgumentOutOfRangeException(nameof(range));
        return () => Ioc.Register("Commands.Refuel", args => new DelegateCommand(() =>
        {
            var donor = (IDictionary<string, object>)args[0];
            var target = Ioc.Resolve<IDictionary<string, object>>("Game.Registry.GetObject", args[1]);
            int amount = (int)args[2];
            if (ReferenceEquals(donor, target) || !Equals(donor["Tanker"], true)
                || !target.TryGetValue("Fleet", out var fleet) || !Equals(donor["Fleet"], fleet))
                throw new InvalidOperationException("Invalid refuelling participants.");

            var a = ((Vector)donor["Position"]).Coordinates;
            var b = ((Vector)target["Position"]).Coordinates;
            double dx = (double)a[0] - b[0], dy = (double)a[1] - b[1];
            if (amount <= 0 || amount > (int)donor["Fuel"] || dx * dx + dy * dy > range * range)
                throw new InvalidOperationException("Refuelling conditions are not satisfied.");
            int balance = checked((int)target["Fuel"] + amount);
            donor["Fuel"] = (int)donor["Fuel"] - amount;
            target["Fuel"] = balance;
        }));
    }

    public static Action Meteors(int period, Vector origin, Vector velocity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(period);
        if (origin.Dimension != 2 || velocity.Dimension != 2) throw new ArgumentException("Expected 2D vectors.");
        var start = new Vector(origin.Coordinates);
        var speed = new Vector(velocity.Coordinates);
        return () =>
        {
            Ioc.Resolve<Dictionary<string, IReadOnlyList<Circle>>>("Collision.Shapes")["Meteor"] =
                new Circle[] { new(new Vector(0, 0), 1.0) };
            Ioc.Resolve<List<Action<Battle>>>("Battle.BeforeTick").Add(battle =>
            {
                if (battle.Tick % period != 0) return;
                var id = battle.AddBody(start, speed, new Dictionary<string, object> { ["Type"] = "Meteor" });
                battle.Start(id, "Move");
            });
        };
    }

    public static void ShipBounce() => Ioc.Register("Collision.Handle", args =>
    {
        var first = (Guid)args[0];
        var second = (Guid)args[1];
        var a = Ioc.Resolve<IDictionary<string, object>>("Game.Registry.GetObject", first);
        var b = Ioc.Resolve<IDictionary<string, object>>("Game.Registry.GetObject", second);
        if (!Equals(a["Type"], "Ship") || !Equals(b["Type"], "Ship"))
            return new DestroyObjectsCommand(first, second);
        return new DelegateCommand(() =>
        {
            var previous = Ioc.Resolve<Dictionary<Guid, Vector>>("Collision.Snapshot");
            a["Position"] = previous[first];
            b["Position"] = previous[second];
            (a["Velocity"], b["Velocity"]) = (b["Velocity"], a["Velocity"]);
        });
    });
}
