using AMPServiceLib;
using AMPServiceLib.Setup.IOSignal;
using AMPServiceLib.Setup.SharedData;
using IOSignalSequenceLib;
using Microsoft.Extensions.Logging;
using ModbusService.Configuration;
using ModbusService.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

namespace ModbusService
{
    public class IOSignalHandler : IDisposable
    {
        private readonly string id;
        private readonly IOSignalProvider ioSignalProvider;
        private readonly SequenceEngine sequenceEngine;
        private readonly ModbusDeviceHandler modbusDeviceHandler;
        private readonly Dictionary<IOSignalAddress, ushort> outputSignalMapping;
        private readonly Dictionary<IOSignalAddress, bool> currentStatus = new Dictionary<IOSignalAddress, bool>();
        private readonly Dictionary<IOSignalAddress, InputDebouncer> debouncers = new Dictionary<IOSignalAddress, InputDebouncer>();
        private readonly ILogger logger = Logging.Factory.CreateLogger<IOSignalHandler>();

        public IOSignalHandler(IOSignalConfiguration config, IOSignalProvider ioSignalProvider, ModbusDeviceHandler modbusDeviceHandler)
        {
            id = config.Id;
            this.ioSignalProvider = ioSignalProvider;
            sequenceEngine = new SequenceEngine(ioSignalProvider);
            this.modbusDeviceHandler = modbusDeviceHandler;

            ioSignalProvider.GetCurrentSignalRequestHandler = ProcessGetCurrentSignalRequest;
            ioSignalProvider.SetSignalRequestHandler = ProcessSetSignalRequest;
            ioSignalProvider.SetSignalSequenceRequestHandler = (address, sequence) => sequenceEngine.StartSequence(address, sequence);
            ioSignalProvider.StopSignalSequenceRequestHandler = address => sequenceEngine.StopSequence(address);

            outputSignalMapping = config.OutputSignals.ToDictionary(s => s.SignalAddress, s => s.ModbusAddress);

            foreach (var inputSignal in config.InputSignals)
            {
                var signalAddress = inputSignal.SignalAddress;
                if (inputSignal.DebounceTime.HasValue)
                {
                    debouncers.Add(signalAddress, new InputDebouncer(inputSignal.DebounceTime.Value,
                        state => PublishInputSignalChange(signalAddress, state)));
                }
                modbusDeviceHandler.ListenToInputSignal(inputSignal.ModbusAddress,
                    state => ProcessInputSignalChange(signalAddress, state));
            }
        }

        public void Dispose()
        {
            publishSignalChangeActionBlock.Complete();
        }

        private readonly ActionBlock<Func<Task>> publishSignalChangeActionBlock = new ActionBlock<Func<Task>>(async action => await action());

        private void ProcessInputSignalChange(IOSignalAddress signalAddress, bool state)
        {
            currentStatus[signalAddress] = state;
            if (debouncers.TryGetValue(signalAddress, out var debouncer))
            {
                _ = debouncer.Debounce(state);
            }
            else
            {
                PublishInputSignalChange(signalAddress, state);
            }
        }

        private void PublishInputSignalChange(IOSignalAddress signalAddress, bool state)
        {
            logger.LogDebug("[{id}]: Input for signal address [{signalAddress}] changed to {state}.", id, signalAddress, state);

            //Use action block to publish async signal changes in the right order while at the same time 
            //passing control back to the calling method immediately:
            publishSignalChangeActionBlock.Post(async () =>
            {
                try
                {
                    await ioSignalProvider.PublishSignalChangeEventAsync(signalAddress, state);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "[{id}]: Failed to publish signal change event for signal address [{signalAddress}] to {state}: {error}",
                        id, signalAddress, state, ex.Message);
                }
            });
        }

        private Task<bool?> ProcessGetCurrentSignalRequest(IOSignalAddress signalAddress)
        {
            if (currentStatus.TryGetValue(signalAddress, out var state))
            {
                return Task.FromResult((bool?)state);
            }
            return Task.FromResult((bool?)null);
        }

        private async Task<bool> ProcessSetSignalRequest(IOSignalAddress signalAddress, bool statusToBeSet)
        {
            logger.LogDebug("[{id}]: Setting output signal address [{signalAddress}] to {state}.", id, signalAddress, statusToBeSet);
            if (outputSignalMapping.TryGetValue(signalAddress, out var modbusAddress))
            {
                return await modbusDeviceHandler.SetOutputSignal(modbusAddress, statusToBeSet);
            }
            return false;
        }
    }
}
