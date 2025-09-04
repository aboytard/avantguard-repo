using ModbusService.Configuration;
using ModbusServiceTests.Injected;
using ModbusServiceTests.Stubs;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ModbusServiceTests
{
    public class ModbusDeviceHandlerTests
    {
        private EventLoggingConsumerStub eventLoggingConsumer;
        private InjectedModbusDeviceHandler modbusDeviceHandler;

        [SetUp]
        public void Setup()
        {
            var config = new MainConfiguration
            {
                SlaveAddress = 1,
                LogEventOrigin = "UnitTest",
                PollingInterval = TimeSpan.FromSeconds(1)
            };
            eventLoggingConsumer = new EventLoggingConsumerStub();
            modbusDeviceHandler = new InjectedModbusDeviceHandler(config, eventLoggingConsumer);
        }

        [Test]
        public async Task SetOutputSignalTest()
        {
            await StartAndWaitModbusDeviceHandlerAsync();
            Assert.IsFalse(modbusDeviceHandler.ModbusMasterStub.GetCurrentOutputCoilState(10));
            Assert.IsTrue(await modbusDeviceHandler.SetOutputSignal(10, true));
            Assert.IsTrue(modbusDeviceHandler.ModbusMasterStub.GetCurrentOutputCoilState(10));
        }

        [Test]
        public async Task ListenForInputSignalTest()
        {
            var tcs = new TaskCompletionSource<bool>[] { new(), new() };
            var tcsIndex = 0;
            modbusDeviceHandler.ListenToInputSignal(11, state =>
            {
                tcs[tcsIndex].SetResult(state);
                tcsIndex++;
            });
            await StartAndWaitModbusDeviceHandlerAsync();
            modbusDeviceHandler.ModbusMasterStub.SetCurrentInputCoilState(11, true);

            Assert.IsFalse(await tcs[0].Task);
            Assert.IsTrue(await tcs[1].Task);
        }

        private async Task StartAndWaitModbusDeviceHandlerAsync()
        {
            _ = modbusDeviceHandler.Start();

            //Wait for connection establishment:
            var logEvent = await eventLoggingConsumer.GetNextLogEventAsync();
            Assert.AreEqual("ConnectionStatus", logEvent.EventType);
            Assert.IsTrue(logEvent.AlarmStatus);    //Initial event for disconnected
            logEvent = await eventLoggingConsumer.GetNextLogEventAsync();
            Assert.AreEqual("ConnectionStatus", logEvent.EventType);
            Assert.IsFalse(logEvent.AlarmStatus);   //Event for connected
        }
    }
}
