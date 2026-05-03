using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using AutoPipeRoutingSystem.Models;
using AutoPipeRoutingSystem.SelectionFilters;
using AutoPipeRoutingSystem.Services;

namespace AutoPipeRoutingSystem.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class CmdStep3AStarPipeCreator : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            TaskDialog.Show("Step 3 Debug", "Step 3 command started.");

            UIDocument uiDocument = commandData.Application.ActiveUIDocument;
            Document document = uiDocument.Document;

            try
            {
                Reference sourceReference = uiDocument.Selection.PickObject(
                    Autodesk.Revit.UI.Selection.ObjectType.Element,
                    new MepConnectorElementSelectionFilter(),
                    "Source 요소를 선택하세요.");

                Reference targetReference = uiDocument.Selection.PickObject(
                    Autodesk.Revit.UI.Selection.ObjectType.Element,
                    new MepConnectorElementSelectionFilter(),
                    "Target 요소를 선택하세요.");

                Element sourceElement = document.GetElement(sourceReference);
                Element targetElement = document.GetElement(targetReference);

                if (sourceElement.Id.Equals(targetElement.Id))
                {
                    TaskDialog.Show(
                        "AutoPipeRoutingSystem - Step 3 Pipe Creation Plan",
                        "Source 요소와 Target 요소가 같습니다. 서로 다른 요소를 선택하세요.");
                    return Result.Cancelled;
                }

                var connectorExtractionService = new ConnectorExtractionService();
                var rightHandRoutingBasisService = new RightHandRoutingBasisService();
                var compatibilityService = new PipeCompatibilityService();
                var routePlanningService = new RelativeRoutePlanningService();

                var sourceConnectors = connectorExtractionService.GetConnectors(sourceElement);
                var targetConnectors = connectorExtractionService.GetConnectors(targetElement);

                if (sourceConnectors.Count == 0)
                {
                    TaskDialog.Show(
                        "AutoPipeRoutingSystem - Step 3 Pipe Creation Plan",
                        "선택한 Source 요소에서 Connector를 찾을 수 없습니다.");
                    return Result.Failed;
                }

                if (targetConnectors.Count == 0)
                {
                    TaskDialog.Show(
                        "AutoPipeRoutingSystem - Step 3 Pipe Creation Plan",
                        "선택한 Target 요소에서 Connector를 찾을 수 없습니다.");
                    return Result.Failed;
                }

                ConnectorPairCandidate pair = routePlanningService.GetBestConnectorPair(
                    sourceConnectors,
                    targetConnectors);
                RoutingBasis basis = rightHandRoutingBasisService.Create(
                    pair.SourceConnector.Origin,
                    pair.SourceConnector.Direction);
                PipeCompatibilityResult compatibility = compatibilityService.Validate(document, pair);
                PipeCreationPlan plan = routePlanningService.CreatePlan(pair, basis, compatibility);

                TaskDialog.Show(
                    "AutoPipeRoutingSystem - Step 3 Pipe Creation Plan",
                    BuildPlanMessage(plan));

                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (System.InvalidOperationException ex)
            {
                TaskDialog.Show("AutoPipeRoutingSystem - Step 3 Pipe Creation Plan", ex.Message);
                return Result.Failed;
            }
            catch (System.Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        private static string BuildPlanMessage(PipeCreationPlan plan)
        {
            return
                "[Step 3 Pipe Creation Plan]\n" +
                "Mode: Preview Only\n\n" +
                "[Connection]\n" +
                $"Connection Pair Kind: {plan.ConnectorPair.PairKind}\n" +
                $"Source Connector Origin: {FormatXyz(plan.ConnectorPair.SourceConnector.Origin)}\n" +
                $"Target Connector Origin: {FormatXyz(plan.ConnectorPair.TargetConnector.Origin)}\n" +
                $"Connector Distance: {plan.ConnectorPair.Distance:F3} ft / {plan.ConnectorPair.DistanceMillimeters:F3} mm\n" +
                $"Connector Dot Product: {plan.ConnectorPair.DotProduct:F3}\n\n" +
                "[Routing Basis]\n" +
                $"Forward: {FormatXyz(plan.RoutingBasis.Forward)}\n" +
                $"Right: {FormatXyz(plan.RoutingBasis.Right)}\n" +
                $"Up: {FormatXyz(plan.RoutingBasis.Up)}\n" +
                $"Right Basis Mode: {FormatString(plan.RoutingBasis.RightBasisMode)}\n" +
                $"Right Basis Reason: {FormatString(plan.RoutingBasis.RightBasisReason)}\n" +
                $"Right Offset: {plan.RightOffsetMillimeters:F0}mm\n\n" +
                "[Route Strategy]\n" +
                $"Already Connected: {FormatBool(plan.AlreadyConnectedCandidate)}\n" +
                $"Direct Route Candidate: {FormatBool(plan.DirectRouteCandidate)}\n" +
                $"Direct Elbow Candidate: {FormatBool(plan.DirectElbowCandidate)}\n" +
                $"Right Offset Route Candidate: {FormatBool(plan.RightOffsetRouteCandidate)}\n" +
                $"Selected Strategy: {FormatString(plan.SelectedStrategy)}\n" +
                $"Strategy Reason: {FormatString(plan.StrategyReason)}\n\n" +
                "[Route Points]\n" +
                BuildRoutePointsMessage(plan) +
                "\n" +
                "[Expected Pipe Segments]\n" +
                BuildSegmentMessage(plan) +
                "\n[Expected Elbows]\n" +
                BuildElbowMessage(plan) +
                "\n" +
                "[Compatibility]\n" +
                $"SystemType: {FormatString(plan.Compatibility.SystemTypeStatus)}\n" +
                $"PipeType: {FormatString(plan.Compatibility.PipeTypeStatus)}\n" +
                $"Level: {FormatString(plan.Compatibility.LevelStatus)}\n" +
                $"Diameter: {FormatString(plan.Compatibility.DiameterStatus)}\n" +
                $"Ready for Pipe.Create: {FormatBool(plan.Compatibility.ReadyForPipeCreate)}\n" +
                $"Failure Reason: {FormatString(plan.Compatibility.FailureReason)}";
        }

        private static string BuildRoutePointsMessage(PipeCreationPlan plan)
        {
            if (plan.SelectedStrategy == "NoPipeCreation")
            {
                return "N/A - already connected\n";
            }

            if (plan.SelectedStrategy == "DirectElbowRoute")
            {
                return
                    $"P0 Source: {FormatXyz(plan.RoutePoints[0])}\n" +
                    "P1: N/A - direct elbow route\n" +
                    "P2: N/A - direct elbow route\n" +
                    $"P3 Target: {FormatXyz(plan.RoutePoints[1])}\n";
            }

            if (plan.SelectedStrategy == "DirectPipeRoute")
            {
                return
                    $"P0 Source: {FormatXyz(plan.RoutePoints[0])}\n" +
                    $"P3 Target: {FormatXyz(plan.RoutePoints[1])}\n";
            }

            return
                $"P0 Source: {FormatXyz(plan.RoutePoints[0])}\n" +
                $"P1 Source + RightOffset: {FormatXyz(plan.RoutePoints[1])}\n" +
                $"P2 Target Alignment: {FormatXyz(plan.RoutePoints[2])}\n" +
                $"P3 Target: {FormatXyz(plan.RoutePoints[3])}\n";
        }

        private static string BuildSegmentMessage(PipeCreationPlan plan)
        {
            string message = $"Segment Count: {plan.Segments.Count}\n";

            if (plan.SelectedStrategy == "DirectElbowRoute")
            {
                return message + "N/A - direct elbow route\n";
            }

            foreach (PipeSegmentPlan segment in plan.Segments)
            {
                message +=
                    $"{segment.Name}: {FormatXyz(segment.StartPoint)} -> {FormatXyz(segment.EndPoint)} " +
                    $"({segment.LengthFeet:F3} ft / {segment.LengthMillimeters:F3} mm)";

                if (!string.IsNullOrWhiteSpace(segment.Warning))
                {
                    message += $" - {segment.Warning}";
                }

                message += "\n";
            }

            return message;
        }

        private static string BuildElbowMessage(PipeCreationPlan plan)
        {
            if (plan.SelectedStrategy == "DirectElbowRoute")
            {
                return "Elbow Count: 1\nElbow Candidate: Source Connector <-> Target Connector\n";
            }

            string message = $"Elbow Count: {plan.ExpectedElbowPoints.Count}\n";

            for (int index = 0; index < plan.ExpectedElbowPoints.Count; index++)
            {
                message += $"Elbow {index + 1}: {FormatXyz(plan.ExpectedElbowPoints[index])}\n";
            }

            return message;
        }

        private static string FormatXyz(XYZ value)
        {
            if (value == null)
            {
                return "N/A";
            }

            return $"({value.X:F3}, {value.Y:F3}, {value.Z:F3})";
        }

        private static string FormatBool(bool value)
        {
            return value ? "Yes" : "No";
        }

        private static string FormatString(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "N/A" : value;
        }
    }
}
