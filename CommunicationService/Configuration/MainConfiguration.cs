using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Collections.Generic;

namespace CommunicationService.Configuration
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class MainConfiguration
    {
        [JsonProperty(Required = Required.Always)]
        public string ListeningUrl { get; set; }

        [JsonProperty(Required = Required.Default)]
        public IEnumerable<string> ReceiverKeys { get; set; }
    }
}
