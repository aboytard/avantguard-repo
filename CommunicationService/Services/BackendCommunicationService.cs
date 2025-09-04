using AMPServiceLib;
using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData.Communication;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CommunicationService.Services
{
    public class BackendCommunicationService : IDisposable
    {
        protected readonly ILogger logger = Logging.Factory.CreateLogger<BackendCommunicationService>();
        protected readonly Dictionary<string, CommunicationConsumer> consumers = new();
        private readonly NotifyAboutEventDelegate eventHandler;

        public BackendCommunicationService(ServiceInterfaceSetup interfaceSetup,
            IEnumerable<string> receiverKeys,
            NotifyAboutEventDelegate notifyAboutEventDelegate)
        {
            foreach (var key in receiverKeys)
            {
                var descriptors = MessageReceivers.CreateDescriptors(key);
                var consumer = CreateCommunicationConsumer(interfaceSetup, descriptors);
                consumer.CommunicationEventHandler += CommunicationConsumer_CommunicationEventHandler;
                consumers[key] = consumer;
            }
            eventHandler = notifyAboutEventDelegate;
        }

        protected virtual CommunicationConsumer CreateCommunicationConsumer(ServiceInterfaceSetup interfaceSetup, ServiceInterfaceDescriptors descriptors) =>
            interfaceSetup.CreateSpecificInterfaceConsumer<CommunicationConsumer>(descriptors);

        public void Dispose()
        {
            var descriptors = consumers.Select(p => p.Key);
            foreach (var d in descriptors)
            {
                consumers[d].CommunicationEventHandler -= CommunicationConsumer_CommunicationEventHandler;
                consumers[d].Dispose();
            }
        }

        protected IEnumerable<string> GetRecepientsList(EventMessage message)
        {
            if (!message.Header.Receivers.Any())
                return consumers.Keys;

            var result = consumers.Keys.Intersect(message.Header.Receivers);
            if (!result.Any())
            {
                throw new ArgumentException("No recepients found!");
            }
            else if (result.Count() != message.Header.Receivers.Count())
            {
                var unknown = message.Header.Receivers.Except(result);
                logger.LogWarning("Unknown receivers: [{unknownReceivers)}]", string.Join(", ", unknown));
            }

            return result;
        }

        public virtual async Task SendEventMessage(EventMessage message)
        {
            if (message.Header.Receivers.SequenceEqual(new string[] { MessageReceivers.FrontEnd }))
                return;
            foreach (var key in GetRecepientsList(message))
            {
                if (key == message.Header.Sender)
                    continue;
                await consumers[key].SendCommunicationEventAsync(message);
            }
        }

        public async Task<EventMessage> SendRequest(EventMessage message)
        {
            if (message.Header.Receivers.Count() != 1)            
                throw new ArgumentException("Request with multiple receivers is not supported");            

            try
            {
                var receiver = message.Header.Receivers.First();

                if (!consumers.ContainsKey(receiver))
                    throw new ArgumentException($"Unknown receiver {receiver}");

                return await consumers[receiver].SendCommunicationRequestAsync(message);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send request: {exMessage}", ex.Message);
                return null;
            }
        }

        private async Task CommunicationConsumer_CommunicationEventHandler(EventMessage eventMessage)
        {
            logger.LogInformation("[{eventMessageHeaderSubject}] from [{eventMessageHeaderSender}] for [{eventMessageHeaderReceivers}]", eventMessage.Header.Subject, eventMessage.Header.Sender, string.Join(", ", eventMessage.Header.Receivers));

            await eventHandler?.Invoke(eventMessage);
        }
    }
}
