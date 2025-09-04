using Microsoft.Extensions.DependencyInjection;
using System;

namespace AspNetServiceLib.ServiceRegistration
{
    public interface IServiceRegistration
    {
        void RegisterServices(IServiceCollection services);
        void ConfigureServices(IServiceProvider serviceProvider);
    }
}
