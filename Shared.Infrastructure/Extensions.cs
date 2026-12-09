using OweMe.Shared.Abstractions.Api;
using OweMe.Shared.Abstractions.Contexts;
using OweMe.Shared.Abstractions.Time;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using OweMe.Shared.Infrastructure.Api;
using OweMe.Shared.Infrastructure.Auth;
using OweMe.Shared.Infrastructure.Contexts;
using OweMe.Shared.Infrastructure.Currency;
using OweMe.Shared.Infrastructure.Errors;
using OweMe.Shared.Infrastructure.Events;
using OweMe.Shared.Infrastructure.Kernel;
using OweMe.Shared.Infrastructure.Messages;
using OweMe.Shared.Infrastructure.Modules;
using OweMe.Shared.Infrastructure.S3;
using OweMe.Shared.Infrastructure.Services;
using OweMe.Shared.Infrastructure.Swagger;
using OweMe.Shared.Infrastructure.Time;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("OweMe.Bootstrapper")]
namespace OweMe.Shared.Infrastructure;

internal static class Extensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddErrorHandling();
        services.AddSingleton<IClock, Clock>();
        services.AddHostedService<AppInitializer>();

        services.AddSingleton<IModuleSerializer, JsonModuleSerializer>();

        services.AddScoped<IContext>(sp =>
        {
            var httpContext = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
            return httpContext switch
            {
                null => Context.Empty,
                not null => new Context(httpContext)
            };
        });

        services.AddRouting(options =>
        {
            options.LowercaseUrls = true; 
        });

        services.AddTransient(typeof(IRequestHandler<,>), typeof(MediatRMessageBridge<,>));
        services.AddTransient(typeof(IRequestHandler<>), typeof(MediatRVoidMessageBridge<>));
        services.AddTransient(typeof(INotificationHandler<>), typeof(MediatRNotificationBridge<>));

        services.AddDomainEvents();

        services.AddS3();
        services.AddCurrency();

        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

        services.AddCors();

        services.AddControllers()
            .ConfigureApplicationPartManager(manager =>
            {
                manager.FeatureProviders.Add(new InternalControllerFeatureProvider());
            });

        services.AddAuth();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.QrTokenGenerate, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.User.Identity?.Name ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.QrTokenRedeem, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.User.Identity?.Name ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        services.AddSwaggerGen(swagger =>
        {
            swagger.CustomSchemaIds(x => x.FullName);
            swagger.SchemaFilter<StringValueObjectSchemaFilter>();
        });

        return services;
    }

    public static WebApplication UseInfrastructure(this WebApplication app)
    {
        app.UseErrorHandling();
        app.UseHttpsRedirection();

        app.UseCors();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapControllers();
        app.MapGet("/", static context => context.Response.WriteAsync("OweMeApi"));

        return app;
    }

    public static T GetOptions<T>(this IServiceCollection services, string sectionName)
        where T : new()
    {
        using var provider = services.BuildServiceProvider();
        var configuration = provider.GetRequiredService<IConfiguration>();

        var options = new T();
        configuration.GetSection(sectionName).Bind(options);

        return options;
    }
}
