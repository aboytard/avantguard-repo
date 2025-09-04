using AvantguardServiceInterfaces.DataStructures.FWCheck;

namespace ToolCommunicationServiceTests
{
    internal class Helper
    {
        public static ControllerVersionItem CreateVersion(string version, ValidTypeEnum validType, bool enabled, bool checkPartial)
        {
            return new ControllerVersionItem
            {
                Version = version,
                ValidType = validType,
                Enabled = enabled,
                CheckPartialString = checkPartial
            };
        }

        public static OPControllerToolCheck CreateToolCheck(SystemTypeEnum type, string toolTypeName, int typeValue, string typeName, bool enabled, List<ControllerVersionItem> versions)
        {
            return new OPControllerToolCheck
            {
                SystemType = type,
                ToolTypeName = toolTypeName,
                SystemTypeValue = typeValue,
                Enabled = enabled,
                SystemTypeName = typeName,
                ControllerVersionItems = versions
            };
        }
    }
}
