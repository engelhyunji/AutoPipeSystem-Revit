using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace AutoPipeRoutingSystem.Models
{
    public class RouteCandidate
    {
        public XYZ StartPoint { get; set; }

        public XYZ EndPoint { get; set; }

        public IList<XYZ> Waypoints { get; set; } = new List<XYZ>();

        public double Score { get; set; }
    }
}
