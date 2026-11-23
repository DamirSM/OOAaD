namespace SpaceBattle.Lib;

public class RotateCommand(IRotatingObject rotatingObject, bool reverse = false) : ICommand
{
    public void Execute()
    {
        var heading = rotatingObject.Angle ?? throw new InvalidOperationException("Cannot get angle");
        var step = rotatingObject.AngularVelocity ?? throw new InvalidOperationException("Cannot get angular velocity");
        if (reverse) step = new Angle(-step.Numerator, step.Denominator);
        var next = heading + step;
        try
        {
            rotatingObject.Angle = next;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Cannot change angle", ex);
        }
    }
}
