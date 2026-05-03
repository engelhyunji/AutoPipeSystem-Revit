using Autodesk.Revit.DB;

namespace AutoPipeRoutingSystem.Utils
{
    public static class XyzExtensions
    {
        private const double DefaultTolerance = 1e-6;

        public static bool IsAlmostEqualTo(this XYZ left, XYZ right, double tolerance = DefaultTolerance)
        {
            return left.DistanceTo(right) <= tolerance;
        }

        public static XYZ WithZ(this XYZ point, double z)
        {
            return new XYZ(point.X, point.Y, z);
        }

        public static XYZ MidpointTo(this XYZ left, XYZ right)
        {
            return new XYZ(
                (left.X + right.X) * 0.5,
                (left.Y + right.Y) * 0.5,
                (left.Z + right.Z) * 0.5);
        }
    }
}
