using Amazon.Runtime;
using Amazon.S3;
using DS.Application.Data;
using DS.Application.FileStorage;
using DS.Application.Services.Email;
using DS.Application.Services.Files;
using DS.Application.Services.HistoricRegistration;
using DS.Application.Services.OpenIddict;
using DS.Domain;
using DS.Domain.Models;
using DS.Infrastructure.Data;
using DS.Infrastructure.FileStorage;
using DS.Infrastructure.Identity;
using DS.Infrastructure.Jobs;
using DS.Infrastructure.OpenIddict;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace DS.Infrastructure;

public static class ConfigureInfrastructure {
    public static IServiceCollection ConfigureDsInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IOpenIddictClientService, OpenIddictClientService>();
        services.ConfigureJobs();

        return services;
    }

    public static IServiceCollection ConfigureJobs(this IServiceCollection services)
    {
        services.AddTransient<IMailQueue, HangfireMailQueue>();
        services.AddTransient<IFileProcessingQueue, HangfireFileProcessingQueue>();
        services.AddTransient<IHistoricRegistrationSyncQueue, HangfireHistoricRegistrationSyncQueue>();
        services.AddTransient<MailJobs>();
        services.AddTransient<OpenIddictJobs>();
        services.AddTransient<FileProcessingJobs>();
        services.AddTransient<HistoricRegistrationSyncJob>();

        return services;
    }

    public static IServiceCollection AddDsFileStorage(this IServiceCollection services, DSSettings settings)
    {
        if (settings?.FileStorageProvider != FileStorageProvider.S3)
        {
            services.AddSingleton<IFileStorage, LocalFileStorage>();
            return services;
        }

        var s3 = settings.S3;
        if (string.IsNullOrWhiteSpace(s3?.ServiceUrl)
            || string.IsNullOrWhiteSpace(s3.Bucket)
            || string.IsNullOrWhiteSpace(s3.AccessKey)
            || string.IsNullOrWhiteSpace(s3.SecretKey))
        {
            throw new InvalidOperationException("DS:S3 kræver ServiceUrl, Bucket, AccessKey og SecretKey, når DS:FileStorageProvider er S3.");
        }

        var config = new AmazonS3Config
        {
            ServiceURL = s3.ServiceUrl,
            ForcePathStyle = s3.ForcePathStyle,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };
        if (!string.IsNullOrWhiteSpace(s3.Region)) config.AuthenticationRegion = s3.Region;

        services.AddSingleton<IAmazonS3>(new AmazonS3Client(new BasicAWSCredentials(s3.AccessKey, s3.SecretKey), config));
        services.AddSingleton<IFileStorage, S3FileStorage>();

        return services;
    }

    public static IServiceCollection AddDsDataLayer(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<AuditSaveChangesInterceptor>();
        services.AddDbContext<DataDbContext>((provider, options) => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .UseOpenIddict()
            .ConfigureWarnings(warnings => warnings.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning))
            .AddInterceptors(provider.GetRequiredService<AuditSaveChangesInterceptor>()));

        services.AddScoped<IDataDbContext>(provider => provider.GetRequiredService<DataDbContext>());

        services.AddOpenIddict().AddCore(options => options
            .UseEntityFrameworkCore()
            .UseDbContext<DataDbContext>());

        return services;
    }

    public static IdentityBuilder AddDsIdentityCore(this IServiceCollection services)
    {
        services.ConfigureDsIdentityOptions();

        return services.AddIdentityCore<User>()
            .AddRoles<Role>()
            .AddEntityFrameworkStores<DataDbContext>();
    }

    public static IServiceCollection ConfigureDsIdentityOptions(this IServiceCollection services)
    {
        services.Configure<IdentityOptions>(options =>
        {
            options.Password.RequiredLength = 4;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireDigit = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
            options.User.RequireUniqueEmail = true;
            options.Tokens.AuthenticatorIssuer = "DS HQ";
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
        });

        return services;
    }

    public static IServiceCollection AddDsHangfireStorage(this IServiceCollection services, string connectionString)
    {
        services.AddHangfire(configuration => configuration.UsePostgreSqlStorage(
            storage => storage.UseNpgsqlConnection(connectionString),
            new PostgreSqlStorageOptions
            {
                SchemaName = "hangfire",
                PrepareSchemaIfNecessary = false
            }));

        return services;
    }
}
