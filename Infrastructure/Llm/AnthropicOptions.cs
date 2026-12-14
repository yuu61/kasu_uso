namespace kasu_uso.Infrastructure.Llm;

/// <summary>
/// Claude（Anthropic）を使う場合の設定（設定セクション <c>Anthropic</c>）。
/// API キーは <see cref="ApiKeyResolver"/> が別途解決する。
/// </summary>
internal sealed class AnthropicOptions
{
    public const string SectionName = "Anthropic";

    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>
    /// 出力トークンの上限。思考（thinking）のトークンもここに含まれるため、
    /// 本文が 1〜2 文でも余裕を持たせる。
    /// </summary>
    public int MaxTokens { get; set; } = 4096;

    /// <summary>
    /// 思考の深さ（<c>output_config.effort</c>）。空にするとパラメーター自体を送らない。
    /// effort に対応しないモデルを使う場合は空にすること。
    /// </summary>
    public string? Effort { get; set; } = "low";

    /// <summary>
    /// 安全性分類器に拒否されたとき、Anthropic 推奨の別モデルでサーバー側に再実行させるか。
    /// 対応モデルでのみ有効になる。
    /// </summary>
    public bool RefusalFallback { get; set; } = true;
}
