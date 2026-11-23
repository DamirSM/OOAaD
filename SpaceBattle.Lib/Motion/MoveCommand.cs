namespace SpaceBattle.Lib;

public class MoveCommand(IMovingObject movingObject) : ICommand
{
    public void Execute()
    {
        var position = movingObject.Position ?? throw new InvalidOperationException("Cannot get position");
        var velocity = movingObject.Velocity ?? throw new InvalidOperationException("Cannot get velocity");
        movingObject.Position = position + velocity;
    }
}
