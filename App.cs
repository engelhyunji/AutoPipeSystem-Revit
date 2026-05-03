using System;
using Autodesk.Revit.UI;

namespace AutoPipeRoutingSystem
{
    public class App : IExternalApplication
    {
        private const string TabName = "Auto Pipe Routing";
        private const string PanelName = "Routing Steps";

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                application.CreateRibbonTab(TabName);
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                // The tab already exists.
            }

            RibbonPanel panel = GetOrCreatePanel(application);
            string assemblyPath = typeof(App).Assembly.Location;

            AddButton(
                panel,
                "Step1RouteEvaluator",
                "Step 1\nEvaluate",
                assemblyPath,
                "AutoPipeRoutingSystem.Commands.CmdStep1RouteEvaluator");

            AddButton(
                panel,
                "Step2ClusterVisualizer",
                "Step 2\nVisualize",
                assemblyPath,
                "AutoPipeRoutingSystem.Commands.CmdStep2ClusterVisualizer");

            AddButton(
                panel,
                "Step3AStarPipeCreator",
                "Step 3\nCreate",
                assemblyPath,
                "AutoPipeRoutingSystem.Commands.CmdStep3AStarPipeCreator");

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }

        private static RibbonPanel GetOrCreatePanel(UIControlledApplication application)
        {
            foreach (RibbonPanel panel in application.GetRibbonPanels(TabName))
            {
                if (panel.Name == PanelName)
                {
                    return panel;
                }
            }

            return application.CreateRibbonPanel(TabName, PanelName);
        }

        private static void AddButton(
            RibbonPanel panel,
            string name,
            string text,
            string assemblyPath,
            string className)
        {
            var buttonData = new PushButtonData(name, text, assemblyPath, className);
            panel.AddItem(buttonData);
        }
    }
}
