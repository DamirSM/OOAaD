using SpaceBattle.Lib.Interfaces;

namespace SpaceBattle.Lib.Command;

internal static class BattleComposition
{
    public static void Register(List<Action<Battle>> beforeTick, List<Exception> errors, Func<bool> battleOver)
    {
        AdapterRegistration.Register();
        new RegisterIoCDependencyMoveCommand().Execute();
        new RegisterIoCDependencyRotateCommand().Execute();
        new RegisterIoCDependencyFireCommand().Execute();
        new RegisterIoCDependencyMacroMoveRotate().Execute();
        new RegisterIoCDependencyMacroCommand().Execute();
        new RegisterDependencyCommandInjectableCommand().Execute();
        new RegisterIoCDependencyActionsStart().Execute();
        new RegisterIoCDependencyActionsStop().Execute();
        new RegisterIoCDependencySendCommand().Execute();
        new RegisterIoCDependencyGameRegistry().Execute();
        var objects = Ioc.Resolve<Dictionary<Guid, IDictionary<string, object>>>("Game.Registry");

        var queue = new Queue<ICommand>();
        Ioc.Register("Game.Queue.Count", _ => (Func<int>)(() => queue.Count));
        Ioc.Register("Game.Queue.Take", _ => queue.Dequeue());
        Ioc.Register("Game.Receiver", args => new ObjectReceiver((Guid)args[0], queue, objects));
        Ioc.Register("Command.Time", _ => TimeSpan.MaxValue);
        Ioc.Register("ExceptionHandler", args => new DelegateCommand(() => errors.Add((Exception)args[0])));
        Ioc.Register("Specs.Move", _ => new[] { "Commands.Move" });
        Ioc.Register("Specs.Rotate", _ => new[] { "Commands.Rotate" });
        var actionKeys = new Dictionary<string, string> { ["Move"] = "Macro.Move", ["Rotate"] = "Macro.Rotate" };
        Ioc.Register("Battle.ActionKeys", _ => actionKeys);
        var shapes = PrepareCollisionDataCommand.DefaultShapes();
        Ioc.Register("Collision.Shapes", _ => shapes);
        Ioc.Register("Collision.Shape", args => shapes[(string)args[0]]);
        InitCollisionSystemCommand.RegisterHandlers(battleOver);
        Ioc.Register("Battle.BeforeTick", _ => beforeTick);
    }

    private sealed class ObjectReceiver(Guid id, Queue<ICommand> queue,
        Dictionary<Guid, IDictionary<string, object>> objects) : ICommandReceiver
    {
        public void Receive(ICommand command) => queue.Enqueue(new DelegateCommand(() =>
        {
            if (objects.ContainsKey(id)) command.Execute();
        }));
    }
}
