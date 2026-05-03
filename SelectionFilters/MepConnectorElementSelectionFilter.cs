using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;
using Autodesk.Revit.UI.Selection;

namespace AutoPipeRoutingSystem.SelectionFilters
{
    public class MepConnectorElementSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is Pipe)
            {
                return true;
            }

            if (elem is FamilyInstance familyInstance)
            {
                return familyInstance.MEPModel?.ConnectorManager?.Connectors != null;
            }

            return false;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return true;
        }
    }
}
