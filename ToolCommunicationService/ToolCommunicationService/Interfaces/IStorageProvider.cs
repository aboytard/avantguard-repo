using AvantguardServiceInterfaces.DataStructures.FWCheck;
using ToolCommunicationService.DataTypes;

namespace ToolCommunicationService.Interfaces
{
    public interface IStorageProvider
    {
        Task<FirmwareVersionList> GetFirmwareList();

        Task<OPControllerToolCheck> GetToolCheckByToolSystemType(int systemTypeValue);

        Task<OPControllerToolCheck> GetToolCheckByToolSystemType(string type);

        Task<OPControllerToolCheck> GetToolCheckByToolName(string toolname);

        Task<OPControllerToolCheck> GetToolCheckByToolSystemType(SystemTypeEnum typeEnum);

        Task UpdateFirmware(Dictionary<int, OPControllerToolCheck> firmwares);
    }
}
