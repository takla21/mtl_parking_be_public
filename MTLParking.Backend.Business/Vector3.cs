namespace MTLParking.Backend.Business;

public class Vector3
{
    private const double Epsilon = 1e-10;

    public Vector3(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public double X { get; init; }

    public double Y { get; init; }

    public double Z { get; init; }

    public Vector3 Add(Vector3 other)
    {
        return new Vector3(
          X + other.X,
          Y + other.Y,
          Z + other.Z
        );
    }

    public Vector3 Multiply(double mult)
    {
        return new Vector3(
          X * mult,
          Y * mult,
          Z * mult
        );
    }

    public Vector3 Substract(Vector3 other)
    {
        return new Vector3(
          X - other.X,
          Y - other.Y,
          Z - other.Z
        );
    }

    public Vector3 Cross(Vector3 other)
    {
        var newX = (Y * other.Z) - (Z * other.Y);
        var newY = (Z * other.X) - (X * other.Z);
        var newZ = (X * other.Y) - (Y * other.X);

        return new Vector3(newX, newY, newZ);
    }

    public double DotProduct(Vector3 other)
    {
        return X * other.X + Y * other.Y + Z * other.Z;
    }

    public double DistanceSquared()
    {
        return X * X + Y * Y + Z * Z;
    }

    public double Magnitude()
    {
        return Math.Sqrt(DistanceSquared());
    }

    public Vector3 Normalize()
    {
        return Multiply(1 / Magnitude());
    }

    public override int GetHashCode()
    {
        int hash = 17;
        hash = hash * 23 + X.GetHashCode();
        hash = hash * 23 + Y.GetHashCode();
        hash = hash * 23 + Z.GetHashCode();
        return hash;
    }

    public override bool Equals(object? obj)
    {
        var other = obj as Vector3;

        if (other == null)
        {
            return false;
        }

        return Math.Abs(X - other.X) < Epsilon &&
           Math.Abs(Y - other.Y) < Epsilon &&
           Math.Abs(Z - other.Z) < Epsilon;
    }
}
