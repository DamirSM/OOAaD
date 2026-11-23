namespace SpaceBattle.Lib;

public class RegisterIoCDependencyMoveCommand : ICommand
{
    public void Execute()
    {
        Ioc.Register("Motion.Translate", args => new MoveCommand(
            Ioc.Resolve<IMovingObject>("Adapters.IMovingObject", args[0])));
        Ioc.Register("Commands.Move", args => Ioc.Resolve<ICommand>("Motion.Translate", args));
    }
}
