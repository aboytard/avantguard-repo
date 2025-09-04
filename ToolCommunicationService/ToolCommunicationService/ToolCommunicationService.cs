using AMPServiceLib;
using AMPServiceLib.DataStructures;
using AMPServiceLib.Exceptions;
using AMPServiceLib.Setup;
using AMPServiceLib.Setup.Communication;
using AMPServiceLib.Setup.SharedData.Communication;
using AMPServiceLib.Setup.TighteningControl;
using AvantguardServiceInterfaces.Configuration;
using AvantguardServiceInterfaces.DataStructures.FWCheck;
using AvantguardServiceInterfaces.FWCheck;
using ConfigManagementServiceInterfaces.ConfigEntityManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ServiceInterfaces.DeviceStatus;
using ServiceInterfaces.SharedData.TighteningControl;
using ToolCommunicationService.Services;

namespace ToolCommunicationService
{
    public class ToolCommunicationService : AMPServiceBase
    {
        private ToolCommunicationServiceConfig lastConfig;
        private static readonly ToolCommunicationLogger loggerProvider = new();
        private static ILogger logger;
        private IDictionary<string, TighteningControlConsumer> tighteningConsumers;
        private FWCheckProvider fwCheckProvider;
        private StorageService storageService;
        private ConfigEntityManagementConsumer configEntityManagementConsumer;
        private CommunicationProvider communicationProvider;
        private DeviceStatusConsumer deviceStatusConsumer;

        public ToolCommunicationService(ServiceContext context) : base(context)
        {
            tighteningConsumers = new Dictionary<string, TighteningControlConsumer>();
            logger = loggerProvider.CreateLogger("ToolCommunicationService");
        }

        public override bool UseSimpleReconfiguration => false;
        protected override void Reconfigure(ServiceSetup serviceSetup)
        {
            ToolCommunicationServiceConfig config;
            try
            {
                config = serviceSetup.Configuration.ServiceInstanceConfiguration.ToObject<ToolCommunicationServiceConfig>();

                if (lastConfig == null)
                {
                    lastConfig = config;
                    WebHost = CreateHostBuilder(config.ListeningUrl, CreateWorkDir(), config.RequestTimeout, config.ReadTimeout, config.HighestCommunicationStartRevision).Build();
                    WebHost.Start();
                }

                fwCheckProvider = serviceSetup.InterfaceSetup.CreateSpecificInterfaceProvider<FWCheckProvider>(ServiceInterfaceDescriptors.Unaddressed);
                fwCheckProvider.CheckFWVersionRequestHandler += CheckFWVersionRequestHandler;

                configEntityManagementConsumer = serviceSetup.InterfaceSetup.CreateSpecificInterfaceConsumer<ConfigEntityManagementConsumer>();

                communicationProvider = serviceSetup.InterfaceSetup
                    .CreateSpecificInterfaceProvider<CommunicationProvider>(MessageReceivers.CreateDescriptors(MessageReceivers.FirmwareCheckServiceService));

                deviceStatusConsumer =
                    serviceSetup.InterfaceSetup.CreateSpecificInterfaceConsumer<DeviceStatusConsumer>();

                if (config.TighteningControls != null)
                {
                    foreach (var tighteningControl in config.TighteningControls)
                    {
                        tighteningConsumers[tighteningControl.ScrewdriverId] = serviceSetup.InterfaceSetup.CreateSpecificInterfaceConsumer<TighteningControlConsumer>(tighteningControl.Descriptors);
                        tighteningConsumers[tighteningControl.ScrewdriverId].ControlAvailabilityChangedEvent += (bool isAvailable, TighteningControllerInfos tighteningControllerInfos) =>
                        {
                            CheckController(tighteningControl.ScrewdriverId, isAvailable, tighteningControllerInfos);
                            return Task.CompletedTask;
                        };
                    }
                }

                ConfigureServices(config);

                InitOnReconfigure();
            }
            catch (Exception ex)
            {
                throw new InvalidConfigurationException($"Error trying to parse configuration: {ex.Message}", ex);
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            foreach (var pair in tighteningConsumers)
            {
                pair.Value.Dispose();
            }
        }

        protected IHost WebHost { get; private set; }
        protected static IHostBuilder CreateHostBuilder(string listeningUrl, string workDir, int requestTimeout, int readTimeout, int highestCommunicationStartRevision) =>
           Host.CreateDefaultBuilder(new string[0])
               .ConfigureWebHostDefaults(webBuilder =>
               {
                   webBuilder.UseSetting("keycloakUri", Environment.GetEnvironmentVariable("KEYCLOAK_URI", EnvironmentVariableTarget.Process));
                   webBuilder.UseSetting("workDir", workDir);
                   webBuilder.UseSetting("requestTimeout", requestTimeout.ToString());
                   webBuilder.UseSetting("readTimeout", readTimeout.ToString());
                   webBuilder.UseSetting("highestCommunicationStartRevision", highestCommunicationStartRevision.ToString());
                   webBuilder.UseUrls(listeningUrl);
                   webBuilder.UseStartup<Startup>();
               })
               .ConfigureLogging(loggingBuilder =>
               {
                   loggingBuilder.ClearProviders();
                   loggingBuilder.SetMinimumLevel(LogLevel.Debug);
                   loggingBuilder.AddProvider(loggerProvider);
               });

        private void ConfigureServices(ToolCommunicationServiceConfig config)
        {
            storageService = WebHost.Services.GetService<StorageService>();
            storageService.Init(WorkDir,
                config.FirmwareListFilename);

            var connectionCheckService = WebHost.Services.GetService<ConnectionCheckService>();
            connectionCheckService.Init(
                config.TighteningControls?
                    .Select(tc => (tc.ConnectionDetails, tc.ScrewdriverId))
                    .ToDictionary(pair => pair.ConnectionDetails, pair => pair.ScrewdriverId),
                config.Scanners,
                config.IoDevices,
                config.Printers,
                configEntityManagementConsumer,
                communicationProvider,
                deviceStatusConsumer);

            var getToolProgramsService = WebHost.Services.GetService<GetToolProgramsService>();
            getToolProgramsService.Init(configEntityManagementConsumer, tighteningConsumers);
        }

        private Task<ControllerFWCheckResult> CheckFWVersionRequestHandler(string controllerId)
        {
            return Task.FromResult(storageService.GetControllerFWCheck(controllerId));
        }

        private async void InitOnReconfigure()
        {
            foreach (var pair in tighteningConsumers)
            {
                try
                {
                    var (isAvailable, infos) = await pair.Value.GetControlAvailabilityAsync();
                    if (isAvailable)
                        CheckController(pair.Key, isAvailable, infos);
                }
                catch (Exception ex)
                {
                    logger.LogError($"Failed to check controller [{pair.Key}] info: {ex.Message}");
                }
            }
        }

        private async void CheckController(string controllerId, bool isAvailable, TighteningControllerInfos infos)
        {
            if (isAvailable &&
                infos != null)
                await storageService.CheckController(controllerId, isAvailable, infos);
            else
                storageService.SetControllerAvailability(controllerId, isAvailable);
        }
    }
}