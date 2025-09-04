using AMPServiceLib;
using AMPServiceLib.DataStructures;
using AMPServiceLib.Exceptions;
using AMPServiceLib.Setup;
using AvantguardServiceInterfaces.Configuration;
using AvantguardSharedData.Utils;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;

namespace HelpFeatureService
{
    public class HelpSearchManagerService : AMPServiceBase
    {
        private readonly ILogger logger = Logging.Factory.CreateLogger<HelpSearchManagerService>();

        public static string PathToManualDocumentation { get; private set; }

        public override bool UseSimpleReconfiguration => true;

        protected IHost WebHost { get; private set; }
        private HelpService _helpSearchService;

        public HelpSearchManagerService(ServiceContext context) : base(context)
        {
        }

        public override void Dispose()
        {
            WebHost?.Dispose();
            base.Dispose();
        }

        public static IHostBuilder CreateHostBuilder(string listeningUrl, string workDir) =>
        Host.CreateDefaultBuilder(new string[0])
         .ConfigureWebHostDefaults(webBuilder =>
         {
             webBuilder.UseSetting("workDir", workDir);
             webBuilder.UseUrls(listeningUrl);
             webBuilder.UseStartup<Startup>();
         })
         .ConfigureLogging(loggingBuilder =>
         {
             loggingBuilder.ClearProviders();
             loggingBuilder.SetMinimumLevel(LogLevel.Debug);
             loggingBuilder.AddProvider(new HelpSearchLogger());
         });

        protected override void Reconfigure(ServiceSetup serviceSetup)
        {
            HelpServiceConfig config;
            try
            {
                config = serviceSetup.Configuration.ServiceInstanceConfiguration.ToObject<HelpServiceConfig>();
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message, ex);
                return;
            }
            if (string.IsNullOrEmpty(config!.ListeningUrl))
            {
                throw new InvalidConfigurationException("Missing config parameter 'listeningUrl'.");
            }

            try
            {
                PathToManualDocumentation = RegistryHelper.GetInstallationRegistryValue("InstallPath") + config.HtmlRelativePath;
            }
            catch (Exception ex)
            {
                logger.LogWarning($"Failed to get installation path from registry: {ex.Message}");
            }

            WebHost = CreateHostBuilder(config.ListeningUrl, CreateWorkDir()).Build();

            SetupDocumentationService();
            WebHost.Start();
        }

        private void SetupDocumentationService()
        {
            _helpSearchService = WebHost.Services.GetService<HelpService>();
            _helpSearchService.Init(CreateWorkDir());
        }
    }
}

