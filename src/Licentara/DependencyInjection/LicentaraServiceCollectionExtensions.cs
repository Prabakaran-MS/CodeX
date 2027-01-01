namespace CoreX.Licentara.DependencyInjection;

using System;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Options;
using CoreX.Licentara.Security;
using CoreX.Licentara.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

public static class LicentaraServiceCollectionExtensions
{
    /// <summary>Registers licensing services. The application must register a license store and atomic quota store.</summary>
    public static IServiceCollection AddLicentara(this IServiceCollection services, Action<LicentaraOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        var options = new LicentaraOptions();
        configure(options);
        services.AddSingleton(options);
        services.TryAddSingleton<ILicenseClock, SystemClock>();
        services.TryAddSingleton<ILicenseSignatureVerifier, LicenseSignatureVerifier>();
        services.TryAddSingleton<ILicenseValidator, LicenseValidator>();
        services.TryAddSingleton<IEntitlementEvaluator, EntitlementEvaluator>();
        services.TryAddSingleton<IQuotaEvaluator, QuotaEvaluator>();
        services.TryAddSingleton<ILicenseManager, LicenseManager>();
        services.TryAddSingleton<ILicenseActivator, LicenseActivator>();
        return services;
    }
}
