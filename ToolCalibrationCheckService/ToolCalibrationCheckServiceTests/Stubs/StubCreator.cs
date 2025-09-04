using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using AvantguardWorkflowEngineTests.Stubs;
using ToolCheckCalibrationCheckServiceTests.Stubs;
using WorkflowEngineTests.Stubs;

namespace ToolCalibrationCheckServiceTests.Stubs
{
    public static class StubCreator
    {
        public static CalibrationProcessorStub CreateCalibrationProcessorStub(ToolCalibrationInfos calibrationInfos, string equipmentIndex, IEnumerable<string> stationNames)
        {
            var tighteningControlConsumerStub = CreateTighteningConsumerStub();
            var communicationProviderStub = new CommunicationProviderStub();
            var toolCheckCalibrationProviderStub = new ToolCheckCalibrationProviderStub();
            var notificationServiceConsumer = new NotificationServiceConsumerStub();
            var stub = new CalibrationProcessorStub(tighteningControlConsumerStub, communicationProviderStub, toolCheckCalibrationProviderStub, notificationServiceConsumer, calibrationInfos, equipmentIndex, stationNames);
            stub.TighteningControlConsumerStub = tighteningControlConsumerStub;
            return stub;
        }

        public static AvantguardTighteningControlConsumerStub CreateTighteningConsumerStub()
        {
            var tighteningControlConsumerStub = new AvantguardTighteningControlConsumerStub();
            tighteningControlConsumerStub?.Initialize(new ServiceInterfaceConsumerStub(default));
            tighteningControlConsumerStub!.ActionId = 1;
            return tighteningControlConsumerStub;
        }
    }
}
