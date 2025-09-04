using AvantguardServiceInterfaces.DataStructures.FWCheck;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ToolCommunicationService.DataTypes
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class FirmwareVersionList
    {
        [JsonProperty(Required = Required.Always)]
        public IList<OPControllerToolCheck> FirmwareList { get; set; }
    }
}
