using Microsoft.Extensions.DependencyInjection;
using System;

namespace AspNetServiceLib.ServiceRegistration
{
    public class SimpleServiceRegistration<TService, TServiceImpl> : IServiceRegistration
        where TService : class
        where TServiceImpl : class, TService
    {
        public void RegisterServices(IServiceCollection services)
        {
            services.AddSingleton<TService, TServiceImpl>();
        }

        public virtual void ConfigureServices(IServiceProvider serviceProvider)
        {
        }
    }
}
