namespace SpaceBattle.Lib
{
    public class RegisterIoCDependencyRotateCommand : ICommand
    {
        public void Execute()
        {
            Ioc.Resolve<ICommand>("IoC.Register", "Commands.Rotate", (object[] args) =>
                {
                    var rotatingObject = args[0];
                    var rotatable = Ioc.Resolve<IRotatingObject>("Adapters.IRotatingObject", rotatingObject);
                    int direction = args.Length == 1 ? 1 : (int)args[1];
                    if (direction != 1 && direction != -1)
                        throw new ArgumentOutOfRangeException(nameof(direction));
                    return new RotateCommand(rotatable, reverse: direction == -1);
                }
            ).Execute();
        }
    }
}
