namespace SpaceBattle.Lib;

public static class Ioc
{
    static Ioc() => new App.Scopes.InitCommand().Execute();

    public static T Resolve<T>(string key, params object[] args)
    {
        var value = App.Ioc.Resolve<object>(key, args);
        if (typeof(T) == typeof(ICommand) && value is App.ICommand native)
            return (T)(object)new NativeCommand(native);
        return (T)value;
    }

    public static void Register(string key, Func<object[], object> factory) =>
        Resolve<ICommand>("IoC.Register", key, factory).Execute();

    public static object CurrentScope => Resolve<object>("IoC.Scope.Current");
    public static object CreateScope() => Resolve<object>("IoC.Scope.Create", CurrentScope);
    public static IDisposable Enter(object scope) => new ScopeLease(scope);

    private sealed class NativeCommand(App.ICommand command) : ICommand
    {
        public void Execute() => command.Execute();
    }

    private sealed class ScopeLease : IDisposable
    {
        private readonly object _previous = CurrentScope;
        public ScopeLease(object scope) => Set(scope);
        public void Dispose() => Set(_previous);
        private static void Set(object scope) =>
            App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
    }
}
