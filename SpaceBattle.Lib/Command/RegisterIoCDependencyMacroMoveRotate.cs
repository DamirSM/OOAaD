using SpaceBattle.Lib;

public class RegisterIoCDependencyMacroMoveRotate : ICommand
{
    public void Execute()
    {
        Register("Move");
        Register("Rotate");
    }

    private static void Register(string action)
    {
        var strategy = new CreateMacroCommandStrategy($"Specs.{action}");
        Ioc.Resolve<ICommand>("IoC.Register", $"Macro.{action}",
            (Func<object[], object>)strategy.Resolve).Execute();
    }
}
