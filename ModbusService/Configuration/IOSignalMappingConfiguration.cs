using AMPServiceLib.Setup.SharedData;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.ComponentModel;

namespace ModbusService.Configuration
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class IOSignalMappingConfiguration
    {
        //offset from bit 0. Start with 0, not from 1 like IOSignalAddress
        //If I want to address 5th bit in 5th word (4 words before) (word = 8 bits) this will be 4 + 4 * 8 = 36
        [JsonProperty(Required = Required.Always)]
        public ushort ModbusAddress { get; set; }

        //for ModbusAddress this will be 5
        [JsonProperty(Required = Required.Always)]
        public IOSignalAddress SignalAddress { get; set; }

        [JsonProperty(Required = Required.Default)]
        [Description("Only relevant for inputs.")]
        public TimeSpan? DebounceTime { get; set; }
    }
}
