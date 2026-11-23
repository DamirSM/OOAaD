using SpaceBattle.Lib;
using SpaceBattle.Lib.Command;

namespace SpaceBattle.Tests;

public class BattleIntegrationTests
{
    private static Guid Ship(Battle battle, string fleet, int x, int dx = 0, int fuel = 0,
        int ammo = 0, bool tanker = false, int turn = 1) =>
        battle.AddShip(fleet, new Vector(x, 0), new Vector(dx, 0), new Angle(0, 8),
            new Angle(turn, 8), fuel, ammo, tanker);

    [Fact]
    public void ScopedMovementStopsAndCanRestartAfterRunningOutOfFuel()
    {
        var limited = new Battle("A", "B", BattleRules.FuelLimit(2));
        var free = new Battle("A", "B");
        var a = Ship(limited, "A", 0, 1, 2);
        var b = Ship(free, "A", 0, 1);
        Ship(limited, "B", 100);
        Ship(free, "B", 100);
        limited.Start(a, "Move");
        free.Start(b, "Move");
        limited.Advance();
        free.Advance();
        Assert.Equal(0, limited.Fuel(a));
        limited.Advance();
        Assert.Single(limited.LastTickErrors);
        Assert.Equal(new Vector(1, 0), limited.Position(a));
        limited.Start(a, "Move");
        limited.Stop(a, "Move");
        limited.Advance();
        Assert.Empty(limited.LastTickErrors);
        free.Advance();
        free.Stop(b, "Move");
        free.Advance();
        Assert.Equal(new Vector(2, 0), free.Position(b));
    }

    [Fact]
    public void RocketFliesAcrossTicksAndOnlyTheLastLossEndsTheBattle()
    {
        var battle = new Battle("A", "B", BattleRules.AmmunitionLimit, BattleRules.FuelLimit(1));
        var gun = Ship(battle, "A", 0, ammo: 2);
        var near = Ship(battle, "B", 6);
        var far = Ship(battle, "B", 14);
        battle.Order(gun, "Fire");
        for (int i = 0; i < 6; i++) battle.Advance();
        Assert.True(battle.Contains(gun));
        Assert.False(battle.Contains(near));
        Assert.True(battle.Contains(far));
        Assert.False(battle.Finished);
        battle.Order(gun, "Fire");
        battle.Order(gun, "Fire");
        battle.Advance();
        Assert.Equal(0, battle.Missiles(gun));
        Assert.Single(battle.LastTickErrors);
        for (int i = 0; i < 16 && !battle.Finished; i++) battle.Advance();
        Assert.Equal("A", battle.Winner);
        Assert.Throws<InvalidOperationException>(battle.Advance);
    }

    [Fact]
    public void TankerTransfersFuelAtomically()
    {
        var battle = new Battle("A", "B", BattleRules.Refuelling(8));
        var tanker = Ship(battle, "A", 0, fuel: 5, tanker: true);
        var ship = Ship(battle, "A", 7);
        var enemy = Ship(battle, "B", 20);
        battle.Order(tanker, "Refuel", ship, 3);
        battle.Order(tanker, "Refuel", ship, 3);
        battle.Order(tanker, "Refuel", enemy, 1);
        battle.Advance();
        Assert.Equal(2, battle.LastTickErrors.Count);
        Assert.Equal(2, battle.Fuel(tanker));
        Assert.Equal(3, battle.Fuel(ship));
        Assert.Equal(0, battle.Fuel(enemy));
    }

    [Fact]
    public void MeteorCrossesStationaryShipOnScheduledTick()
    {
        var battle = new Battle("A", "B", BattleRules.Meteors(2, new Vector(-20, 0), new Vector(40, 0)));
        Ship(battle, "A", 0);
        Ship(battle, "B", 50);
        battle.Advance();
        Assert.False(battle.Finished);
        battle.Advance();
        Assert.Equal("B", battle.Winner);
    }

    [Fact]
    public void RotationAndBounceUseBattleConfiguration()
    {
        var battle = new Battle("A", "B", BattleRules.ShipBounce);
        var a = Ship(battle, "A", 0, 4, turn: -1);
        var b = Ship(battle, "B", 8, -4);
        battle.Order(a, "Rotate");
        battle.Order(b, "Rotate");
        battle.Start(a, "Move");
        battle.Start(b, "Move");
        battle.Advance();
        Assert.Equal(new Angle(7, 8), battle.Heading(a));
        Assert.Equal(new Angle(1, 8), battle.Heading(b));
        battle.Advance();
        Assert.Equal(new Vector(-4, 0), battle.Position(a));
        Assert.Equal(new Vector(12, 0), battle.Position(b));
    }

    [Fact]
    public void SameShipCanRotateInBothDirectionsAndUseComputedVelocity()
    {
        var battle = new Battle("A", "B", () => Ioc.Register("Motion.Velocity", args =>
        {
            var item = (IDictionary<string, object>)args[0];
            double heading = (Angle)item["Angle"];
            return new Vector((int)Math.Round(4 * Math.Cos(heading)), (int)Math.Round(4 * Math.Sin(heading)));
        }));
        var id = Ship(battle, "A", 0, turn: 2);
        Ship(battle, "B", 50);
        battle.Order(id, "Rotate");
        battle.Order(id, "Move");
        battle.Advance();
        Assert.Equal(new Vector(0, 4), battle.Position(id));
        battle.Order(id, "Rotate", -1);
        battle.Order(id, "Move");
        battle.Advance();
        Assert.Equal(new Angle(0, 8), battle.Heading(id));
        Assert.Equal(new Vector(4, 4), battle.Position(id));
    }

    [Fact]
    public void FailedMoveAndFailedLaunchPreserveResourcesAndRemoveUnstartedRocket()
    {
        var battle = new Battle("A", "B", BattleRules.FuelLimit(1), BattleRules.AmmunitionLimit, () =>
        {
            Ioc.Register("Motion.Velocity", _ => new Vector(1, 2, 3));
            Ioc.Register("Actions.Start", _ => throw new InvalidOperationException("Cannot schedule flight"));
        });
        var ship = Ship(battle, "A", 0, fuel: 3, ammo: 1);
        Ship(battle, "B", 50);
        battle.Order(ship, "Move");
        battle.Order(ship, "Fire");
        battle.Advance();
        Assert.Equal(2, battle.LastTickErrors.Count);
        Assert.Equal(3, battle.Fuel(ship));
        Assert.Equal(1, battle.Missiles(ship));
        Assert.Equal(new Vector(0, 0), battle.Position(ship));
        Assert.Equal(2, battle.ObjectIds.Count);
    }

    [Fact]
    public void FastRocketHitsNearestShipEvenWhenFarShipWasAddedFirst()
    {
        var battle = new Battle("A", "B", () => Ioc.Register("Fire.Velocity", _ => new Vector(30, 0)));
        var gun = Ship(battle, "A", 0);
        var far = Ship(battle, "B", 20);
        var near = Ship(battle, "B", 10);
        battle.Order(gun, "Fire");
        battle.Advance();
        battle.Advance();
        Assert.False(battle.Contains(near));
        Assert.True(battle.Contains(far));
        Assert.False(battle.Finished);
    }

    [Fact]
    public void SimultaneousLossOfLastShipsIsADraw()
    {
        var battle = new Battle("A", "B");
        Ship(battle, "A", 0);
        Ship(battle, "B", 1);
        battle.Advance();
        Assert.True(battle.Finished);
        Assert.Null(battle.Winner);
    }

    [Fact]
    public void SetupAndTerminalStatesRejectInvalidCommands()
    {
        Assert.Throws<ArgumentException>(() => new Battle("A", "A"));
        var battle = new Battle("A", "B");
        var ship = Ship(battle, "A", 0);
        Assert.Throws<InvalidOperationException>(battle.Advance);
        Assert.Equal(0, battle.Tick);
        Assert.Throws<InvalidOperationException>(() => Ship(battle, "C", 99));
        Assert.Throws<ArgumentException>(() => battle.AddShip("B", new Vector(8), new Vector(0, 1),
            new Angle(0, 8), new Angle(1, 8)));
        Assert.Throws<ArgumentException>(() => battle.AddShip("B", new Vector(8, 0), new Vector(0),
            new Angle(0, 8), new Angle(1, 8)));
        Assert.Throws<ArgumentException>(() => battle.AddShip("B", new Vector(8, 0), new Vector(0, 0),
            new Angle(0, 8), new Angle(1, 360)));
        Ship(battle, "B", 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => battle.Order(ship, "Rotate", 0));
        battle.Advance();
        Assert.True(battle.Finished);
        Assert.Throws<InvalidOperationException>(() => Ship(battle, "A", 99));
        Assert.Throws<InvalidOperationException>(() => battle.Start(ship, "Move"));
        Assert.Throws<InvalidOperationException>(() => battle.Order(ship, "Fire"));
    }

    [Fact]
    public void TankerRejectsSelfTransferAndOutOfRangeTransfer()
    {
        var battle = new Battle("A", "B", BattleRules.Refuelling(7));
        var donor = Ship(battle, "A", 0, fuel: 10, tanker: true);
        var recipient = Ship(battle, "A", 8);
        Ship(battle, "B", 60);
        battle.Order(donor, "Refuel", donor, 2);
        battle.Order(donor, "Refuel", recipient, 2);
        battle.Order(recipient, "Refuel", donor, 1);
        battle.Advance();
        Assert.Equal(3, battle.LastTickErrors.Count);
        Assert.Equal(10, battle.Fuel(donor));
        Assert.Equal(0, battle.Fuel(recipient));
    }

    [Fact]
    public async Task DifferentBattlesCanAdvanceOnTwoWorkerThreads()
    {
        var free = new Battle("A", "B");
        var limited = new Battle("A", "B", BattleRules.FuelLimit(1));
        var first = Ship(free, "A", 0, 1);
        var second = Ship(limited, "A", 8, 1);
        Ship(free, "B", 80);
        Ship(limited, "B", 80);
        free.Start(first, "Move");
        limited.Start(second, "Move");
        using var barrier = new Barrier(2);
        Task Run(Battle battle) => Task.Factory.StartNew(() =>
        {
            var prior = Ioc.CurrentScope;
            Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5)));
            battle.Advance();
            Assert.Same(prior, Ioc.CurrentScope);
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var jobs = new[] { Run(free), Run(limited) };
        await Task.WhenAll(jobs);
        Assert.Empty(free.LastTickErrors);
        Assert.Single(limited.LastTickErrors);
        Assert.Equal(new Vector(1, 0), free.Position(first));
        Assert.Equal(new Vector(8, 0), limited.Position(second));
    }

    [Fact]
    public void CoordinateOverflowRejectsTheMoveWithoutSpendingFuel()
    {
        var battle = new Battle("A", "B", BattleRules.FuelLimit(1));
        var ship = Ship(battle, "A", int.MaxValue, 1, fuel: 2);
        Ship(battle, "B", 0);
        battle.Order(ship, "Move");
        battle.Advance();
        Assert.IsType<OverflowException>(Assert.Single(battle.LastTickErrors));
        Assert.Equal(2, battle.Fuel(ship));
        Assert.Equal(new Vector(int.MaxValue, 0), battle.Position(ship));
    }

    [Fact]
    public void DifferentAngleScalesRemainIndependent()
    {
        var eighth = new Angle(2, 8);
        var degrees = new Angle(2, 360);
        Assert.NotEqual(eighth, degrees);
        Assert.Equal(Math.PI / 2, (double)eighth, 12);
    }

    [Fact]
    public void RegistrationIsDeferredAndScopesAreInheritedAndRestored()
    {
        using var isolated = Ioc.Enter(Ioc.CreateScope());
        object initial = Ioc.CurrentScope;
        var pending = Ioc.Resolve<ICommand>("IoC.Register", "variant", (object[] _) => (object)1);
        Assert.Throws<Exception>(() => Ioc.Resolve<int>("variant"));
        pending.Execute();
        object a = Ioc.CreateScope();
        object b = Ioc.CreateScope();
        using (Ioc.Enter(a))
        {
            Ioc.Register("variant", _ => 2);
            Assert.Equal(2, Ioc.Resolve<int>("variant"));
            Assert.Throws<InvalidOperationException>(void () =>
            {
                using var nested = Ioc.Enter(b);
                Assert.Equal(1, Ioc.Resolve<int>("variant"));
                throw new InvalidOperationException();
            });
            Assert.Same(a, Ioc.CurrentScope);
        }
        Assert.Same(initial, Ioc.CurrentScope);
        Parallel.Invoke(() => Verify(a, 2), () => Verify(b, 1));
        static void Verify(object scope, int expected)
        {
            var previous = Ioc.CurrentScope;
            using (Ioc.Enter(scope)) Assert.Equal(expected, Ioc.Resolve<int>("variant"));
            Assert.Same(previous, Ioc.CurrentScope);
        }
    }
}
