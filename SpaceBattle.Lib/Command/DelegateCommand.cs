namespace SpaceBattle.Lib.Command;

internal sealed class DelegateCommand(Action execute) : ICommand
{
    public void Execute() => execute();
}
