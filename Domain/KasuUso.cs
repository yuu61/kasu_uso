using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace kasu_uso.Domain;

/// <summary>
/// 生成された「カスの嘘」。
/// 本文は HTML を含まないプレーンテキストで、改行は <c>\n</c> に正規化して保持する。
/// </summary>
internal sealed partial record KasuUso
{
    /// <summary>
    /// 生成 AI に改行位置を示させるための目印。
    /// <see cref="KasuUsoPromptPolicy"/> がこの目印で改行するよう指示し、
    /// <see cref="TryFromGeneratedText"/> が実際の改行へ読み替える。
    /// </summary>
    public const string LineBreakTag = "<br>";

    private KasuUso(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public IReadOnlyList<string> Lines => Text.Split('\n');

    /// <summary>
    /// 生成 AI の出力から組み立てる。中身が空の場合は嘘として成立しないため失敗する。
    /// </summary>
    public static bool TryFromGeneratedText(string? generated, [NotNullWhen(true)] out KasuUso? kasuUso)
    {
        var lines = LineBreakPattern()
            .Split(generated ?? string.Empty)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);

        var text = string.Join('\n', lines);
        kasuUso = text.Length > 0 ? new KasuUso(text) : null;
        return kasuUso is not null;
    }

    public override string ToString() => Text;

    [GeneratedRegex(@"<br\s*/?>|\r\n|\r|\n", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LineBreakPattern();
}
