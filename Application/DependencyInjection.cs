using Microsoft.Extensions.DependencyInjection.Extensions;

namespace kasu_uso.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddKasuUsoApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<GenerateKasuUsoUseCase>();
        return services;
    }
}
