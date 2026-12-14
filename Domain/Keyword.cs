namespace kasu_uso.Domain;

/// <summary>
/// 嘘のテーマとして利用者が指定するキーワード。
/// 空（未指定）は許容し、その場合はテーマおまかせで生成する。
/// </summary>
internal sealed record Keyword
{
    /// <summary>公開サイトで入力が際限なく大きくなるのを防ぐための上限文字数。</summary>
    public const int MaxLength = 200;

    private Keyword(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>入力の前後の空白を取り除き、キーワードを作成する。</summary>
    /// <exception cref="DomainRuleViolationException">上限文字数を超えている場合。</exception>
    public static Keyword Create(string? raw)
    {
        var value = (raw ?? string.Empty).Trim();
        if (value.Length > MaxLength)
        {
            throw new DomainRuleViolationException(
                "keyword_too_long",
                $"キーワードは{MaxLength}文字以内で入力してください。");
        }

        return new Keyword(value);
    }

    public override string ToString() => Value;
}
