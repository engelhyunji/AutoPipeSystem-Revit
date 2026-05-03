using Autodesk.Revit.DB;

namespace AutoPipeRoutingSystem.Models
{
    public class ConnectorPairCandidate
    {
        public ConnectorInfo SourceConnector { get; set; }

        public ConnectorInfo TargetConnector { get; set; }

        public ConnectionPairKind PairKind { get; set; }

        public string SourceOwnerType { get; set; }

        public string TargetOwnerType { get; set; }

        public string SourceOwnerCategoryName { get; set; }

        public string TargetOwnerCategoryName { get; set; }

        public string SourceOwnerName { get; set; }

        public string TargetOwnerName { get; set; }

        public double Distance { get; set; }

        public double DistanceMillimeters { get; set; }

        public double ZDifference { get; set; }

        public double ZDifferenceMillimeters { get; set; }

        public double DotProduct { get; set; }

        public XYZ CrossProduct { get; set; }
    }
}
