using System;
using System.Collections.Generic;
using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Command;
using SpaceBattle.Lib.Interfaces;
using Xunit;

public class RegisterIoCDependencyActionsStartTests : SpaceBattle.Tests.ScopedTest
{

    [Fact]
    public void RegisterIoCDependencyActionsStart_Should_Resolve_And_Execute_Without_Errors()
    {
        var mockReceiver = new Mock<ICommandReceiver>();

        Ioc.Resolve<ICommand>("IoC.Register", "Specs.Move",
            (Func<object[], object>)(_ => new string[] { "Commands.Move" })).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.Move",
            (Func<object[], object>)(_ => new Mock<ICommand>().Object)).Execute();

        Ioc.Resolve<ICommand>("IoC.Register", "Commands.CommandInjectable",
            (Func<object[], object>)(_ => new CommandInjectableCommand())).Execute();

        new RegisterIoCDependencyMacroMoveRotate().Execute();

        new RegisterIoCDependencyActionsStart().Execute();

        var gameObject = new Dictionary<string, object>
        {
            ["Receiver"] = mockReceiver.Object
        };
        string cmdType = "Move";

        var command = Ioc.Resolve<ICommand>("Actions.Start", gameObject, cmdType);

        Assert.NotNull(command);
        Assert.IsType<StartCommand>(command);
        command.Execute();
    }

    [Fact]
    public void StartCommand_Constructor_Throws_WhenReceiverKeyMissing()
    {
        var gameObject = new Dictionary<string, object>(); 
        Assert.Throws<InvalidOperationException>(() => new StartCommand(gameObject, "Move"));
    }

    [Fact]
    public void StartCommand_Constructor_Throws_WhenReceiverValueIsWrongType()
    {
        var gameObject = new Dictionary<string, object>
        {
            ["Receiver"] = "not a receiver" 
        };
        Assert.Throws<InvalidOperationException>(() => new StartCommand(gameObject, "Move"));
    }
}
