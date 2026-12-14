namespace kasu_uso.Infrastructure.Llm;

/// <summary>プロバイダーに共通の設定（設定セクション <c>Llm</c>）。</summary>
internal sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public LlmProvider Provider { get; set; } = LlmProvider.OpenAI;

    /// <summary>1 回の生成にかけてよい時間の上限（SDK 内部のリトライを含む全体）。</summary>
    public int TimeoutSeconds { get; set; } = 30;

    public TimeSpan Timeout => TimeSpan.FromSeconds(TimeoutSeconds);
}
