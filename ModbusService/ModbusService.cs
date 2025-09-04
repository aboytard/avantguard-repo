using AMPServiceLib;
using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup;
using AMPServiceLib.Setup.EventLogging;
using AMPServiceLib.Setup.IOSignal;
using ModbusService.Configuration;
using System.Collections.Generic;

namespace ModbusService
{
    public class ModbusService : AMPServiceBase
    {
        private EventLoggingConsumer eventLoggingConsumer;
        private ModbusDeviceHandler modbusDeviceHandler;
        private List<IOSignalHandler> ioSignalHandlers;

        public override bool UseSimpleReconfiguration => true;

        public ModbusService(ServiceContext context) : base(context)
        {
        }

        public override void Dispose()
        {
            if (ioSignalHandlers != null)
            {
                foreach (var ioSignalHandler in ioSignalHandlers)
                {
                    ioSignalHandler.Dispose();
                }
            }

            ioSignalHandlers = null;
            modbusDeviceHandler?.Dispose();
            modbusDeviceHandler = null;
            base.Dispose();
        }

        protected override void Reconfigure(ServiceSetup serviceSetup)
        {
            var config = serviceSetup.Configuration.ServiceInstanceConfiguration.ToObject<MainConfiguration>();
            eventLoggingConsumer = serviceSetup.InterfaceSetup.CreateSpecificInterfaceConsumer<EventLoggingConsumer>();

            modbusDeviceHandler = new ModbusDeviceHandler(config, eventLoggingConsumer);

            ioSignalHandlers = new List<IOSignalHandler>();
            foreach (var ioSignal in config.IOSignals)
            {
                var provider = serviceSetup.InterfaceSetup.CreateSpecificInterfaceProvider<IOSignalProvider>(ioSignal.IOSignalDescriptors);
                ioSignalHandlers.Add(new IOSignalHandler(ioSignal, provider, modbusDeviceHandler));
            }

            _ = modbusDeviceHandler.Start();
        }
    }
}
