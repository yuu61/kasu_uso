namespace kasu_uso.Domain;

/// <summary>
/// ドメインのルール（不変条件）に反する入力が与えられたことを表す例外。
/// <see cref="Exception.Message"/> はそのまま利用者に提示できる文言にする。
/// </summary>
internal sealed class DomainRuleViolationException : Exception
{
    /// <summary>どのルールにも分類しないときのコード。</summary>
    public const string UnspecifiedCode = "domain_rule_violation";

    public DomainRuleViolationException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    // 以下は例外型の標準コンストラクター（CA1032）。コードは UnspecifiedCode になる。
    public DomainRuleViolationException()
        : this(UnspecifiedCode, "入力が正しくありません。")
    {
    }

    public DomainRuleViolationException(string message)
        : this(UnspecifiedCode, message)
    {
    }

    public DomainRuleViolationException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = UnspecifiedCode;
    }

    /// <summary>メトリクスやログで使う機械可読なコード。</summary>
    public string Code { get; }
}
