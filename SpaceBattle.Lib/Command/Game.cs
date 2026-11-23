using System.Diagnostics;
using SpaceBattle.Lib.Interfaces;

namespace SpaceBattle.Lib.Command
{
    public class Game : ICommand
    {
        private readonly object _scope;
        private readonly Stopwatch _stopwatch;

        public Game(object scope)
        {
            _scope = scope;
            _stopwatch = new Stopwatch();
        }

        public void Execute()
        {
            _stopwatch.Reset();
            using var scope = Ioc.Enter(_scope);

            var commandsTime = Ioc.Resolve<TimeSpan>("Command.Time");

            var count = Ioc.Resolve<Func<int>>("Game.Queue.Count");
            int remaining = count();
            while (remaining-- > 0 && count() > 0 && _stopwatch.Elapsed <= commandsTime)
            {
                _stopwatch.Start();
                var cmd = Ioc.Resolve<ICommand>("Game.Queue.Take");
                try
                {
                    cmd.Execute();
                }
                catch (Exception ex)
                {
                    Ioc.Resolve<ICommand>("ExceptionHandler", ex, cmd).Execute();
                }
                _stopwatch.Stop();
            }
        }
    }
}
