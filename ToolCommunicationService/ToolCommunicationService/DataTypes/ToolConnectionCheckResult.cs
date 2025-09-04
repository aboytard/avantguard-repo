using AvantguardServiceInterfaces.DataStructures.FWCheck;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace ToolCommunicationService.DataTypes
{
    public enum Availability
    {
        Invalid, Unavailable, Available
    };

    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class ToolConnectionCheckResult
    {
        [JsonProperty(Required = Required.Always)]
        [JsonConverter(typeof(StringEnumConverter))]
        public Availability Availability { get; set; }

        [JsonProperty(Required = Required.Always)]
        [JsonConverter(typeof(StringEnumConverter))]
        public ValidTypeEnum Validity { get; set; }

        [JsonProperty(Required = Required.Default)]
        public string FirmwareVersion { get; set; }

        [JsonProperty(Required = Required.Always)]
        public bool IsConfigured { get; set; }

        [JsonProperty(Required = Required.Default)]
        public DateTime? LastSuccesfullCheck { get; set; }
    }
}
