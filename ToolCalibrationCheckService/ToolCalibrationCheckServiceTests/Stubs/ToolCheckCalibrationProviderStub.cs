using AvantguardServiceInterfaces.DataStructures.ToolCheckCalibration;
using AvantguardServiceInterfaces.ToolCheckCalibration;

namespace ToolCheckCalibrationCheckServiceTests.Stubs
{
    public class ToolCheckCalibrationProviderStub : ToolCheckCalibrationProvider
    {
        public override async Task AskForToolCalibrationEventAsync(ToolCalibrationEventInfo toolCalibrationEventInfo)
        {
            await Task.CompletedTask;
            Console.WriteLine("AskForToolCalibrationEventAsync");
        }

        public override async Task PublishReinstateToolEventAsync(ToolCalibrationEventInfo toolCalibrationEventInfo)
        {
            await Task.CompletedTask;
            Console.WriteLine("PublishReinstateToolEventAsync");
        }

    }
}
