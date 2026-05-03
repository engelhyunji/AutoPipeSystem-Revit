using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;

namespace AutoPipeRoutingSystem.Services
{
    public class PipeGeometryService
    {
        public Line GetLocationLine(Pipe pipe)
        {
            if (pipe == null)
            {
                throw new System.InvalidOperationException("선택한 요소가 Pipe가 아닙니다.");
            }

            if (pipe.Location is not LocationCurve locationCurve)
            {
                throw new System.InvalidOperationException("현재 Step 1은 선형 Pipe만 지원합니다.");
            }

            if (locationCurve.Curve is Line line)
            {
                return line;
            }

            throw new System.InvalidOperationException("현재 Step 1은 선형 Pipe만 지원합니다.");
        }

        public XYZ GetStartPoint(Pipe pipe)
        {
            return GetLocationLine(pipe).GetEndPoint(0);
        }

        public XYZ GetEndPoint(Pipe pipe)
        {
            return GetLocationLine(pipe).GetEndPoint(1);
        }

        public XYZ GetDirection(Pipe pipe)
        {
            return (GetEndPoint(pipe) - GetStartPoint(pipe)).Normalize();
        }
    }
}
