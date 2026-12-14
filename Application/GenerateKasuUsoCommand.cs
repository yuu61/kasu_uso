namespace kasu_uso.Application;

/// <summary>
/// 嘘の生成依頼。画面から受け取った未検証の値をそのまま運ぶ。
/// </summary>
/// <param name="Keyword">利用者が入力したキーワード。</param>
/// <param name="SeasonMonth">選択された月（"Auto" または "1"〜"12"）。</param>
internal sealed record GenerateKasuUsoCommand(string? Keyword, string? SeasonMonth);
