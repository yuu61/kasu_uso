using System.Globalization;

namespace kasu_uso.Domain;

/// <summary>
/// 嘘に織り込む季節感の基準となる月。
/// 「自動（現在の月）」か、1〜12 月のいずれかを表す。
/// </summary>
internal readonly record struct SeasonMonth
{
    private const string AutoValue = "Auto";

    // 0 は「自動」を表す。default(SeasonMonth) がそのまま Auto になる。
    private readonly int _month;

    private SeasonMonth(int month)
    {
        _month = month;
    }

    public static SeasonMonth Auto => default;

    public bool IsAuto => _month == 0;

    /// <summary>画面やメトリクスで使う文字列表現（"Auto" または "1"〜"12"）。</summary>
    public string Value => IsAuto ? AutoValue : _month.ToString(CultureInfo.InvariantCulture);

    /// <summary>範囲外の月は 1〜12 に丸める。</summary>
    public static SeasonMonth Of(int month) => new(Math.Clamp(month, 1, 12));

    /// <summary>
    /// 文字列表現から復元する。数値として解釈できないもの（"Auto" を含む）は自動として扱う。
    /// </summary>
    public static SeasonMonth Parse(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var month)
            ? Of(month)
            : Auto;

    /// <summary>実際に参照する月を決める。自動の場合は <paramref name="now"/> の月になる。</summary>
    public int ResolveMonth(DateTimeOffset now) => IsAuto ? now.Month : _month;

    public override string ToString() => Value;
}
