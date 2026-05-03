using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace AutoPipeRoutingSystem.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class CmdStep2ClusterVisualizer : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            TaskDialog.Show(
                "Cluster Visualizer",
                "Route cluster visualization is ready for implementation.");

            return Result.Succeeded;
        }
    }
}
