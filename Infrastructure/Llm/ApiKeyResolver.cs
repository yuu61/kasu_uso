namespace kasu_uso.Infrastructure.Llm;

/// <summary>
/// API キーを設定から探す。環境変数（起動時に読み込んだ <c>.env</c> の値を含む）も設定として読まれる。
/// </summary>
internal sealed class ApiKeyResolver
{
    private readonly IConfiguration _configuration;

    public ApiKeyResolver(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>優先順に設定を調べ、空でない API キーを探す。</summary>
    /// <param name="configurationKeys">優先順に並べた設定キー。</param>
    /// <returns>最初に見つかった API キー。どこにも無ければ <c>null</c>。</returns>
    public string? Resolve(IEnumerable<string> configurationKeys) => configurationKeys
        .Select(key => _configuration[key])
        .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
        ?.Trim();
}
