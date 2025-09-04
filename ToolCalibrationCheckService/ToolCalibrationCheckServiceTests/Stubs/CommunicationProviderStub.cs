using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData.Communication;

namespace ToolCheckCalibrationCheckServiceTests.Stubs
{
    public class CommunicationProviderStub: CommunicationProvider
    {
        public async override Task PublishCommunicationEventAsync(EventMessage eventMessage, CancellationToken ct = default)
        {
            await Task.CompletedTask;
            Console.WriteLine("PublishCommunicationEventAsync");
        }
    }
}
