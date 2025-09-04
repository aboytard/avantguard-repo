using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AspNetServiceLib.ServiceRegistration
{
    public class AggregateServiceRegistration : IServiceRegistration
    {
        private readonly List<IServiceRegistration> serviceRegistrations;

        public AggregateServiceRegistration(IEnumerable<IServiceRegistration> serviceRegistrations)
        {
            this.serviceRegistrations = serviceRegistrations.ToList();
        }

        public void RegisterServices(IServiceCollection services)
        {
            foreach (var serviceRegistration in serviceRegistrations)
            {
                serviceRegistration.RegisterServices(services);
            }
        }

        public void ConfigureServices(IServiceProvider serviceProvider)
        {
            foreach (var serviceRegistration in serviceRegistrations)
            {
                serviceRegistration.ConfigureServices(serviceProvider);
            }
        }
    }
}
