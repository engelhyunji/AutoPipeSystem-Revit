using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;
using AutoPipeRoutingSystem.Models;

namespace AutoPipeRoutingSystem.Services
{
    public class RouteEvaluationService
    {
        private const double SameLevelToleranceFeet = 1.0 / 304.8;
        private const double RightOffsetMm = 300.0;

        private readonly PipeGeometryService _pipeGeometryService;
        private readonly ConnectorExtractionService _connectorExtractionService;
        private readonly RightHandRoutingBasisService _rightHandRoutingBasisService;

        public RouteEvaluationService(PipeGeometryService pipeGeometryService)
        {
            _pipeGeometryService = pipeGeometryService;
            _connectorExtractionService = new ConnectorExtractionService();
            _rightHandRoutingBasisService = new RightHandRoutingBasisService();
        }

        public RouteEvaluationResult Evaluate(Document document, Element sourceElement, Element targetElement)
        {
            var result = new RouteEvaluationResult();
            AddLineAnalysis(sourceElement, targetElement, result);
            AddConnectorAnalysis(sourceElement, targetElement, result);

            return result;
        }

        private void AddLineAnalysis(
            Element sourceElement,
            Element targetElement,
            RouteEvaluationResult result)
        {
            if (sourceElement is not Pipe sourcePipeElement || targetElement is not Pipe targetPipeElement)
            {
                result.HasLineAnalysis = false;
                result.DirectionRelation = "N/A";
                result.HeightRelation = "N/A";
                return;
            }

            XYZ sourceStartPoint = _pipeGeometryService.GetStartPoint(sourcePipeElement);
            XYZ sourceEndPoint = _pipeGeometryService.GetEndPoint(sourcePipeElement);
            XYZ targetStartPoint = _pipeGeometryService.GetStartPoint(targetPipeElement);
            XYZ targetEndPoint = _pipeGeometryService.GetEndPoint(targetPipeElement);
            XYZ sourceDirection = _pipeGeometryService.GetDirection(sourcePipeElement);
            XYZ targetDirection = _pipeGeometryService.GetDirection(targetPipeElement);
            ConnectionPair bestPair = GetBestConnectionPair(
                sourceStartPoint,
                sourceEndPoint,
                targetStartPoint,
                targetEndPoint);
            double zDifference = bestPair.TargetPoint.Z - bestPair.SourcePoint.Z;
            double score = bestPair.Distance + System.Math.Abs(zDifference);
            double dotProduct = sourceDirection.DotProduct(targetDirection);

            var candidate = new RouteCandidate
            {
                StartPoint = bestPair.SourcePoint,
                EndPoint = bestPair.TargetPoint,
                Waypoints = new List<XYZ>(),
                Score = score
            };

            result.HasLineAnalysis = true;
            result.Candidates = new List<RouteCandidate> { candidate };
            result.BestCandidate = candidate;
            result.SourceStartPoint = sourceStartPoint;
            result.SourceEndPoint = sourceEndPoint;
            result.TargetStartPoint = targetStartPoint;
            result.TargetEndPoint = targetEndPoint;
            result.SourceDirection = sourceDirection;
            result.TargetDirection = targetDirection;
            result.DotProduct = dotProduct;
            result.CrossProduct = sourceDirection.CrossProduct(targetDirection);
            result.Distance = bestPair.Distance;
            result.ZDifference = zDifference;
            result.BestConnectionPairName = bestPair.Name;
            result.BestConnectionSourcePoint = bestPair.SourcePoint;
            result.BestConnectionTargetPoint = bestPair.TargetPoint;
            result.DistanceMillimeters = ConvertFeetToMillimeters(bestPair.Distance);
            result.ZDifferenceMillimeters = ConvertFeetToMillimeters(zDifference);
            result.DirectionRelation = GetDirectionRelation(dotProduct);
            result.HeightRelation = GetHeightRelation(zDifference);
        }

        private void AddConnectorAnalysis(
            Element sourceElement,
            Element targetElement,
            RouteEvaluationResult result)
        {
            result.SourceConnectors = _connectorExtractionService.GetConnectors(sourceElement);
            result.TargetConnectors = _connectorExtractionService.GetConnectors(targetElement);

            if (result.SourceConnectors.Count == 0)
            {
                throw new System.InvalidOperationException("선택한 Source 요소에서 Connector를 찾을 수 없습니다.");
            }

            if (result.TargetConnectors.Count == 0)
            {
                throw new System.InvalidOperationException("선택한 Target 요소에서 Connector를 찾을 수 없습니다.");
            }

            result.BestConnectorPair = GetBestConnectorPair(result.SourceConnectors, result.TargetConnectors);
            result.RightBasis = _rightHandRoutingBasisService.Create(
                result.BestConnectorPair.SourceConnector.Origin,
                result.BestConnectorPair.SourceConnector.Direction);

            result.RightOffsetMillimeters = RightOffsetMm;
            result.RightOffsetFeet = UnitUtils.ConvertToInternalUnits(RightOffsetMm, UnitTypeId.Millimeters);
            result.RightPreviewP0 = result.BestConnectorPair.SourceConnector.Origin;
            result.RightPreviewP1 = result.RightPreviewP0 + (result.RightBasis.Right * result.RightOffsetFeet);
        }

        private static ConnectorPairCandidate GetBestConnectorPair(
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

        private static ConnectionPair GetBestConnectionPair(
            XYZ sourceStartPoint,
            XYZ sourceEndPoint,
            XYZ targetStartPoint,
            XYZ targetEndPoint)
        {
            var pairs = new List<ConnectionPair>
            {
                new ConnectionPair("Source Start -> Target Start", sourceStartPoint, targetStartPoint),
                new ConnectionPair("Source Start -> Target End", sourceStartPoint, targetEndPoint),
                new ConnectionPair("Source End -> Target Start", sourceEndPoint, targetStartPoint),
                new ConnectionPair("Source End -> Target End", sourceEndPoint, targetEndPoint)
            };

            return pairs.OrderBy(pair => pair.Distance).First();
        }

        private static string GetDirectionRelation(double dotProduct)
        {
            if (dotProduct >= 0.95)
            {
                return "Parallel - Same Direction";
            }

            if (dotProduct <= -0.95)
            {
                return "Parallel - Opposite Direction";
            }

            if (System.Math.Abs(dotProduct) <= 0.10)
            {
                return "Perpendicular";
            }

            return "Angled";
        }

        private static string GetHeightRelation(double zDifference)
        {
            return System.Math.Abs(zDifference) <= SameLevelToleranceFeet
                ? "Same Level"
                : "Different Level";
        }

        private static double ConvertFeetToMillimeters(double value)
        {
            return UnitUtils.ConvertFromInternalUnits(value, UnitTypeId.Millimeters);
        }

        private class ConnectionPair
        {
            public ConnectionPair(string name, XYZ sourcePoint, XYZ targetPoint)
            {
                Name = name;
                SourcePoint = sourcePoint;
                TargetPoint = targetPoint;
                Distance = sourcePoint.DistanceTo(targetPoint);
            }

            public string Name { get; }

            public XYZ SourcePoint { get; }

            public XYZ TargetPoint { get; }

            public double Distance { get; }
        }
    }
}
