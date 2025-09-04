using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData.Communication;
using CommunicationService;
using CommunicationService.Services;
using System.Collections.Generic;
using System.Linq;

namespace CommunicationServiceTests.TestClasses
{
    internal class TestBECommunication : BackendCommunicationService
    {
        public List<EventMessage> ReceivedMessages =>
            (consumers.Values.First() as CommunicationConsumerStub).ReceivedEvents;

        public List<EventMessage> ReceivedRequests =>
            (consumers.Values.First() as CommunicationConsumerStub).ReceivedRequests;

        public CommunicationConsumerStub CommunicationStub => consumers.Values.First() as CommunicationConsumerStub;

        public TestBECommunication(ServiceInterfaceSetup interfaceSetup, IEnumerable<string> receiverKeys, NotifyAboutEventDelegate notifyAboutEventDelegate) : base(interfaceSetup, receiverKeys, notifyAboutEventDelegate)
        {
        }

        protected override CommunicationConsumer CreateCommunicationConsumer(ServiceInterfaceSetup interfaceSetup, ServiceInterfaceDescriptors descriptors) =>
            new CommunicationConsumerStub();

    }
}
