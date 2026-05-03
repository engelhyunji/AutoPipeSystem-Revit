using Autodesk.Revit.DB;

namespace AutoPipeRoutingSystem.Models
{
    public class RoutingBasis
    {
        public XYZ Origin { get; set; }

        public XYZ Forward { get; set; }

        public XYZ Up { get; set; }

        public XYZ Right { get; set; }

        public string RightBasisMode { get; set; }

        public string RightBasisReason { get; set; }
    }
}
