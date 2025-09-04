using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using ToolCommunicationService.DataTypes;

namespace ToolCommunicationService.Communication
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class ConnectionCheckEventData
    {
        [JsonProperty(Required = Required.Always)]
        public Guid Id { get; set; }

        [JsonProperty(Required = Required.Always)]
        public ToolConnectionCheckResult ConnectionCheck { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string CheckId { get; set; }
    }
}
