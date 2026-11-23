using SpaceBattle.Lib;

namespace SpaceBattle.Tests;

public abstract class ScopedTest : IDisposable
{
    private readonly IDisposable _scope = Ioc.Enter(Ioc.CreateScope());
    public void Dispose() => _scope.Dispose();
}
