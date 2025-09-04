using AvantguardServiceInterfaces.DataStructures.FWCheck;
using Newtonsoft.Json;
using ToolCommunicationService.DataTypes;
using ToolCommunicationService.Interfaces;

namespace ToolCommunicationServiceTests.TestClasses
{
    internal class TestStorageProvider : IStorageProvider
    {
        private List<OPControllerToolCheck> toolChecks;
        public TestStorageProvider(string initialFirmwareListPath)
        {
            toolChecks = JsonConvert.DeserializeObject<List<OPControllerToolCheck>>(File.ReadAllText(initialFirmwareListPath));
        }

        public Task<FirmwareVersionList> GetFirmwareList()
        {
            return Task.FromResult(new FirmwareVersionList { FirmwareList = toolChecks });
        }

        public Task<OPControllerToolCheck> GetToolCheckByToolName(string toolname)
        {
            return Task.FromResult(toolChecks.FirstOrDefault(tc => tc.ToolTypeName == toolname));
        }

        public Task<OPControllerToolCheck> GetToolCheckByToolSystemType(int systemTypeValue)
        {
            return Task.FromResult(toolChecks.FirstOrDefault(tc => tc.SystemTypeValue == systemTypeValue));
        }

        public Task<OPControllerToolCheck> GetToolCheckByToolSystemType(string type)
        {
            return Task.FromResult(toolChecks.FirstOrDefault(tc => tc.SystemTypeName == type));
        }

        public Task<OPControllerToolCheck> GetToolCheckByToolSystemType(SystemTypeEnum typeEnum)
        {
            return Task.FromResult(toolChecks.FirstOrDefault(tc => tc.SystemType == typeEnum));
        }

        public Task UpdateFirmware(Dictionary<int, OPControllerToolCheck> firmwares)
        {
            throw new NotImplementedException();
        }
    }
}
