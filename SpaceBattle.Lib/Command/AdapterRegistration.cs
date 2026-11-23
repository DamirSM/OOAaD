using System;
using System.Collections.Generic;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Interfaces;

namespace SpaceBattle.Lib.Command
{
    public static class AdapterRegistration
    {
        public static void Register()
        {
            Ioc.Register("Motion.Velocity", args => ((IDictionary<string, object>)args[0])["Velocity"]);
            Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IMovingObject", (object[] args) =>
            {
                if (args[0] is not IDictionary<string, object> dict)
                    throw new ArgumentException("Expected IDictionary<string, object>");
                return new MovingObjectAdapter(dict, item => Ioc.Resolve<Vector>("Motion.Velocity", item));
            }).Execute();
            Ioc.Resolve<ICommand>("IoC.Register", "Adapters.IRotatingObject",
                (object[] args) => new RotatingObjectAdapter((IDictionary<string, object>)args[0])).Execute();
        }
    }
}
