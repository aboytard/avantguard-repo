using CommunicationService;
using CommunicationService.Services;
using Fleck;
using System.Threading;
using System.Threading.Tasks;

namespace CommunicationServiceTests.TestClasses
{
    internal class TestFECommunication : FrontendCommunicationService
    {
        public TestFECommunication(string listeningUrl, NotifyAboutEventDelegate eventHandler) : base(listeningUrl, eventHandler)
        {
        }

        public AutoResetEvent Handle { get; set; }

        protected override async Task OnSocketMessage(string message, IWebSocketConnection socket)
        {
            await base.OnSocketMessage(message, socket);
        }
    }
}
