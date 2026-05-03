using Autodesk.Revit.DB;
using AutoPipeRoutingSystem.Models;

namespace AutoPipeRoutingSystem.Services
{
    public class RightHandRoutingBasisService
    {
        private const double ZeroLengthTolerance = 1e-9;

        public RoutingBasis Create(XYZ origin, XYZ sourceDirection)
        {
            if (origin == null)
            {
                throw new System.InvalidOperationException("Source Connector Origin을 읽을 수 없습니다.");
            }

            XYZ forward = NormalizeOrThrow(sourceDirection, "Source Connector Direction을 읽을 수 없습니다.");
            XYZ up = XYZ.BasisZ;
            XYZ right = forward.CrossProduct(up);
            string rightBasisMode = "CrossProduct";
            string rightBasisReason = "Forward x Up";

            if (IsZeroLength(right))
            {
                right = GetFallbackRight(forward);
                rightBasisMode = "Fallback";
                rightBasisReason = "Forward is parallel to Up";
            }

            return new RoutingBasis
            {
                Origin = origin,
                Forward = forward,
                Up = up,
                Right = NormalizeOrThrow(right, "Right 기준 벡터를 계산할 수 없습니다."),
                RightBasisMode = rightBasisMode,
                RightBasisReason = rightBasisReason
            };
        }

        private static XYZ GetFallbackRight(XYZ forward)
        {
            XYZ right = XYZ.BasisX;

            if (IsZeroLength(forward.CrossProduct(right)))
            {
                right = XYZ.BasisY;
            }

            return right;
        }

        private static XYZ NormalizeOrThrow(XYZ value, string errorMessage)
        {
            if (IsZeroLength(value))
            {
                throw new System.InvalidOperationException(errorMessage);
            }

            return value.Normalize();
        }

        private static bool IsZeroLength(XYZ value)
        {
            return value == null || value.GetLength() <= ZeroLengthTolerance;
        }
    }
}
