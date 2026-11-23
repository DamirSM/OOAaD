namespace SpaceBattle.Lib.Command;

public class RegisterIoCDependencyFireCommand : ICommand
{
    public void Execute()
    {
        Ioc.Register("Fire.Launch", args => new FireCommand((IDictionary<string, object>)args[0]));
        Ioc.Register("Commands.Fire", args => Ioc.Resolve<ICommand>("Fire.Launch", args));
        Ioc.Register("Fire.Velocity", args =>
        {
            double radians = (Angle)args[0];
            return new Vector((int)Math.Round(Math.Cos(radians)), (int)Math.Round(Math.Sin(radians)));
        });
    }
}
