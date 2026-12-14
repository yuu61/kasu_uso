namespace kasu_uso.Domain;

/// <summary>
/// ドメインのルール（不変条件）に反する入力が与えられたことを表す例外。
/// <see cref="Exception.Message"/> はそのまま利用者に提示できる文言にする。
/// </summary>
public sealed class DomainRuleViolationException : Exception
{
    public DomainRuleViolationException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>メトリクスやログで使う機械可読なコード。</summary>
    public string Code { get; }
}
