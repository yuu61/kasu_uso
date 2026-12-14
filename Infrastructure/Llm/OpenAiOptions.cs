namespace kasu_uso.Infrastructure.Llm;

/// <summary>
/// OpenAI を使う場合の設定（設定セクション <c>OpenAI</c>）。
/// API キーは <see cref="ApiKeyResolver"/> が別途解決する。
/// </summary>
internal sealed class OpenAiOptions
{
    public const string SectionName = "OpenAI";

    public string Model { get; set; } = "gpt-6-luna";

    public int MaxOutputTokens { get; set; } = 1000;

    /// <summary>
    /// 推論の深さ（<c>reasoning.effort</c>）。空にするとパラメーター自体を送らない。
    /// 推論に対応しないモデルを使う場合は空にすること。
    /// </summary>
    public string? ReasoningEffort { get; set; } = "none";
}
