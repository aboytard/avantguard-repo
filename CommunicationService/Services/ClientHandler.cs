using AMPServiceLib.Setup.SharedData.Communication;
using Fleck;
using Newtonsoft.Json;
using System;
using System.Threading.Tasks;

namespace CommunicationService.Services
{
    public class ClientHandler
    {
        private readonly IWebSocketConnection socket;

        public ClientHandler(IWebSocketConnection socket)
        {
            this.socket = socket;
        }

        public async Task SendEvent(EventMessage webSocketMessage)
        {
            try
            {
                await socket.Send(JsonConvert.SerializeObject(webSocketMessage));
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to send message to client [{socket.ConnectionInfo.Host}]: {ex.Message}");
            }
        }
    }
}
