using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup;
using AMPServiceLib.Setup.SharedData.Communication;
using CommunicationService;
using CommunicationService.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CommunicationServiceTests.TestClasses
{
    internal class TestCommunicationService : CommunicationService.CommunicationService
    {
        public List<EventMessage> ReceivedMessages { get; set; } = new();
        public List<EventMessage> SentByBEMessages => ((TestBECommunication)backendCommunication).ReceivedMessages;
        public List<EventMessage> ReceivedByBERequests => ((TestBECommunication)backendCommunication).ReceivedRequests;
        public CommunicationConsumerStub CommunicationStub => ((TestBECommunication)backendCommunication).CommunicationStub;

        public TestCommunicationService(ServiceContext context) : base(context)
        {

        }

        protected override async Task HandleEvent(EventMessage eventMessage)
        {
            ReceivedMessages.Add(eventMessage);
            await base.HandleEvent(eventMessage);
        }

        protected override BackendCommunicationService CreateBackendCommunicationService(ServiceInterfaceSetup interfaceSetup,
            IEnumerable<string> receiverKeys,
            NotifyAboutEventDelegate notifyAboutEventDelegate) => new TestBECommunication(interfaceSetup,
                receiverKeys, HandleEvent);

        protected override FrontendCommunicationService CreateFrontendCommunicationService(string listeningUrl,
            NotifyAboutEventDelegate eventHandler) => new TestFECommunication(listeningUrl, HandleEvent);
    }
}
