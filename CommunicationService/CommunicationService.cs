using AMPServiceLib;
using AMPServiceLib.DataStructures;
using AMPServiceLib.Exceptions;
using AMPServiceLib.Setup;
using AMPServiceLib.Setup.SharedData.Communication;
using CommunicationService.Configuration;
using CommunicationService.Services;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CommunicationService
{
    public delegate Task NotifyAboutEventDelegate(EventMessage eventMEssage);

    public class CommunicationService : AMPServiceBase
    {
        private readonly ILogger logger = Logging.Factory.CreateLogger<CommunicationService>();
        protected FrontendCommunicationService frontendCommunication;
        protected BackendCommunicationService backendCommunication;
        public override bool UseSimpleReconfiguration => true;

        public CommunicationService(ServiceContext context) : base(context)
        {
        }

        protected virtual BackendCommunicationService CreateBackendCommunicationService(ServiceInterfaceSetup interfaceSetup,
            IEnumerable<string> receiverKeys,
            NotifyAboutEventDelegate notifyAboutEventDelegate) => new BackendCommunicationService(interfaceSetup,
                receiverKeys, HandleEvent);

        protected virtual FrontendCommunicationService CreateFrontendCommunicationService(string listeningUrl,
            NotifyAboutEventDelegate eventHandler) => new FrontendCommunicationService(listeningUrl, HandleEvent);

        protected override void Reconfigure(ServiceSetup serviceSetup)
        {
            try
            {
                var config = serviceSetup.Configuration.ServiceInstanceConfiguration.ToObject<MainConfiguration>();

                backendCommunication = CreateBackendCommunicationService(serviceSetup.InterfaceSetup,
                    config.ReceiverKeys, HandleEvent);

                frontendCommunication = CreateFrontendCommunicationService(config.ListeningUrl, HandleEvent);
            }
            catch (Exception ex)
            {
                throw new InvalidConfigurationException($"Failed to process service configuration: [{ex.Message}]");
            }
        }

        protected virtual async Task HandleEvent(EventMessage eventMessage)
        {
            try
            {
                await frontendCommunication.SendEventMessage(eventMessage);
                if (string.IsNullOrEmpty(eventMessage.Reference))
                {
                    await backendCommunication.SendEventMessage(eventMessage);
                }
                else
                {
                    var reply = await backendCommunication.SendRequest(eventMessage);
                    await frontendCommunication.SendEventMessage(reply);
                    await backendCommunication.SendEventMessage(reply);
                }
            }
            catch (Exception ex)
            {
                logger.LogError("Failed to handle message [{eventMessage}]: [{exceptionMessage}]", eventMessage, ex.Message);
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            frontendCommunication.Dispose();
            backendCommunication.Dispose();
        }
    }
}