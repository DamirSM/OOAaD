namespace SpaceBattle.Lib;

public class Angle
{
    public int Denominator { get; }

    public int Numerator { get; }

    public Angle(int numerator, int denominator)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);
        Denominator = denominator;

        Numerator = (int)(((long)numerator % Denominator + Denominator) % Denominator);
    }

    public static Angle operator +(Angle a, Angle b)
    {
        if (a.Denominator != b.Denominator)
            throw new ArgumentException("Angles must use the same scale.");
        return new Angle((int)(((long)a.Numerator + b.Numerator) % a.Denominator), a.Denominator);
    }

    public override bool Equals(object? obj)
    {
        return obj != null
                && obj is Angle otherAngle
                && Denominator == otherAngle.Denominator && Numerator == otherAngle.Numerator;
    }

    public static bool operator ==(Angle? a, Angle? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }

        if (a is null || b is null)
        {
            return false;
        }

        return a.Equals(b);
    }

    public static bool operator !=(Angle? a, Angle? b)
    {
        return !(a == b);
    }

    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

    public static implicit operator double(Angle angle)
    {
        return (double)angle.Numerator / angle.Denominator * 2 * Math.PI;
    }
}
