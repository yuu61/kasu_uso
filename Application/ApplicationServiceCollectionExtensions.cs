using Microsoft.Extensions.DependencyInjection.Extensions;

namespace kasu_uso.Application;

internal static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddKasuUsoApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<GenerateKasuUsoUseCase>();
        return services;
    }
}
