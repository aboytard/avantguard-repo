using AMPServiceLib;
using AMPServiceLib.Setup.EventLogging;
using Microsoft.Extensions.Logging;
using ModbusService.Configuration;
using ModbusService.Utils;
using NModbus;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace ModbusService
{
    public class ModbusDeviceHandler : IDisposable
    {
        private readonly CancellationTokenSource cts = new CancellationTokenSource();
        private readonly byte slaveAddress;
        private readonly MainConfiguration config;
        private readonly EventLoggingConsumer eventLoggingConsumer;
        private readonly Dictionary<ushort, List<InputSignalChangedHandlerDelegate>> inputSignalListeners;
        private readonly ILogger logger = Logging.Factory.CreateLogger<ModbusDeviceHandler>();
        private IModbusMaster modbusMaster;

        public delegate void InputSignalChangedHandlerDelegate(bool state);

        public ModbusDeviceHandler(MainConfiguration config, EventLoggingConsumer eventLoggingConsumer)
        {
            this.config = config;
            this.eventLoggingConsumer = eventLoggingConsumer;
            inputSignalListeners = new Dictionary<ushort, List<InputSignalChangedHandlerDelegate>>();
            slaveAddress = config.SlaveAddress;
        }

        public void Dispose()
        {
            cts.Cancel();
            cts.Dispose();
        }

        public async Task<bool> SetOutputSignal(ushort address, bool state)
        {
            var modbusMaster = this.modbusMaster;
            if (modbusMaster == null)
            {
                logger.LogError("Output signal at address [{address}] to status {state} cannot be set, " +
                    "because connection to Modbus device is not established.", address, state);
                return false;
            }

            try
            {
                logger.LogDebug("Setting single coil at address [{address}] to status {state}.", address, state);
                await modbusMaster.WriteSingleCoilAsync(slaveAddress, address, state);
                return true;
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "Setting single coil at address [{address}] to status {state} failed due to broken connection.",
                    address, state);
                return false;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Setting single coil at address [{address}] to status {state} failed: {error}",
                    address, state, ex.Message);
                return false;
            }
        }

        public void ListenToInputSignal(ushort address, InputSignalChangedHandlerDelegate handler)
        {
            if (modbusMaster != null)
            {
                throw new ArgumentException("Listeners can only be registered before starting the handler.");
            }

            if (!inputSignalListeners.TryGetValue(address, out var handlers))
            {
                handlers = new List<InputSignalChangedHandlerDelegate>();
                inputSignalListeners.Add(address, handlers);
            }
            handlers.Add(handler);
        }

        public async Task Start()
        {
            var ct = cts.Token;
            await PublishConnectionStatusAsync(false, ct);  //Publish initial connection status

            while (!ct.IsCancellationRequested)
            {
                var connectionEstablished = false;
                try
                {
                    logger.LogInformation("Connecting to Modbus device...");
                    using (var modbusClient = CreateTcpClient())
                    using (ct.Register(() => modbusClient.Close()))
                    using (modbusMaster = CreateModbusMaster(modbusClient))
                    {
                        await ConnectClientAsync(modbusClient);
                        logger.LogInformation("Connection to Modbus device has been established!");
                        connectionEstablished = true;
                        await PublishConnectionStatusAsync(true, ct);
                        //Poll inputs forever:
                        await PollingLoopAsync(modbusMaster, ct);
                    }
                }
                catch (OperationCanceledException) { /* Ignore */ }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Exception in Modbus connection loop: {error}", ex.Message);
                }
                finally
                {
                    modbusMaster = null;
                    if (connectionEstablished)
                    {
                        logger.LogError("Lost connection to Modbus device.");
                        await PublishConnectionStatusAsync(false, ct);
                    }
                    else
                    {
                        logger.LogError("Connection to Modbus device could not be established.");
                    }
                }

                try
                {
                    if (!ct.IsCancellationRequested)
                    {
                        await Task.Delay(config.ReconnectDelay, ct);
                    }
                }
                catch { /* Ignore */ }
            }

            logger.LogInformation("Modbus connection loop stopped.");
        }

        protected virtual IModbusMaster CreateModbusMaster(TcpClient tcpClient)
            => new ModbusFactory().CreateMaster(tcpClient);

        protected virtual TcpClient CreateTcpClient() => new TcpClient();

        protected virtual async Task ConnectClientAsync(TcpClient modbusClient)
            => await modbusClient.ConnectAsync(config.IPAddress, config.Port);

        private async Task PollingLoopAsync(IModbusMaster modbusMaster, CancellationToken ct)
        {
            var addressRanges = AddressRanges.GetInputAddressRanges(inputSignalListeners.Keys).ToList();
            var previousInputBlocks = new bool[addressRanges.Count][];

            while (!ct.IsCancellationRequested)
            {
                var blockIndex = 0;
                foreach (var (startAddress, amount) in addressRanges)
                {
                    var newInputs = await modbusMaster.ReadCoilsAsync(slaveAddress, startAddress, amount);
                    var previousInputs = previousInputBlocks[blockIndex];
                    ProcessInputSignalChanges(startAddress, newInputs, previousInputs);
                    previousInputBlocks[blockIndex] = newInputs;
                    blockIndex++;
                }

                await Task.Delay(config.PollingInterval, ct);
            }
        }

        private void ProcessInputSignalChanges(ushort startAddress, bool[] newInputs, bool[] previousInputs)
        {
            Debug.Assert(previousInputs == null || newInputs.Length == previousInputs.Length);
            for (var index = 0; index < newInputs.Length; index++)
            {
                if (newInputs[index] != previousInputs?[index])
                {
                    //Input changed, invoke listeners for this address:
                    if (inputSignalListeners.TryGetValue((ushort)(startAddress + index), out var handlers))
                    {
                        foreach (var handler in handlers)
                        {
                            handler?.Invoke(newInputs[index]);
                        }
                    }
                }
            }
        }

        private async Task PublishConnectionStatusAsync(bool isConnected, CancellationToken ct)
        {
            try
            {
                if (eventLoggingConsumer != null)
                {
                    await eventLoggingConsumer.AddLogEventAsync(new LogEvent
                    {
                        Origin = config.LogEventOrigin,
                        Level = isConnected ? LogEvent.LevelEnum.Info : LogEvent.LevelEnum.Error,
                        Timestamp = DateTime.Now,
                        EventType = "ConnectionStatus",
                        AlarmStatus = !isConnected,
                        Message = isConnected
                            ? "Connection to Modbus device has been established."
                            : "Connection to Modbus device not established."
                    }, ct);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send connection status message to event logging: {error}", ex.Message);
            }
        }
    }
}
