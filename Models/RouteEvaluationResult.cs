using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace AutoPipeRoutingSystem.Models
{
    public class RouteEvaluationResult
    {
        public IList<RouteCandidate> Candidates { get; set; } = new List<RouteCandidate>();

        public RouteCandidate BestCandidate { get; set; }

        public string WarningMessage { get; set; }

        public bool HasLineAnalysis { get; set; }

        public XYZ SourceStartPoint { get; set; }

        public XYZ SourceEndPoint { get; set; }

        public XYZ TargetStartPoint { get; set; }

        public XYZ TargetEndPoint { get; set; }

        public XYZ SourceDirection { get; set; }

        public XYZ TargetDirection { get; set; }

        public double DotProduct { get; set; }

        public XYZ CrossProduct { get; set; }

        public double Distance { get; set; }

        public double ZDifference { get; set; }

        public string BestConnectionPairName { get; set; }

        public XYZ BestConnectionSourcePoint { get; set; }

        public XYZ BestConnectionTargetPoint { get; set; }

        public double DistanceMillimeters { get; set; }

        public double ZDifferenceMillimeters { get; set; }

        public string DirectionRelation { get; set; }

        public string HeightRelation { get; set; }

        public IList<ConnectorInfo> SourceConnectors { get; set; } = new List<ConnectorInfo>();

        public IList<ConnectorInfo> TargetConnectors { get; set; } = new List<ConnectorInfo>();

        public ConnectorPairCandidate BestConnectorPair { get; set; }

        public RoutingBasis RightBasis { get; set; }

        public double RightOffsetMillimeters { get; set; }

        public double RightOffsetFeet { get; set; }

        public XYZ RightPreviewP0 { get; set; }

        public XYZ RightPreviewP1 { get; set; }
    }
}
