using kasu_uso.Domain;
using System.Diagnostics.CodeAnalysis;

namespace kasu_uso.Application;

/// <summary>嘘の生成依頼に対する結果。</summary>
internal sealed record GenerateKasuUsoResult
{
    private GenerateKasuUsoResult(KasuUso? kasuUso, string? errorMessage, string? errorCode)
    {
        KasuUso = kasuUso;
        ErrorMessage = errorMessage;
        ErrorCode = errorCode;
    }

    [MemberNotNullWhen(true, nameof(KasuUso))]
    [MemberNotNullWhen(false, nameof(ErrorMessage), nameof(ErrorCode))]
    public bool IsSuccess => KasuUso is not null;

    public KasuUso? KasuUso { get; }

    /// <summary>失敗時に利用者へ提示する文言。</summary>
    public string? ErrorMessage { get; }

    public string? ErrorCode { get; }

    /// <summary>画面に表示する本文（成功時は嘘、失敗時はエラー文言）。改行は <c>\n</c>。</summary>
    public string DisplayText => IsSuccess ? KasuUso.Text : ErrorMessage;

    public static GenerateKasuUsoResult Succeeded(KasuUso kasuUso) => new(kasuUso, null, null);

    public static GenerateKasuUsoResult Failed(string errorMessage, string errorCode) =>
        new(null, errorMessage, errorCode);
}
