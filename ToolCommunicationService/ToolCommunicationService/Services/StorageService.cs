using AMPServiceLib;
using AMPServiceLib.Setup.SharedData;
using AvantguardServiceInterfaces.Configuration;
using AvantguardServiceInterfaces.DataStructures.FWCheck;
using Microsoft.Extensions.Logging;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCommunicationService.DataTypes;
using ToolCommunicationService.Interfaces;
using ToolCommunicationService.StorageProvider;

namespace ToolCommunicationService.Services
{
    public class StorageService
    {
        private readonly ILogger logger = Logging.Factory.CreateLogger<StorageService>();
        private IStorageProvider storageProvider;

        private readonly Dictionary<string, ControllerCheckItem> controllerFWCheckDictionary = new();

        private readonly Dictionary<ToolConnectionDetails, ControllerCheckItem> notConfiguredChecks = new();

        protected virtual IStorageProvider CreateStorageProvider(string path, string workingDir, ILogger logger) =>
            new SQLStorageProvider(path, workingDir, logger);

        public StorageService()
        {
        }

        public void Init(string workingDir, string initialFirmwareListPath)
        {
            if (string.IsNullOrEmpty(initialFirmwareListPath))
                throw new Exception("Firmware list path is not set");

            try
            {
                storageProvider = CreateStorageProvider(initialFirmwareListPath, workingDir, logger);

            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to initialize storage: {ex.Message}");
            }
        }

        public async Task<FirmwareVersionList> GetFirmwareList()
        {
            return await storageProvider.GetFirmwareList();
        }

        public async Task<IEnumerable<ControllerVersionItem>> GetAvailableFirmwareList(int systemTypeValue)
        {
            var tool = await storageProvider.GetToolCheckByToolSystemType(systemTypeValue);
            return tool.ControllerVersionItems.Where(version => version.ValidType == ValidTypeEnum.Valid);
        }

        public async Task CheckController(string controllerId, bool isAvailable, TighteningControllerInfos infos)
        {
            var toolCheck = await FindToolCheckForController(infos.ControllerSoftwareVersion, infos.SystemTypeValue, infos.SystemType, infos.ControllerType);
            if (toolCheck != null)
            {
                AddControllerCheck(controllerId, isAvailable, infos, toolCheck);
            }
            else
            {
                RemoveControllerCheck(controllerId);
            }
        }

        public ControllerFWCheckResult GetControllerFWCheck(string controllerId)
        {
            if (controllerFWCheckDictionary.ContainsKey(controllerId))
            {
                var controllerCheck = controllerFWCheckDictionary[controllerId];
                return new ControllerFWCheckResult
                {
                    Id = controllerId,
                    IsAvailable = controllerCheck.IsAvailable,
                    TighteningControllerInfos = controllerCheck.ControllerInfo,
                    Timestamp = controllerCheck.Timestamp,
                    ToolCheckDescription = controllerCheck.CheckItem?.Description ?? "Version not found",
                    Valid = controllerCheck.CheckItem?.ValidType ?? ValidTypeEnum.Unknown
                };
            }
            return null;
        }

        public void SetControllerAvailability(string controllerId, bool isAvailable)
        {
            var contains = controllerFWCheckDictionary.TryGetValue(controllerId, out var controllerCheck);
            if (contains)
            {
                controllerCheck.IsAvailable = isAvailable;
                controllerCheck.Timestamp = DateTime.Now;
                controllerFWCheckDictionary[controllerId] = controllerCheck;
            }
        }

        public ControllerFWCheckResultList GetCheckedControllers()
        {
            var all = new ControllerFWCheckResultList() { Controllers = new List<ControllerFWCheckResult>() };
            foreach (var id in controllerFWCheckDictionary.Keys)
            {
                all.Controllers.Add(GetControllerFWCheck(id));
            }
            return all;
        }

        public async Task UpdateFirmware(FirmwareVersionList firmwareList)
        {
            var toolChecks = new Dictionary<int, OPControllerToolCheck>();
            foreach (var fw in firmwareList.FirmwareList)
            {
                if (!toolChecks.ContainsKey(fw.SystemTypeValue))
                {
                    toolChecks[fw.SystemTypeValue] = fw;
                    var versions = fw.ControllerVersionItems?.Select(v => v.Version);
                    if (versions != null && versions.Count() != versions.Distinct().Count())
                        throw new NotUniqueVersionException($"Not unique version list for tool check [TypeValue {fw.SystemTypeValue}, TypeName={fw.SystemTypeName}]");
                }
                else
                    throw new NotUniqueToolCheckException($"Not unique tool check system type [{fw.SystemTypeValue}]");

            }
            await storageProvider.UpdateFirmware(toolChecks);
        }

        public ControllerCheckItem GetControllerCheck(string id)
        {

            controllerFWCheckDictionary.TryGetValue(id, out var check);

            return check;
        }

        protected void AddControllerCheck(string controllerId, bool isAvailable, TighteningControllerInfos infos, ControllerVersionItem checkItem)
        {
            controllerFWCheckDictionary[controllerId] = new ControllerCheckItem
            {
                IsAvailable = isAvailable,
                ControllerInfo = infos,
                CheckItem = checkItem,
                Timestamp = DateTime.Now
            };
        }

        protected void RemoveControllerCheck(string controllerId)
        {
            controllerFWCheckDictionary.Remove(controllerId);
        }

        public async Task<ControllerVersionItem> FindToolCheckForController(string firmwareVersion, int systemTypeValue, string systemType, string controllerType)
        {
            OPControllerToolCheck op = null;
            if (systemTypeValue >= 0)
            {
                op = await storageProvider.GetToolCheckByToolSystemType(systemTypeValue);
            }

            if (op == null && systemType != null)
            {
                op = await storageProvider.GetToolCheckByToolSystemType(systemType);
            }

            if ((op == null) && !string.IsNullOrEmpty(controllerType))
            {
                op = await storageProvider.GetToolCheckByToolName(controllerType);
            }

            if (op == null)
            {
                await storageProvider.GetToolCheckByToolSystemType(SystemTypeEnum.DefaultItem);
            }

            if (op != null)
            {
                logger.LogInformation("CheckControllerFirmwareVersion found controller type [version={firmwareVersion} systemType={systemType} type={type} toolnametype={toolname}].", firmwareVersion, systemTypeValue, systemType, controllerType);
                // Check at first only the invalid
                ControllerVersionItem t = op.CheckControllerFirmwareVersion(firmwareVersion, ValidTypeEnum.Invalid);
                if (t != null)
                    return t;
                // now check all
                t = op.CheckControllerFirmwareVersion(firmwareVersion, ValidTypeEnum.Unknown);
                if (t != null)
                    return t;
                logger.LogWarning("Dupport for version [{Version}] is not found.", firmwareVersion);
                return new ControllerVersionItem()
                {
                    Version = firmwareVersion,
                    ValidType = ValidTypeEnum.Unknown,
                    Enabled = op.Enabled
                };
            }

            logger.LogWarning("CheckControllerFirmwareVersion can not find controller type [version={firmwareVersion} systemType={systemType} type={type} toolnametype={toolname}].", firmwareVersion, systemTypeValue, systemType, controllerType);

            return null;
        }

    }
}
