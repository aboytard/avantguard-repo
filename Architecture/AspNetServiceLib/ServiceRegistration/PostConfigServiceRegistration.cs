using Microsoft.Extensions.DependencyInjection;
using System;

namespace AspNetServiceLib.ServiceRegistration
{
    public class PostConfigServiceRegistration<TService, TServiceImpl> : IServiceRegistration
        where TService : class
        where TServiceImpl : class, TService
    {
        private readonly Action<TServiceImpl> configService;

        public PostConfigServiceRegistration(Action<TServiceImpl> configService)
        {
            this.configService = configService;
        }

        public void RegisterServices(IServiceCollection services)
        {
            services.AddSingleton<TService, TServiceImpl>();
        }

        public void ConfigureServices(IServiceProvider serviceProvider)
        {
            var service = (TServiceImpl)serviceProvider.GetRequiredService<TService>();
            configService(service);
        }
    }
}
