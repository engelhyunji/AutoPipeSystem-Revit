using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace AutoPipeRoutingSystem.Models
{
    public class PipeCreationPlan
    {
        public ConnectorPairCandidate ConnectorPair { get; set; }

        public RoutingBasis RoutingBasis { get; set; }

        public double RightOffsetMillimeters { get; set; }

        public double RightOffsetFeet { get; set; }

        public IList<XYZ> RoutePoints { get; set; } = new List<XYZ>();

        public IList<PipeSegmentPlan> Segments { get; set; } = new List<PipeSegmentPlan>();

        public IList<XYZ> ExpectedElbowPoints { get; set; } = new List<XYZ>();

        public bool AlreadyConnectedCandidate { get; set; }

        public bool DirectRouteCandidate { get; set; }

        public bool DirectElbowCandidate { get; set; }

        public bool RightOffsetRouteCandidate { get; set; }

        public string SelectedStrategy { get; set; }

        public string StrategyReason { get; set; }

        public PipeCompatibilityResult Compatibility { get; set; }
    }

    public class PipeSegmentPlan
    {
        public string Name { get; set; }

        public XYZ StartPoint { get; set; }

        public XYZ EndPoint { get; set; }

        public double LengthFeet { get; set; }

        public double LengthMillimeters { get; set; }

        public string Warning { get; set; }
    }

    public class PipeCompatibilityResult
    {
        public string SystemTypeStatus { get; set; }

        public string PipeTypeStatus { get; set; }

        public string LevelStatus { get; set; }

        public string DiameterStatus { get; set; }

        public bool ReadyForPipeCreate { get; set; }

        public string FailureReason { get; set; }
    }
}
