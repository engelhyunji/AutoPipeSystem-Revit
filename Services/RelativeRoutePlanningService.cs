using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;
using AutoPipeRoutingSystem.Models;

namespace AutoPipeRoutingSystem.Services
{
    public class RelativeRoutePlanningService
    {
        private const double RightOffsetMm = 300.0;
        private const double SevereSegmentWarningLengthMm = 20.0;
        private const double SegmentWarningLengthMm = 50.0;
        private const double DirectElbowCandidateDistanceMm = 20.0;
        private const double DirectElbowCandidateDotTolerance = 0.1;
        private const double AlreadyConnectedDistanceToleranceMm = 0.001;
        private const double OppositeDirectionDotTolerance = -0.95;

        public ConnectorPairCandidate GetBestConnectorPair(
            IList<ConnectorInfo> sourceConnectors,
            IList<ConnectorInfo> targetConnectors)
        {
            var candidates = new List<ConnectorPairCandidate>();

            foreach (ConnectorInfo sourceConnector in sourceConnectors)
            {
                foreach (ConnectorInfo targetConnector in targetConnectors)
                {
                    double distance = sourceConnector.Origin.DistanceTo(targetConnector.Origin);
                    double zDifference = targetConnector.Origin.Z - sourceConnector.Origin.Z;

                    candidates.Add(new ConnectorPairCandidate
                    {
                        SourceConnector = sourceConnector,
                        TargetConnector = targetConnector,
                        PairKind = GetConnectionPairKind(sourceConnector, targetConnector),
                        SourceOwnerType = sourceConnector.OwnerElementType,
                        TargetOwnerType = targetConnector.OwnerElementType,
                        SourceOwnerCategoryName = sourceConnector.OwnerCategoryName,
                        TargetOwnerCategoryName = targetConnector.OwnerCategoryName,
                        SourceOwnerName = sourceConnector.OwnerName,
                        TargetOwnerName = targetConnector.OwnerName,
                        Distance = distance,
                        DistanceMillimeters = ConvertFeetToMillimeters(distance),
                        ZDifference = zDifference,
                        ZDifferenceMillimeters = ConvertFeetToMillimeters(zDifference),
                        DotProduct = sourceConnector.Direction.DotProduct(targetConnector.Direction),
                        CrossProduct = sourceConnector.Direction.CrossProduct(targetConnector.Direction)
                    });
                }
            }

            return candidates.OrderBy(candidate => candidate.Distance).First();
        }

        public PipeCreationPlan CreatePlan(
            ConnectorPairCandidate pair,
            RoutingBasis basis,
            PipeCompatibilityResult compatibility)
        {
            double rightOffsetFeet = UnitUtils.ConvertToInternalUnits(RightOffsetMm, UnitTypeId.Millimeters);
            XYZ p0 = pair.SourceConnector.Origin;
            XYZ p1 = p0 + (basis.Right * rightOffsetFeet);
            XYZ p3 = pair.TargetConnector.Origin;
            XYZ p2 = p3 + (basis.Right * rightOffsetFeet);

            var routePoints = new List<XYZ> { p0, p1, p2, p3 };
            IList<PipeSegmentPlan> segments = CreateSegments(routePoints);
            bool alreadyConnected = pair.DistanceMillimeters <= AlreadyConnectedDistanceToleranceMm &&
                pair.DotProduct <= OppositeDirectionDotTolerance;
            bool directElbowCandidate = !alreadyConnected &&
                pair.DistanceMillimeters <= DirectElbowCandidateDistanceMm &&
                System.Math.Abs(pair.DotProduct) <= DirectElbowCandidateDotTolerance;
            bool directRouteCandidate = !alreadyConnected &&
                pair.DistanceMillimeters >= SegmentWarningLengthMm;
            bool rightOffsetRouteCandidate = !alreadyConnected &&
                !segments.Any(segment => IsSevereWarning(segment.Warning));

            string selectedStrategy;
            string strategyReason;
            IList<XYZ> selectedRoutePoints;
            IList<PipeSegmentPlan> selectedSegments;
            IList<XYZ> selectedElbowPoints;

            if (alreadyConnected)
            {
                selectedStrategy = "NoPipeCreation";
                strategyReason = "Connector distance is 0mm and directions are opposite";
                selectedRoutePoints = new List<XYZ>();
                selectedSegments = new List<PipeSegmentPlan>();
                selectedElbowPoints = new List<XYZ>();
            }
            else if (directElbowCandidate)
            {
                selectedStrategy = "DirectElbowRoute";
                strategyReason = "Connectors are close and perpendicular; direct elbow route should be evaluated before right offset route.";
                selectedRoutePoints = new List<XYZ> { p0, p3 };
                selectedSegments = new List<PipeSegmentPlan>();
                selectedElbowPoints = new List<XYZ>();
            }
            else if (directRouteCandidate)
            {
                selectedStrategy = "DirectPipeRoute";
                strategyReason = "Connectors can be evaluated as a direct pipe route before right offset route.";
                selectedRoutePoints = new List<XYZ> { p0, p3 };
                selectedSegments = CreateSegments(selectedRoutePoints);
                selectedElbowPoints = new List<XYZ>();
            }
            else
            {
                selectedStrategy = "RightOffsetRoute";
                strategyReason = "Use Source Connector Right basis with 300mm offset";
                selectedRoutePoints = routePoints;
                selectedSegments = segments;
                selectedElbowPoints = new List<XYZ> { p1, p2 };
            }

            return new PipeCreationPlan
            {
                ConnectorPair = pair,
                RoutingBasis = basis,
                RightOffsetMillimeters = RightOffsetMm,
                RightOffsetFeet = rightOffsetFeet,
                RoutePoints = selectedRoutePoints,
                Segments = selectedSegments,
                ExpectedElbowPoints = selectedElbowPoints,
                AlreadyConnectedCandidate = alreadyConnected,
                DirectRouteCandidate = directRouteCandidate,
                DirectElbowCandidate = directElbowCandidate,
                RightOffsetRouteCandidate = rightOffsetRouteCandidate,
                SelectedStrategy = selectedStrategy,
                StrategyReason = strategyReason,
                Compatibility = compatibility
            };
        }

        private static IList<PipeSegmentPlan> CreateSegments(IList<XYZ> routePoints)
        {
            var segments = new List<PipeSegmentPlan>();

            for (int index = 0; index < routePoints.Count - 1; index++)
            {
                XYZ start = routePoints[index];
                XYZ end = routePoints[index + 1];
                double lengthFeet = start.DistanceTo(end);
                double lengthMillimeters = ConvertFeetToMillimeters(lengthFeet);

                segments.Add(new PipeSegmentPlan
                {
                    Name = $"P{index} -> P{index + 1}",
                    StartPoint = start,
                    EndPoint = end,
                    LengthFeet = lengthFeet,
                    LengthMillimeters = lengthMillimeters,
                    Warning = GetSegmentWarning(lengthMillimeters)
                });
            }

            return segments;
        }

        private static string GetSegmentWarning(double lengthMillimeters)
        {
            if (lengthMillimeters < SevereSegmentWarningLengthMm)
            {
                return "Severe Warning - segment is shorter than 20mm";
            }

            if (lengthMillimeters < SegmentWarningLengthMm)
            {
                return "Warning - segment is shorter than 50mm";
            }

            return string.Empty;
        }

        private static bool IsSevereWarning(string warning)
        {
            return !string.IsNullOrWhiteSpace(warning) &&
                warning.StartsWith("Severe Warning", System.StringComparison.Ordinal);
        }

        private static ConnectionPairKind GetConnectionPairKind(
            ConnectorInfo sourceConnector,
            ConnectorInfo targetConnector)
        {
            bool sourceIsPipe = sourceConnector.OwnerElementType == nameof(Pipe);
            bool targetIsPipe = targetConnector.OwnerElementType == nameof(Pipe);
            bool sourceIsFamilyInstance = sourceConnector.OwnerElementType == nameof(FamilyInstance);
            bool targetIsFamilyInstance = targetConnector.OwnerElementType == nameof(FamilyInstance);

            if (sourceIsPipe && targetIsPipe)
            {
                return ConnectionPairKind.PipeToPipe;
            }

            if (sourceIsPipe && targetIsFamilyInstance)
            {
                return ConnectionPairKind.PipeToMepFamily;
            }

            if (sourceIsFamilyInstance && targetIsPipe)
            {
                return ConnectionPairKind.MepFamilyToPipe;
            }

            if (sourceIsFamilyInstance && targetIsFamilyInstance)
            {
                return ConnectionPairKind.MepFamilyToMepFamily;
            }

            return ConnectionPairKind.Unknown;
        }

        private static double ConvertFeetToMillimeters(double value)
        {
            return UnitUtils.ConvertFromInternalUnits(value, UnitTypeId.Millimeters);
        }
    }
}
