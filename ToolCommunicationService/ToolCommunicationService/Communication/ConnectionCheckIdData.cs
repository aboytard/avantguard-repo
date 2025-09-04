using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ToolCommunicationService.Communication
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class ConnectionCheckIdData
    {
        [JsonProperty(Required = Required.Always)]
        public string CheckId { get; set; }
    }
}
