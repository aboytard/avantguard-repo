using AMPServiceLib;
using AMPServiceLib.Setup.SharedData.Communication;
using Fleck;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CommunicationService.Services
{
    public class FrontendCommunicationService : IDisposable
    {
        protected readonly ILogger logger = Logging.Factory.CreateLogger<FrontendCommunicationService>();
        private readonly IWebSocketServer server;
        private readonly IDictionary<IWebSocketConnection, ClientHandler> clients;
        private readonly SemaphoreSlim mutex = new SemaphoreSlim(1);

        private readonly NotifyAboutEventDelegate eventHandler;

        public FrontendCommunicationService(string listeningUrl, NotifyAboutEventDelegate eventHandler)
        {
            this.eventHandler = eventHandler;
            server = new WebSocketServer(listeningUrl)
            {
                RestartAfterListenError = true
            };
            clients = new Dictionary<IWebSocketConnection, ClientHandler>();

            Start();
        }

        public void Start()
        {
            server.Start(socket =>
            {
                socket.OnOpen = () => OnSocketOpened(socket);
                socket.OnClose = () => OnSocketClosed(socket);
                socket.OnError = (ex) => OnSocketError(socket , ex);
                socket.OnMessage = async message => await OnSocketMessage(message, socket);
            });
        }

        private void OnSocketOpened(IWebSocketConnection socket)
        {
            logger.LogInformation("Client on host [{socketConnectionInfoHost}] connected.", socket.ConnectionInfo.Host);
            mutex.Wait();
            clients.Add(socket, new ClientHandler(socket));
            mutex.Release();
        }

        private void OnSocketClosed(IWebSocketConnection socket)
        {
            logger.LogInformation("Client on host [{socketConnectionInfoHost}] disconnected.", socket.ConnectionInfo.Host);
            mutex.Wait();
            clients.Remove(socket);
            mutex.Release();
        }

        private void OnSocketError(IWebSocketConnection socket, Exception ex)
        {
            logger.LogError("Error for socket: {socketConnectionInfoHost} : {exMessage}", socket.ConnectionInfo.Host, ex.Message);
            OnSocketClosed(socket);
        }

        protected virtual async Task OnSocketMessage(string message, IWebSocketConnection socket)
        {
            logger.LogInformation($"Message received!");
            EventMessage webSocketMessage;
            try
            {
                webSocketMessage = JsonConvert.DeserializeObject<EventMessage>(message);

                await eventHandler.Invoke(webSocketMessage);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to handle message [{message}]", message);
                return;
            }
        }

        public void Dispose()
        {
            try
            {
                server?.Dispose();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to dispose server: {error}", ex.Message);
            }
        }

        public async Task SendEventMessage(EventMessage eventMessage)
        {
            if (eventMessage.Header.Receivers.Any() &&
                !eventMessage.Header.Receivers.Contains(MessageReceivers.FrontEnd) ||
                eventMessage.Header.Sender == MessageReceivers.FrontEnd)
                return;

            logger.LogInformation("Sending event {eventMessageHeaderSubject} from {eventMessageHeaderSender}", eventMessage.Header.Subject, eventMessage.Header.Sender);

            try
            {
                await mutex.WaitAsync();
                if (clients.Any())
                {
                    foreach (var h in clients.Values)
                    {
                        await h.SendEvent(eventMessage);
                    }
                }
                else
                {
                    logger.LogWarning($"No clients registered!");
                }
            }
            finally
            {
                mutex.Release();
            }
        }
    }
}
