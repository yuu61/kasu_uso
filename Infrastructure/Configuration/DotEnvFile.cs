using System.Text;
using System.Text.RegularExpressions;

namespace kasu_uso.Infrastructure.Configuration;

/// <summary>
/// <c>.env</c> ファイルを読み、書かれた値を環境変数として設定する。
/// ASP.NET Core の設定より前に読み込むことで、<c>.env</c> の値は環境変数と完全に同じ扱いになる
/// （<c>OpenAI__Model</c> のような <c>__</c> 区切りで appsettings.json を上書きできる）。
/// </summary>
/// <remarks>
/// 対応する書式:
/// <list type="bullet">
///   <item><c>KEY=VALUE</c>（<c>=</c> の前後の空白は無視）</item>
///   <item>空行と <c>#</c> で始まる行は無視。引用符で囲まない値では、空白に続く <c>#</c> 以降をコメントとして無視</item>
///   <item>先頭の <c>export </c> は無視</item>
///   <item><c>"...</c><c>"</c> は <c>\n</c> <c>\t</c> <c>\"</c> <c>\\</c> を解釈し、<c>'...'</c> はそのまま使う</item>
///   <item>同じキーが複数回あれば後のものを使う。値が空のキーは「未設定」として扱う</item>
/// </list>
/// 複数行にわたる値や変数の展開（<c>${OTHER}</c>）には対応しない。
/// </remarks>
public static partial class DotEnvFile
{
    public const string DefaultFileName = ".env";

    /// <summary>
    /// <paramref name="path"/> の <c>.env</c> を読み、環境変数に設定する。
    /// ファイルが無い場合は何もしない。すでに設定されている環境変数は上書きしない
    /// （本物の環境変数を <c>.env</c> より優先する）。
    /// </summary>
    public static DotEnvLoadResult Load(string path)
    {
        if (!File.Exists(path))
        {
            return new DotEnvLoadResult(path, Found: false, [], [], []);
        }

        var parsed = Parse(File.ReadLines(path, Encoding.UTF8));

        var applied = new List<string>();
        var skipped = new List<string>();
        foreach (var (key, value) in parsed.Variables)
        {
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                skipped.Add(key);
                continue;
            }

            Environment.SetEnvironmentVariable(key, value);
            applied.Add(key);
        }

        return new DotEnvLoadResult(path, Found: true, applied, skipped, parsed.InvalidLineNumbers);
    }

    /// <summary><c>.env</c> の各行を解釈する。環境変数には触れない。</summary>
    public static DotEnvParseResult Parse(IEnumerable<string> lines)
    {
        var variables = new Dictionary<string, string>(StringComparer.Ordinal);
        var invalidLineNumbers = new List<int>();

        var lineNumber = 0;
        foreach (var rawLine in lines)
        {
            lineNumber++;
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.Ordinal))
            {
                line = line["export ".Length..].TrimStart();
            }

            var separator = line.IndexOf('=');
            var key = separator > 0 ? line[..separator].Trim() : string.Empty;
            if (!KeyPattern().IsMatch(key) || !TryParseValue(line[(separator + 1)..].Trim(), out var value))
            {
                invalidLineNumbers.Add(lineNumber);
                continue;
            }

            if (value.Length == 0)
            {
                // 「KEY=」は未設定扱い。先に書かれた同じキーの値も取り消す。
                variables.Remove(key);
                continue;
            }

            variables[key] = value;
        }

        return new DotEnvParseResult(variables, invalidLineNumbers);
    }

    private static bool TryParseValue(string raw, out string value)
    {
        value = string.Empty;
        if (raw.Length == 0)
        {
            return true;
        }

        if (raw[0] is '"' or '\'')
        {
            var quote = raw[0];
            var builder = new StringBuilder();
            for (var i = 1; i < raw.Length; i++)
            {
                var c = raw[i];
                if (c == quote)
                {
                    // 閉じ引用符の後ろは空白とコメントだけ許す。
                    var rest = raw[(i + 1)..].TrimStart();
                    if (rest.Length > 0 && !rest.StartsWith('#'))
                    {
                        return false;
                    }

                    value = builder.ToString();
                    return true;
                }

                if (quote == '"' && c == '\\' && i + 1 < raw.Length)
                {
                    i++;
                    builder.Append(raw[i] switch
                    {
                        'n' => '\n',
                        'r' => '\r',
                        't' => '\t',
                        var other => other, // \" と \\ を含め、そのままの文字にする
                    });
                    continue;
                }

                builder.Append(c);
            }

            // 閉じ引用符が無い。
            return false;
        }

        var comment = InlineCommentPattern().Match(raw);
        value = (comment.Success ? raw[..comment.Index] : raw).TrimEnd();
        return true;
    }

    // 環境変数名として移植性のある文字だけを許す（階層は "__" で表す）。
    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();

    [GeneratedRegex(@"\s#", RegexOptions.CultureInvariant)]
    private static partial Regex InlineCommentPattern();
}

/// <summary><see cref="DotEnvFile.Parse"/> の結果。</summary>
/// <param name="Variables">有効な値を持つキーと値（同じキーは後勝ち）。</param>
/// <param name="InvalidLineNumbers">書式が誤っていて読み飛ばした行番号（1 始まり）。</param>
public sealed record DotEnvParseResult(
    IReadOnlyDictionary<string, string> Variables,
    IReadOnlyList<int> InvalidLineNumbers);

/// <summary><see cref="DotEnvFile.Load"/> の結果。値は含めない（ログに出せるようにするため）。</summary>
/// <param name="Path">読もうとしたファイル。</param>
/// <param name="Found">ファイルが存在したか。</param>
/// <param name="AppliedKeys">環境変数に設定したキー。</param>
/// <param name="SkippedKeys">すでに環境変数が設定されていたため使わなかったキー。</param>
/// <param name="InvalidLineNumbers">書式が誤っていて読み飛ばした行番号（1 始まり）。</param>
public sealed record DotEnvLoadResult(
    string Path,
    bool Found,
    IReadOnlyList<string> AppliedKeys,
    IReadOnlyList<string> SkippedKeys,
    IReadOnlyList<int> InvalidLineNumbers)
{
    /// <summary>読み込み結果をログに残す。値（API キーなど）は出さない。</summary>
    public void WriteTo(ILogger logger)
    {
        if (!Found)
        {
            logger.LogInformation(".env は見つかりませんでした（{Path}）。環境変数と appsettings.json の値を使います", Path);
            return;
        }

        logger.LogInformation(
            ".env を読み込みました（{Path}）: {AppliedKeys}",
            Path,
            AppliedKeys.Count > 0 ? string.Join(", ", AppliedKeys) : "なし");

        if (SkippedKeys.Count > 0)
        {
            logger.LogInformation(
                "次のキーは環境変数が設定済みのため .env の値を使いませんでした: {SkippedKeys}",
                string.Join(", ", SkippedKeys));
        }

        if (InvalidLineNumbers.Count > 0)
        {
            logger.LogWarning(
                ".env の次の行は書式が正しくないため読み飛ばしました: {LineNumbers} 行目",
                string.Join(", ", InvalidLineNumbers));
        }
    }
}
