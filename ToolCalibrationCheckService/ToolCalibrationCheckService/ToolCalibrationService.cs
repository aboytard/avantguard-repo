using AMPServiceLib;
using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using AvantguardServiceInterfaces.ToolCheckCalibration;
using Microsoft.Extensions.Logging;
using ServiceInterfaces.Notifications;
using ToolCalibrationCheckService.CustomException;

namespace ToolCalibrationCheckService
{
    public class ToolCalibrationService : IDisposable
    {
        private readonly ILogger logger = Logging.Factory.CreateLogger<ToolCalibrationService>();
        private Dictionary<ServiceInterfaceDescriptors, TighteningControlConsumer> tighteningConsumerMapping;
        private Dictionary<ServiceInterfaceDescriptors, IEnumerable<string>> controllerStationsMapping;

        private ToolCheckCalibrationProvider toolCalibrationProvider;
        private CommunicationProvider communicationProvider;
        private NotificationServiceConsumer notificationServiceConsumer;

        private int waitStationTimeout;
        private Dictionary<string, CalibrationProcessor> calibrationProcessorMapping;

        public virtual void Init(ToolCheckCalibrationProvider toolCalibrationProvider,
            Dictionary<ServiceInterfaceDescriptors, TighteningControlConsumer> tighteningConsumerMapping,
            CommunicationProvider communicationProvider,
            NotificationServiceConsumer notificationServiceConsumer,
            Dictionary<ServiceInterfaceDescriptors, IEnumerable<string>> mapControllerStations,
            int waitStationTimeout)
        {
            try
            {
                this.toolCalibrationProvider = toolCalibrationProvider;
                this.tighteningConsumerMapping = tighteningConsumerMapping;
                this.communicationProvider = communicationProvider;
                this.notificationServiceConsumer = notificationServiceConsumer;
                this.controllerStationsMapping = mapControllerStations;
                this.waitStationTimeout = waitStationTimeout;
                calibrationProcessorMapping = new();
            }
            catch (Exception ex)
            {
                logger.LogError($"Failed to initialize ToolCalibrationService: {ex.Message}");
            }
        }

        public async Task StartCheck(ToolCalibrationInfos calibrationInfos, string equipmentIndex)
        {
            var descriptor = DuplicateContextHelper.GetDescriptorsForTighteningControl(equipmentIndex);
            if (!tighteningConsumerMapping.ContainsKey(descriptor))
                throw new NotPushedEquipmentException($"StartCalibration for not pushed equipment: ${equipmentIndex}");
            if (calibrationProcessorMapping.ContainsKey(equipmentIndex))
                throw new AlreadyStartedCalibrationException($"calibration already started with for the equipment: ${equipmentIndex}");
            try
            {
                var calibrationProcessor = new CalibrationProcessor(tighteningConsumerMapping[descriptor], communicationProvider, toolCalibrationProvider, 
                    notificationServiceConsumer, calibrationInfos, equipmentIndex, controllerStationsMapping[descriptor]);

                calibrationProcessor.OnCalibrationStopped += () =>
                {
                    calibrationProcessorMapping.Remove(equipmentIndex);
                };

                calibrationProcessorMapping.TryAdd(equipmentIndex, calibrationProcessor);

                await calibrationProcessor.PerformToolCheck(waitStationTimeout);
            }
            catch (Exception ex)
            {
                logger.LogError("StartCalibration {ip_port} with following Error: {errorMsg} ", equipmentIndex, ex.Message);
            }
        }

        public bool CheckIfProcessorStillRunning(string equipmentIndex)
        {
            return calibrationProcessorMapping.ContainsKey(equipmentIndex) &&
                !calibrationProcessorMapping[equipmentIndex].IsCalibrationFinished;
        }

        public async Task StopCheck(string equipmentIndex)
        {
            try
            { 
                if (calibrationProcessorMapping.ContainsKey(equipmentIndex))
                {
                    await calibrationProcessorMapping[equipmentIndex].StopCheck(null);
                }
            }
            catch (Exception ex)
            {
                logger.LogError("StopCalibration {ip_port} with following Error: {errorMsg} ", equipmentIndex, ex.Message);
            }
        }

        public bool GetCalibrationStatus(string equipmentIndex)
        {
            if(calibrationProcessorMapping.ContainsKey(equipmentIndex))
                return CheckIfProcessorStillRunning(equipmentIndex);
            return false;
        }

        public void Dispose()
        {
            if (communicationProvider != null)
                communicationProvider.Dispose();
            if (toolCalibrationProvider != null)
                toolCalibrationProvider.Dispose();
            if (calibrationProcessorMapping != null)
            {
                foreach (var kvp in calibrationProcessorMapping)
                    kvp.Value.Dispose();
            }
            if (tighteningConsumerMapping != null)
            {
                foreach (var kvp in tighteningConsumerMapping)
                    kvp.Value.Dispose();
            }
        }
    }
}
