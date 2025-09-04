using AMPServiceLib;
using AMPServiceLib.DataStructures;
using AMPServiceLib.Setup;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.EventLogging;
using AMPServiceLib.Setup.SharedData.Communication;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardServiceInterfaces.Configuration;
using AvantguardServiceInterfaces.ToolCheckCalibration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ServiceInterfaces.Notifications;

namespace ToolCalibrationCheckService
{
    public class ToolCalibrationManagerService : AMPServiceBase
    {
        private readonly ILogger logger = Logging.Factory.CreateLogger<ToolCalibrationManagerService>();

        public override bool UseSimpleReconfiguration => true;

        protected IHost WebHost { get; private set; }

        private ToolCalibrationService toolCalibrationService;

        protected EventLoggingConsumer eventLoggingConsumer;

        public ToolCalibrationManagerService(ServiceContext context) : base(context)
        {
        }

        public static IHostBuilder CreateHostBuilder(string listeningUrl, string workDir) =>
            Host.CreateDefaultBuilder(new string[0])
             .ConfigureWebHostDefaults(webBuilder =>
             {
                 webBuilder.UseUrls(listeningUrl);
                 webBuilder.UseStartup<Startup>();
             })
             .ConfigureLogging(loggingBuilder =>
             {
                 loggingBuilder.ClearProviders();
                 loggingBuilder.SetMinimumLevel(LogLevel.Debug);
                 loggingBuilder.AddProvider(new ToolCalibrationLogger());
             });

        protected virtual EventLoggingConsumer CreateEventLoggingConsumer(ServiceSetup setup)
            => setup.InterfaceSetup.CreateSpecificInterfaceConsumer<EventLoggingConsumer>(default);

        protected override void Reconfigure(ServiceSetup serviceSetup)
        {
            ToolCalibrationServiceConfig config;
            try
            {
                config = serviceSetup.Configuration.ServiceInstanceConfiguration.ToObject<ToolCalibrationServiceConfig>();
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message, ex);
                return;
            }

            WebHost = CreateHostBuilder(config.ListeningUrl, CreateWorkDir()).Build();
            eventLoggingConsumer = CreateEventLoggingConsumer(serviceSetup);

            var tighteningConsumerMapping = new Dictionary<ServiceInterfaceDescriptors, TighteningControlConsumer>();
            var mapControllerStations = new Dictionary<ServiceInterfaceDescriptors, IEnumerable<string>>();
            foreach (var mappedToolStations in config.MapControllerStations)
            {
                var tighteningDescriptor = DuplicateContextHelper.GetDescriptorsForTighteningControl(mappedToolStations.EquipmentIndex);
                var tighteningConsumer = CreateSpecificInterfaceConsumer<TighteningControlConsumer>(serviceSetup, tighteningDescriptor);
                tighteningConsumerMapping.TryAdd(tighteningDescriptor, tighteningConsumer);
                mapControllerStations.TryAdd(tighteningDescriptor, mappedToolStations.AttachedStationIds);
            }

            var toolCalibrationProvider = serviceSetup.InterfaceSetup.CreateSpecificInterfaceProvider<ToolCheckCalibrationProvider>();

            var communicationProvider = serviceSetup.InterfaceSetup.CreateSpecificInterfaceProvider<CommunicationProvider>(MessageReceivers.CreateDescriptors(MessageReceivers.ToolCalibrationCheckService));

            var notificationServiceConsumer = serviceSetup.InterfaceSetup
                    .CreateSpecificInterfaceConsumer<NotificationServiceConsumer>(ServiceInterfaceDescriptors.Unaddressed);

            SetupToolCalibrationService(toolCalibrationProvider, tighteningConsumerMapping, communicationProvider, notificationServiceConsumer, mapControllerStations, config.CalibrationStationTimeout);
            WebHost.Start();
        }

        private void SetupToolCalibrationService(ToolCheckCalibrationProvider toolCalibrationProvider, Dictionary<ServiceInterfaceDescriptors, TighteningControlConsumer> tighteningConsumerMapping, 
            CommunicationProvider communicationProvider, NotificationServiceConsumer notificationServiceConsumer, Dictionary<ServiceInterfaceDescriptors, IEnumerable<string>> mapControllerStations, int waitStationTimeout)
        {
            toolCalibrationService = WebHost.Services.GetService<ToolCalibrationService>();
            toolCalibrationService?.Init(toolCalibrationProvider, tighteningConsumerMapping, communicationProvider, notificationServiceConsumer, mapControllerStations, waitStationTimeout);        
        }

        protected virtual T CreateSpecificInterfaceConsumer<T>(ServiceSetup serviceSetup, ServiceInterfaceDescriptors descriptors)
            where T : ISpecificServiceInterfaceConsumer, new()
            => serviceSetup.InterfaceSetup.CreateSpecificInterfaceConsumer<T>(descriptors);

        public override void Dispose()
        {
            toolCalibrationService.Dispose();
            WebHost?.Dispose();
            eventLoggingConsumer?.Dispose();
            base.Dispose();
        }
    }
}
