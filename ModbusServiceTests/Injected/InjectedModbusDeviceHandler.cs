using AMPServiceLib.Setup.EventLogging;
using ModbusService;
using ModbusService.Configuration;
using ModbusServiceTests.Stubs;
using NModbus;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace ModbusServiceTests.Injected
{
    public class InjectedModbusDeviceHandler : ModbusDeviceHandler
    {
        public ModbusMasterStub ModbusMasterStub { get; } = new ModbusMasterStub();

        public InjectedModbusDeviceHandler(MainConfiguration config, EventLoggingConsumer eventLoggingConsumer)
            : base(config, eventLoggingConsumer)
        {
        }

        protected override IModbusMaster CreateModbusMaster(TcpClient tcpClient) => ModbusMasterStub;

        protected override TcpClient CreateTcpClient() => null;

        protected override Task ConnectClientAsync(TcpClient modbusClient) => Task.CompletedTask;
    }
}
