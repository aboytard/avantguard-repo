using ConfigBackendService.Attributes;
using KeycloakSupport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using ToolCommunicationService.Services;

namespace ToolCommunicationService
{
    internal class Startup
    {
        IConfiguration configuration;
        public Startup(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        [Obfuscation(Exclude = true)]
        public void ConfigureServices(IServiceCollection services)
        {
            var keycloakUri = configuration.GetValue<string>("keycloakUri");

            services.AddControllers().AddNewtonsoftJson();
            services.AddSingleton<StorageService, StorageService>();
            services.AddSingleton<ConnectionCheckService, ConnectionCheckService>();
            services.AddSingleton<GetToolProgramsService, GetToolProgramsService>();
            services.AddKeycloakSupport(keycloakUri, "amp", "config-ui").AddScoped<EntityOperationsExceptionFilterAttribute>();

            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = string.Empty;
                options.LogoutPath = string.Empty;
                options.AccessDeniedPath = string.Empty;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
            });

            services.AddSwaggerGen(c =>
            {
                c.EnableAnnotations();
            });
        }

        [Obfuscation(Exclude = true)]
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseExceptionHandler(appError =>
            {
                appError.Run(context =>
                {
                    var contextFeature = context.Features.Get<IExceptionHandlerFeature>();
                    if (contextFeature != null)
                    {
                        var errorInfo = new List<string>();
                        errorInfo.Add("Got it!");
                        var ex = contextFeature.Error;
                        errorInfo.Add("Exception Message:");
                        errorInfo.Add(ex.Message);
                        if (ex.Source != null)
                        {
                            errorInfo.Add("Exception Source:");
                            errorInfo.Add(ex.Source);
                        }
                        if (ex.StackTrace != null)
                        {
                            errorInfo.Add("Exception StackTrace:");
                            errorInfo.Add(ex.StackTrace);
                        }
                        //here at least we can read error...
                    }

                    return Task.CompletedTask;
                });
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });

            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "ConfigBackendService API V1");
            });
        }
    }
}
