using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData.Communication;
using AMPServiceLib.Setup.SpecificServiceInterfaceMessage;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CommunicationServiceTests.TestClasses
{
    internal class CommunicationConsumerStub : CommunicationConsumer
    {
        private readonly string key;
        public CommunicationConsumerStub()
        {
            key = CommunicationTests.TestReceiverKey;
        }

        public List<EventMessage> ReceivedEvents { get; set; } = new();
        public List<EventMessage> ReceivedRequests { get; set; } = new();

        public override Task SendCommunicationEventAsync(EventMessage eventMessage, CancellationToken ct = default)
        {
            ReceivedEvents.Add(eventMessage);
            return Task.CompletedTask;
        }

        public override Task<EventMessage> SendCommunicationRequestAsync(EventMessage request, CancellationToken ct = default)
        {
            ReceivedRequests.Add(request);
            var reply = new EventMessage
            {
                Header = new MessageHeader
                {
                    Sender = key,
                    Subject = request.Header.Subject,
                    Receivers = new[] { request.Header.Sender }
                },
                Reference = request.Reference
            };
            return Task.FromResult(reply);
        }

        public async Task SimulateBackendEventReceived(EventMessage eventMessage)
        {
            await ReceivedCommunicationEvent(new ServiceMessage(
                new CommunicationEventMessage
                {
                    MessageRevision = 1,
                    EventMessage = eventMessage
                }
                .PrepareJson())
            );
        }
    }
}
