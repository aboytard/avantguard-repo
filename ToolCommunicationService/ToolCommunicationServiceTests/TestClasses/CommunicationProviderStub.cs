using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData.Communication;

namespace ToolCommunicationServiceTests.TestClasses
{
    internal class CommunicationProviderStub : CommunicationProvider
    {
        public List<EventMessage> PublishedMessages { get; set; } = new();

        public override Task PublishCommunicationEventAsync(EventMessage eventMessage, CancellationToken ct = default)
        {
            PublishedMessages.Add(eventMessage);

            return Task.CompletedTask;
        }

        public async Task ImmitateCommand(EventMessage commandMessage)
        {
            await (SendCommunicationEventHandler?.Invoke(commandMessage) ?? Task.CompletedTask);
        }
    }
}
