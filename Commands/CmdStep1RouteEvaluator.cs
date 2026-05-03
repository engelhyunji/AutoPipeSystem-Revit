using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using AutoPipeRoutingSystem.Models;
using AutoPipeRoutingSystem.SelectionFilters;
using AutoPipeRoutingSystem.Services;

namespace AutoPipeRoutingSystem.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class CmdStep1RouteEvaluator : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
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
                        "AutoPipeRoutingSystem - Route Evaluation Debug",
                        "Source Pipe와 Target Pipe가 같습니다. 서로 다른 Pipe를 선택하세요.");
                    return Result.Cancelled;
                }

                var geometryService = new PipeGeometryService();
                var evaluationService = new RouteEvaluationService(geometryService);

                RouteEvaluationResult result = evaluationService.Evaluate(document, sourceElement, targetElement);

                TaskDialog.Show(
                    "AutoPipeRoutingSystem - Route Evaluation Debug",
                    BuildDebugMessage(result));

                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (System.InvalidOperationException ex)
            {
                TaskDialog.Show("AutoPipeRoutingSystem - Route Evaluation Debug", ex.Message);
                return Result.Failed;
            }
            catch (System.Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        private static string BuildDebugMessage(RouteEvaluationResult result)
        {
            return
                "[Line Analysis]\n" +
                $"Candidates: {result.Candidates.Count}\n" +
                $"Best Score: {FormatDouble(result.BestCandidate?.Score)}\n" +
                $"Source Start XYZ: {FormatXyz(result.SourceStartPoint)}\n" +
                $"Source End XYZ: {FormatXyz(result.SourceEndPoint)}\n" +
                $"Source Direction: {FormatXyz(result.SourceDirection)}\n" +
                $"Target Start XYZ: {FormatXyz(result.TargetStartPoint)}\n" +
                $"Target End XYZ: {FormatXyz(result.TargetEndPoint)}\n" +
                $"Target Direction: {FormatXyz(result.TargetDirection)}\n" +
                $"Dot Product: {FormatLineDouble(result, result.DotProduct)}\n" +
                $"Cross Product: {FormatXyz(result.CrossProduct)}\n" +
                $"Best Pair: {FormatString(result.BestConnectionPairName)}\n" +
                $"Source Point: {FormatXyz(result.BestConnectionSourcePoint)}\n" +
                $"Target Point: {FormatXyz(result.BestConnectionTargetPoint)}\n" +
                $"Distance: {FormatLineDistance(result, result.Distance, result.DistanceMillimeters)}\n" +
                $"Z Difference: {FormatLineDistance(result, result.ZDifference, result.ZDifferenceMillimeters)}\n" +
                $"Direction Relation: {FormatString(result.DirectionRelation)}\n" +
                $"Height Relation: {FormatString(result.HeightRelation)}\n\n" +
                "[Connector Analysis]\n" +
                $"Source Connector Count: {result.SourceConnectors.Count}\n" +
                $"Target Connector Count: {result.TargetConnectors.Count}\n" +
                $"Best Connector Pair: Source #{result.BestConnectorPair.SourceConnector.Index} -> Target #{result.BestConnectorPair.TargetConnector.Index}\n" +
                $"Source Owner ElementId: {result.BestConnectorPair.SourceConnector.OwnerElementId}\n" +
                $"Target Owner ElementId: {result.BestConnectorPair.TargetConnector.OwnerElementId}\n" +
                $"Source Connector Origin: {FormatXyz(result.BestConnectorPair.SourceConnector.Origin)}\n" +
                $"Source Connector Direction: {FormatXyz(result.BestConnectorPair.SourceConnector.Direction)}\n" +
                $"Target Connector Origin: {FormatXyz(result.BestConnectorPair.TargetConnector.Origin)}\n" +
                $"Target Connector Direction: {FormatXyz(result.BestConnectorPair.TargetConnector.Direction)}\n" +
                $"Connector Distance: {result.BestConnectorPair.Distance:F3} ft / {result.BestConnectorPair.DistanceMillimeters:F3} mm\n" +
                $"Connector Z Difference: {result.BestConnectorPair.ZDifference:F3} ft / {result.BestConnectorPair.ZDifferenceMillimeters:F3} mm\n" +
                $"Connector Direction Dot Product: {result.BestConnectorPair.DotProduct:F3}\n" +
                $"Connector Direction Cross Product: {FormatXyz(result.BestConnectorPair.CrossProduct)}\n\n" +
                "[Connection Type]\n" +
                $"Source Owner Type: {FormatString(result.BestConnectorPair.SourceOwnerType)}\n" +
                $"Target Owner Type: {FormatString(result.BestConnectorPair.TargetOwnerType)}\n" +
                $"Source Owner Category: {FormatString(result.BestConnectorPair.SourceOwnerCategoryName)}\n" +
                $"Target Owner Category: {FormatString(result.BestConnectorPair.TargetOwnerCategoryName)}\n" +
                $"Source Owner Name: {FormatString(result.BestConnectorPair.SourceOwnerName)}\n" +
                $"Target Owner Name: {FormatString(result.BestConnectorPair.TargetOwnerName)}\n" +
                $"Connection Pair Kind: {result.BestConnectorPair.PairKind}\n\n" +
                "[Right Basis Preview]\n" +
                $"Forward: {FormatXyz(result.RightBasis.Forward)}\n" +
                $"Up: {FormatXyz(result.RightBasis.Up)}\n" +
                $"Right: {FormatXyz(result.RightBasis.Right)}\n" +
                $"Right Basis Mode: {FormatString(result.RightBasis.RightBasisMode)}\n" +
                $"Right Basis Reason: {FormatString(result.RightBasis.RightBasisReason)}\n" +
                $"Right Offset: {result.RightOffsetMillimeters:F0}mm\n" +
                $"P0 Source Connector Origin: {FormatXyz(result.RightPreviewP0)}\n" +
                $"P1 Source + RightOffset: {FormatXyz(result.RightPreviewP1)}";
        }

        private static string FormatXyz(XYZ value)
        {
            if (value == null)
            {
                return "N/A";
            }

            return $"({value.X:F3}, {value.Y:F3}, {value.Z:F3})";
        }

        private static string FormatDouble(double? value)
        {
            return value.HasValue ? value.Value.ToString("F3") : "N/A";
        }

        private static string FormatLineDouble(RouteEvaluationResult result, double value)
        {
            return result.HasLineAnalysis ? value.ToString("F3") : "N/A";
        }

        private static string FormatLineDistance(RouteEvaluationResult result, double feet, double millimeters)
        {
            return result.HasLineAnalysis ? $"{feet:F3} ft / {millimeters:F3} mm" : "N/A";
        }

        private static string FormatString(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "N/A" : value;
        }
    }
}
