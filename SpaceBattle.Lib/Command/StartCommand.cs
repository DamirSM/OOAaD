using SpaceBattle.Lib.Interfaces;

namespace SpaceBattle.Lib.Command;

public class StartCommand : ICommand
{
    private readonly IDictionary<string, object> _gameObject;
    private readonly string _cmdType;
    private readonly ICommandReceiver _receiver;

    public StartCommand(IDictionary<string, object> gameObject, string cmdType)
    {
        _gameObject = gameObject;
        _cmdType = cmdType;

        if (!_gameObject.TryGetValue("Receiver", out var receiverObj) ||
            receiverObj is not ICommandReceiver receiver)
        {
            throw new InvalidOperationException("В игровом объекте отсутствует ICommandReceiver");
        }
        _receiver = receiver;
    }

    public void Execute()
    {
        string key = $"repeatable{_cmdType}";
        if (_gameObject.ContainsKey(key))
            throw new InvalidOperationException($"Operation {_cmdType} is already active.");

        var step = Ioc.Resolve<ICommand>($"Macro.{_cmdType}", _gameObject);
        var handle = Ioc.Resolve<ICommand>("Commands.CommandInjectable");
        var injectable = (ICommandInjectable)handle;
        var repeat = new SendCommand(handle, _receiver);
        var guardedStep = new DelegateCommand(() =>
        {
            try { step.Execute(); }
            catch
            {
                injectable.Inject(new EmptyCommand());
                _gameObject.Remove(key);
                throw;
            }
        });
        injectable.Inject(new MacroCommand(new ICommand[] { guardedStep, repeat }));
        _gameObject[key] = handle;
        try
        {
            _receiver.Receive(handle);
        }
        catch
        {
            injectable.Inject(new EmptyCommand());
            _gameObject.Remove(key);
            throw;
        }
    }
}
