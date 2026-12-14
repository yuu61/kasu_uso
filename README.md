# [カスの嘘ジェネレータ (KasuUso Generator)](https://www.tukushityann.net/)

[発表スライド](https://docs.google.com/presentation/d/1MfaHd2M6ElZcYaiWHERlNSd227NUAcXuGQxoyaVsacw/edit?usp=sharing)

[Chat GPTに書かせたDeep Researchの結果](https://chatgpt.com/s/dr_68687bb085d08191a03f76d22054a73c)

## 概要

「カスの嘘ジェネレータ」は、生成AI（OpenAI API または Claude API）を使ってカスの嘘を生成する C#/.NET アプリケーションです  
日常のちょっとした雑談やプレゼンのアクセント、SNS投稿ネタとして活用できます

[カスの嘘 - Wikipedia](https://ja.wikipedia.org/wiki/%E3%83%80%E3%82%A6%E3%83%8A%E3%83%BC%E7%B3%BB%E3%81%8A%E5%A7%89%E3%81%95%E3%82%93%E3%81%AB%E6%AF%8E%E6%97%A5%E3%82%AB%E3%82%B9%E3%81%AE%E5%98%98%E3%82%92%E6%B5%81%E3%81%97%E8%BE%BC%E3%81%BE%E3%82%8C%E3%82%8B%E9%9F%B3%E5%A3%B0)

## 主な機能

- **カスタムプロンプト対応**：ユーザーが設定したテーマやキーワードに基づきカスの嘘を生成
- **シンプルな UI** <!--物は言いよう--> ：Blazorベースの画面で入力→生成をワンストップ
- **生成AIを切り替え可能**：設定ひとつで OpenAI（Responses API）と Claude（Messages API）を切り替え
- **API キー管理**：起動時に `.env` を読み込み、環境変数として扱う（`.env.example` がひな形）
- **公式クライアント**：`OpenAI` / `Anthropic` の公式 .NET SDK を利用
- **Prometheusメトリクス**：セッション数、API呼び出し回数、パフォーマンス指標を収集

## 設計（DDD）

1 つのプロジェクトの中を、依存の向きが内側（ドメイン）だけに向かうよう層ごとのフォルダーに分けています

| 層 | フォルダー | 役割 |
| --- | --- | --- |
| ドメイン | `Domain/` | キーワード・季節（月）・カスの嘘などの値オブジェクトと、「カスの嘘とは何か」を表すプロンプト規則（`KasuUsoPromptPolicy`）。SDK や設定には依存しない |
| アプリケーション | `Application/` | 「嘘を生成する」ユースケース（`GenerateKasuUsoUseCase`）と、計測などのポート（インターフェース） |
| インフラ | `Infrastructure/` | OpenAI / Claude それぞれの SDK を使った生成の実装、API キーの読み込み、Prometheus メトリクス |
| プレゼンテーション | `Components/`, `Controllers/` | Blazor の画面と API。ユースケースを呼ぶだけ |

## Prometheusメトリクス

アプリケーションでは以下のメトリクスを収集しています：

### セッション関連

- `kasu_uso_active_sessions_total` - 現在のアクティブセッション数
- `kasu_uso_sessions_total` - 総セッション数

### OpenAI API関連

- `kasu_uso_openai_api_calls_total` - OpenAI API呼び出し回数（ステータス・モデル別)
- `kasu_uso_openai_api_duration_seconds` - OpenAI API応答時間
- `kasu_uso_openai_api_errors_total` - OpenAI APIエラー回数（エラータイプ別）

### Claude API関連

- `kasu_uso_anthropic_api_calls_total` - Claude API呼び出し回数（ステータス・モデル別)
- `kasu_uso_anthropic_api_duration_seconds` - Claude API応答時間
- `kasu_uso_anthropic_api_errors_total` - Claude APIエラー回数（エラータイプ別）

エラータイプは `http_401` などの HTTP ステータスのほか、`timeout`、`network_error`、`refusal`（生成の拒否）、`incomplete`（出力の打ち切り）、`empty_response`、`unknown_error` です

### ユーザー操作関連

- `kasu_uso_messages_sent_total` - 送信されたメッセージ数
- `kasu_uso_generate_button_clicks_total` - 生成ボタンクリック回数
- `kasu_uso_month_selections_total` - 月選択回数（月別）
- `kasu_uso_share_button_clicks_total` - シェアボタンクリック回数（プラットフォーム別）

### パフォーマンス関連

- `kasu_uso_page_load_duration_seconds` - ページ読み込み時間
- `kasu_uso_errors_total` - アプリケーションエラー回数（エラータイプ別）

### 標準HTTPメトリクス

- `http_requests_total` - HTTPリクエスト総数
- `http_request_duration_seconds` - HTTPリクエスト応答時間

## 必要環境

- [.NET 10.0 SDK](https://dotnet.microsoft.com/) 以上
- 次のいずれかの API キー
  - OpenAI API キー
  - Claude API キー（[Claude Console](https://platform.claude.com/) で発行）
- Windows/macOS/Linux 上のターミナルまたは**Visual Studio 2022**／Visual Studio Code

Visual studioで動かすのが一番楽で速いと思います<br>
クローンしてAPIキー設定して`Ctrl + F5`するだけです

## インストールとセットアップ

以下に`Ubuntu 24.04 LTS`での手順を説明します<br>
誤りがある場合はよしなにしてください<br>
？？？「[ゆるしてよ～](https://youtu.be/jGWFDZ33UCU?si=eXK2HmKREVZIpQ3v)」

1. リポジトリをクローン

```
git clone https://github.com/yuu61/kasu_uso.git
cd kasu_uso
```

3. .NETをインストール

[.NET をインストールする](https://learn.microsoft.com/ja-jp/dotnet/core/install/)

4. リポジトリのルートで以下コマンドを実行

```
dotnet publish -c Release
#実行結果
MSBuild version 17.8.27+3ab07f0cf for .NET
  Determining projects to restore...
  Restored /home/user/kasu_uso/kasu_uso.csproj (in 1.2 sec).
  kasu_uso -> /home/user/kasu_uso/bin/Release/net10.0/kasu_uso.dll
  kasu_uso -> /home/user/kasu_uso/bin/Release/net10.0/publish/
```

5. `sudo vi /etc/systemd/system/blazor-app.service`で以下のファイルを作成<br>userの部分は`dotnet publish -c Release`の実行結果を参考に適宜書き換えてください

```
[Unit]
Description=Blazor Server App
After=network.target

[Service]
WorkingDirectory=/home/user/kasu_uso/bin/Release/net10.0/publish
ExecStart=/usr/bin/dotnet /home/user/kasu_uso/bin/Release/net10.0/kasu_uso.dll
Restart=always
RestartSec=10
User=deploy
Environment=ASPNETCORE_ENVIRONMENT=Production
SyslogIdentifier=blazor-app

[Install]
WantedBy=multi-user.target
```

6. API キーの準備
   `.env.example` をコピーして `publish` フォルダー直下に `.env` を作り、使う生成AIとキーを書きます（`.env` はコミットしないこと）
   アプリは起動時に作業ディレクトリ（`appsettings.json` と同じ場所）の `.env` を読み、環境変数として設定します

```
cp .env.example bin/Release/net10.0/publish/.env
chmod 600 bin/Release/net10.0/publish/.env
```

```
# OpenAI を使う場合
Llm__Provider=OpenAI
OPENAI_API_KEY=sk-**************…

# Claude を使う場合
Llm__Provider=Anthropic
ANTHROPIC_API_KEY=sk-ant-**************…
```

   同じ名前の環境変数がすでに設定されている場合は、そちらが優先されます
   ローカルで `dotnet run` や Visual Studio から動かす場合は、リポジトリ直下に `.env` を置きます

   GitHub Actions からデプロイする場合は、ワークフローが `.env` を作って配置します

| 種類 | 名前 | 書き出す値 |
| --- | --- | --- |
| シークレット | `API_CREDENTIAL` | `OPENAI_API_KEY` |
| シークレット | `ANTHROPIC_API_CREDENTIAL` | `ANTHROPIC_API_KEY` |
| 変数 | `LLM_PROVIDER` | `Llm__Provider`（`OpenAI` または `Anthropic`） |

7. 実行

```
sudo systemctl daemon-reload
# sudo systemctl enable blazor-app
sudo systemctl start blazor-app
dotnet run
#実行結果
user@ubuntu:~/kasu_uso$ dotnet run
ビルドしています...
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:xxxx
```

`https://localhost:xxxx`にブラウザでアクセスすると、UIが表示されます

## カスタマイズ

- **プロンプトの変更**  
  `Domain/KasuUsoPromptPolicy.cs` のルールを編集することで、生成されるカスの噓の傾向を調整できます

- **生成AI・モデルの変更**  
  `appsettings.json` で設定します。`.env` や環境変数に同じ名前（`:` は `__` に置き換え）で書くと上書きできます

```json
"Llm": {
  "Provider": "OpenAI",        // OpenAI または Anthropic
  "TimeoutSeconds": 30         // リトライを含めた 1 回の生成の制限時間
},
"OpenAI": {
  "Model": "gpt-6-luna",
  "MaxOutputTokens": 1000,
  "ReasoningEffort": "none"    // 推論に対応しないモデルでは空にする
},
"Anthropic": {
  "Model": "claude-opus-5-5",
  "MaxTokens": 4096,           // 思考のトークンも含む上限
  "Effort": "low",             // low / medium / high / xhigh / max
  "RefusalFallback": true      // 拒否されたときに推奨モデルでサーバー側に再実行させる（対応モデルのみ）
}
```

  費用を抑えたい場合は、`Anthropic:Model` を `claude-haiku-5-5` にしてください

- **UI の拡張**
  Blazor コンポーネントを追加し、複数テーマ選択や生成履歴機能などを組み込むことも可能です
