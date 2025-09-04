using AMPServiceLib.DataStructures;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Collections.Generic;

namespace ModbusService.Configuration
{
    //what to send to one modbus device
    //this structure should be used/created for one WORD
    //because 1 word has unique pair of Consumer/Provider and so each word will have unique IOSignalDescriptors
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class IOSignalConfiguration
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        //SAMS - point to controller (line, station, controller)
        //Avantguard - should points to equipment (ip_port) + some word 
        [JsonProperty(Required = Required.Always)]
        public ServiceInterfaceDescriptors IOSignalDescriptors { get; set; }

        [JsonProperty(Required = Required.Default)]
        public IEnumerable<IOSignalMappingConfiguration> InputSignals { get; set; }

        [JsonProperty(Required = Required.Default)]
        public IEnumerable<IOSignalMappingConfiguration> OutputSignals { get; set; }
    }
}
