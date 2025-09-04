using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ToolCommunicationService.Communication
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class ConnectionCheckFinishedData
    {
        [JsonProperty(Required = Required.Always)]
        public string CheckId { get; set; }

        [JsonProperty(Required = Required.Always)]
        public bool CheckResult { get; set; }
    }
}
