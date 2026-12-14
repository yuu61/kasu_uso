using kasu_uso.Application;
using kasu_uso.Domain;
using kasu_uso.Infrastructure.Llm;
using kasu_uso.Infrastructure.Monitoring;

namespace kasu_uso.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddKasuUsoInfrastructure(this IServiceCollection services)
    {
        // メトリクス（Prometheus の実装 1 つを、用途別のインターフェースとして公開する）
        services.AddSingleton<PrometheusMetrics>();
        services.AddSingleton<IUsageMetrics>(provider => provider.GetRequiredService<PrometheusMetrics>());
        services.AddSingleton<IMetricsCatalog>(provider => provider.GetRequiredService<PrometheusMetrics>());
        services.AddSingleton<ILlmApiMetrics>(provider => provider.GetRequiredService<PrometheusMetrics>());

        // 設定。誤りは最初の生成依頼ではなく起動時に検出する。
        services.AddOptions<LlmOptions>()
            .BindConfiguration(LlmOptions.SectionName)
            .Validate(
                options => Enum.IsDefined(options.Provider),
                "Llm:Provider には OpenAI を指定してください。")
            .Validate(options => options.TimeoutSeconds > 0, "Llm:TimeoutSeconds は 1 以上にしてください。")
            .ValidateOnStart();

        services.AddOptions<OpenAiOptions>()
            .BindConfiguration(OpenAiOptions.SectionName)
            .Validate(options => !string.IsNullOrWhiteSpace(options.Model), "OpenAI:Model を指定してください。")
            .Validate(options => options.MaxOutputTokens > 0, "OpenAI:MaxOutputTokens は 1 以上にしてください。")
            .ValidateOnStart();

        // 生成 AI。SDK のクライアントを使い回すためシングルトンにする。
        services.AddSingleton<ApiKeyResolver>();
        services.AddSingleton<OpenAiKasuUsoGenerator>();
        services.AddSingleton<IKasuUsoGenerator>(provider => provider.GetRequiredService<OpenAiKasuUsoGenerator>());

        return services;
    }
}
