using Autodesk.Revit.DB;

namespace AutoPipeRoutingSystem.Models
{
    public class ConnectorInfo
    {
        public int Index { get; set; }

        public ElementId OwnerElementId { get; set; }

        public string OwnerElementType { get; set; }

        public string OwnerCategoryName { get; set; }

        public string OwnerName { get; set; }

        public XYZ Origin { get; set; }

        public XYZ Direction { get; set; }
    }
}
