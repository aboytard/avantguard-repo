using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using AvantguardServiceInterfaces.ToolCheckCalibration;
using AvantguardWorkflowEngineTests.Stubs;
using ServiceInterfaces.Notifications;
using ToolCalibrationCheckService;

namespace ToolCalibrationCheckServiceTests.Stubs
{
    public class CalibrationProcessorStub : CalibrationProcessor
    {
        public AvantguardTighteningControlConsumerStub TighteningControlConsumerStub { get; set; }
        public ToolCalibrationInfos ToolCalibrationInfos { get; set; }
        private int stationTimeout = 200;

        public CalibrationProcessorStub(TighteningControlConsumer tighteningControlConsumer, CommunicationProvider communicationProvider, 
            ToolCheckCalibrationProvider toolCalibrationProvider,
            NotificationServiceConsumer notificationServiceConsumer,
            ToolCalibrationInfos toolCalibrationInfos, string equipmentIndex, IEnumerable<string> stationNames) 
            : base(tighteningControlConsumer, communicationProvider, toolCalibrationProvider, 
                  notificationServiceConsumer, toolCalibrationInfos, equipmentIndex, stationNames)
        {
            calibrationTighteningActionId = 1;
        }

        public ulong? CalibrationTighteningActionId => calibrationTighteningActionId;

        public async Task PerformCalibrationStub(bool stationHoldingTool)
        {
            _ = this.PerformToolCheck(stationTimeout);
            if (!stationHoldingTool)
                await Task.Delay(200);
            else
            {
                stationWaitCancellationToken.Cancel();
                var toolCalibrationCommandInfo = new ToolCalibrationCommandInfo()
                { 
                    ToolDescriptor = TighteningControlConsumerStub.Descriptors,
                    StationName = "1_1"
                };
                _ = HandleStartToolCheck(toolCalibrationCommandInfo);
            }
        }
    }
}
