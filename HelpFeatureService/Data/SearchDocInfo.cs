using Newtonsoft.Json.Serialization;
using Newtonsoft.Json;

namespace HelpFeatureService.Data
{        
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class SearchDocInfo
    {
        [JsonProperty(Required = Required.Default)]
        public string Title { get; set; }

        [JsonProperty(Required = Required.Default)]
        public string Filename { get; set; }

        [JsonProperty(Required = Required.Default)]
        public string Language { get; set; }
    }
}
