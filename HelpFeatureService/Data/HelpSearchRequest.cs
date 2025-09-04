using AMPServiceLib.Attributes;
using ConfigManagementServiceInterfaces.DataTypes.RequestDetails;
using HelpFeatureService.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.ComponentModel;

namespace HelpFeatureService.Data
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    [ServiceInterfaceData(nameof(HelpSearchRequest))]
    public class HelpSearchRequest : EntitySearchRequest
    {
        [JsonProperty(Required = Required.Default, DefaultValueHandling = DefaultValueHandling.Include)]
        [DefaultValue(DefaultLanguage.English)]
        public string Language { get; set; } = DefaultLanguage.English;
    }
}
