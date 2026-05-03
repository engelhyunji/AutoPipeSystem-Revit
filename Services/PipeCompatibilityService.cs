using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;
using AutoPipeRoutingSystem.Models;

namespace AutoPipeRoutingSystem.Services
{
    public class PipeCompatibilityService
    {
        public PipeCompatibilityResult Validate(Document document, ConnectorPairCandidate pair)
        {
            Pipe sourcePipe = GetOwnerPipe(document, pair.SourceConnector);
            Pipe targetPipe = GetOwnerPipe(document, pair.TargetConnector);
            Pipe referencePipe = sourcePipe ?? targetPipe;

            var failures = new List<string>();

            string pipeTypeStatus = GetPipeTypeStatus(document, referencePipe, failures);
            string systemTypeStatus = GetSystemTypeStatus(document, referencePipe, failures);
            string levelStatus = GetLevelStatus(document, referencePipe, failures);
            string diameterStatus = GetDiameterStatus(referencePipe, failures);

            return new PipeCompatibilityResult
            {
                SystemTypeStatus = systemTypeStatus,
                PipeTypeStatus = pipeTypeStatus,
                LevelStatus = levelStatus,
                DiameterStatus = diameterStatus,
                ReadyForPipeCreate = failures.Count == 0,
                FailureReason = failures.Count == 0 ? "N/A" : string.Join("; ", failures)
            };
        }

        private static Pipe GetOwnerPipe(Document document, ConnectorInfo connector)
        {
            if (connector?.OwnerElementId == null)
            {
                return null;
            }

            return document.GetElement(connector.OwnerElementId) as Pipe;
        }

        private static string GetPipeTypeStatus(Document document, Pipe pipe, IList<string> failures)
        {
            if (pipe == null)
            {
                failures.Add("PipeType requires at least one Pipe owner");
                return "Failed - no Pipe owner";
            }

            PipeType pipeType = document.GetElement(pipe.GetTypeId()) as PipeType;
            if (pipeType == null)
            {
                failures.Add("Missing PipeType");
                return "Failed - missing PipeType";
            }

            return $"OK - {pipeType.Name}";
        }

        private static string GetSystemTypeStatus(Document document, Pipe pipe, IList<string> failures)
        {
            if (pipe?.MEPSystem == null)
            {
                failures.Add("Missing MEPSystem");
                return "Failed - missing MEPSystem";
            }

            Element systemType = document.GetElement(pipe.MEPSystem.GetTypeId());
            if (systemType == null)
            {
                failures.Add("Missing SystemType");
                return "Failed - missing SystemType";
            }

            return $"OK - {systemType.Name}";
        }

        private static string GetLevelStatus(Document document, Pipe pipe, IList<string> failures)
        {
            if (pipe == null)
            {
                failures.Add("Level requires at least one Pipe owner");
                return "Failed - no Pipe owner";
            }

            Level level = document.GetElement(pipe.LevelId) as Level;
            if (level == null)
            {
                failures.Add("Missing Level");
                return "Failed - missing Level";
            }

            return $"OK - {level.Name}";
        }

        private static string GetDiameterStatus(Pipe pipe, IList<string> failures)
        {
            if (pipe == null)
            {
                failures.Add("Diameter requires at least one Pipe owner");
                return "Failed - no Pipe owner";
            }

            Parameter diameterParameter = pipe.get_Parameter(BuiltInParameter.RBS_PIPE_DIAMETER_PARAM);
            if (diameterParameter == null || !diameterParameter.HasValue)
            {
                failures.Add("Missing Diameter");
                return "Failed - missing Diameter";
            }

            double diameterMillimeters = UnitUtils.ConvertFromInternalUnits(
                diameterParameter.AsDouble(),
                UnitTypeId.Millimeters);

            return $"OK - {diameterMillimeters:F3} mm";
        }
    }
}
