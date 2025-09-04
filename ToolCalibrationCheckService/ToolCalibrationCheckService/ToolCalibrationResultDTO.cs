using AMPServiceLib.Setup.SharedData;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ToolCalibrationCheckService
{
    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class ToolCalibrationResultDTO
    {
        [JsonProperty(Required = Required.Default)]
        public DateTime DateTime { get; set; }

        [JsonProperty(Required = Required.Default)]
        public TighteningDetails TighteningDetails { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string TighteningProgramId { get; set; } 

        [JsonProperty(Required = Required.Always)]
        public string EquipmentIndex { get; set; }

        public ToolCalibrationResultDTO(TighteningResult tighteningResult, string equipmentIndex)
        {
            this.DateTime = tighteningResult.ResultTimestamp;
            this.EquipmentIndex = equipmentIndex;
            this.TighteningDetails = new TighteningDetails(tighteningResult.SpindleTighteningResults.First());
            this.TighteningProgramId = tighteningResult.TighteningProgramId;
        }
    }

    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class TighteningDetails
    {
        public TighteningDetails(SpindleTighteningResult spindleTighteningResult)
        {
            this.TorqueUnit = spindleTighteningResult.TorqueUnit;
            this.AngleUnit = spindleTighteningResult.AngleUnit;
            this.SpindleStatus = spindleTighteningResult.SpindleStatus;
            this.Angle = spindleTighteningResult.Angle;
            this.Torque = spindleTighteningResult.Torque;
        }

        [JsonProperty(Required = Required.Always)]
        public TighteningValueUnit TorqueUnit { get; set; }

        [JsonProperty(Required = Required.Always)]
        public double Torque { get; set; }

        [JsonProperty(Required = Required.Always)]
        public TighteningValueUnit AngleUnit { get; set; }

        [JsonProperty(Required = Required.Always)]
        public double Angle { get; set; }

        [JsonProperty(Required = Required.Default)]
        public TighteningResultStatusEnum SpindleStatus { get; set; }
    }

    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class ToolCalibrationActiontDTO
    {
        [JsonProperty(Required = Required.Always)]
        public string EquipmentIndex { get; set; }
    }

    [JsonObject(NamingStrategyType = typeof(CamelCaseNamingStrategy))]
    public class ToolConnectionStateChangedDTO
    {
        [JsonProperty(Required = Required.Always)]
        public string EquipmentIndex { get; set; }
    }
}
