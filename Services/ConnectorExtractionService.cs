using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;
using AutoPipeRoutingSystem.Models;

namespace AutoPipeRoutingSystem.Services
{
    public class ConnectorExtractionService
    {
        public IList<ConnectorInfo> GetConnectors(Element element)
        {
            var connectors = new List<ConnectorInfo>();
            ConnectorSet connectorSet = GetConnectorSet(element);

            if (connectorSet == null)
            {
                return connectors;
            }

            int index = 0;
            foreach (Connector connector in connectorSet)
            {
                if (connector == null)
                {
                    continue;
                }

                Element owner = connector.Owner;

                connectors.Add(new ConnectorInfo
                {
                    Index = index,
                    OwnerElementId = owner?.Id,
                    OwnerElementType = owner?.GetType().Name,
                    OwnerCategoryName = owner?.Category?.Name,
                    OwnerName = owner?.Name,
                    Origin = connector.Origin,
                    Direction = connector.CoordinateSystem?.BasisZ
                });
                index++;
            }

            return connectors;
        }

        public bool HasConnectors(Element element)
        {
            return GetConnectors(element).Count > 0;
        }

        private static ConnectorSet GetConnectorSet(Element element)
        {
            if (element is Pipe pipe)
            {
                return pipe.ConnectorManager?.Connectors;
            }

            if (element is FamilyInstance familyInstance)
            {
                return familyInstance.MEPModel?.ConnectorManager?.Connectors;
            }

            return null;
        }
    }
}
