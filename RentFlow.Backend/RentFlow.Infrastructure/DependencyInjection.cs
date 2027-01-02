using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RentFlow.Application.Abstractions;
using RentFlow.Domain.Entities.Identity;
using RentFlow.Infrastructure.Common;
using RentFlow.Infrastructure.Database;
using RentFlow.Infrastructure.Database.Seeders;
using RentFlow.Infrastructure.Pdf;
using RentFlow.Infrastructure.Persistence;
using RentFlow.Shared.Constants;
using RentFlow.Shared.Options;

namespace RentFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment env)
    {
        // Typed ConnectionStrings + validation
        services.AddOptions<ConnectionStringsOptions>()
            .Bind(configuration.GetSection(ConnectionStringsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // DbContext: InMemory for automated integration tests; SQL Server otherwise
        services.AddDbContext<DatabaseContext>((sp, options) =>
        {
            if (env.IsIntegrationTests())
            {
                options.UseInMemoryDatabase("IntegrationTestsDb");

                return;
            }

            var cs = sp.GetRequiredService<IOptions<ConnectionStringsOptions>>().Value.Main;
            options.UseSqlServer(cs);
            options.AddInterceptors(sp.GetRequiredService<TransactionConversionGuardInterceptor>());
        });

        // IAppDbContext mapping
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<DatabaseContext>());
        services.AddScoped<DynamicDataSeeder>();

        // Identity hasher
        services.AddScoped<IPasswordHasher<UserEntity>, PasswordHasher<UserEntity>>();

        // Token service (reads JwtOptions via IOptions<JwtOptions>)
        services.AddTransient<IJwtTokenService, JwtTokenService>();

        // HttpContext accessor + current user
        services.AddHttpContextAccessor();
        services.AddScoped<IAppCurrentUser, AppCurrentUser>();

        // TimeProvider (if used in handlers/services)
        services.AddSingleton<TimeProvider>(TimeProvider.System);

        // Uploaded files (product images) in wwwroot/uploads
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.AddSingleton<IContractPdfGenerator, QuestPdfContractGenerator>();

        services.AddOptions<CurrencyOptions>()
            .Bind(configuration.GetSection(CurrencyOptions.SectionName))
            .ValidateOnStart();
        
        services.AddSingleton<IValidateOptions<CurrencyOptions>, CurrencyOptionsValidator>();
        
        services.AddScoped<ICurrencyConverter, CurrencyConverter>();

        services.AddSingleton<TransactionConversionGuardInterceptor>();

        services.AddScoped<IUserPasswordService, UserPasswordService>();

        services.AddSingleton<IActivityLogger, ActivityLogger>();

        return services;
    }
}
