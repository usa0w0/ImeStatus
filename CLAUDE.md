# CLAUDE.md

## 目的

PowerToys の Command Palette Dock に、今の IME がオンかオフかを「あ」/「A」で常に表示する拡張機能を作る。

仕様は [usa0w0/workbench の issue #16](https://github.com/usa0w0/workbench/issues/16) の `triage` 区画。

## やらないこと

- Dock からの IME の切り替え（表示のみ）
- 全角カタカナ、半角カナなど入力モードの区別
- 管理者権限で動くウィンドウへの対応（制限として README に記録する）
- Microsoft Store などでの配布

## 環境

- Windows 11（ネイティブ。WSL は使わない）
- Visual Studio 2026 Community（WinUI application development ワークロード）、開発者モード有効
- PowerToys の Command Palette と Dock を有効化済み
- C#。拡張は `net10.0-windows10.0.26100.0`、MSIX パッケージの COM サーバー
- NuGet は `Directory.Packages.props` で集中管理。`Microsoft.CommandPalette.Extensions` は 0.11.260520004（Dock 対応は 0.9.260303001 以上）

## 構成

- `ImeStatus.sln` / `ImeStatus/`: Command Palette 拡張。IME の取得は `Ime/ImeStateReader.cs`（ImeProbe もこのファイルをリンクする）、Dock の表示は `Dock/ImeDockItem.cs`
- `ImeProbe/`: IME の状態取得を確かめる検証用コンソールアプリ（ソリューションに含めない。`dotnet run --project ImeProbe`）
- `.github/`: 雛形に付属する拡張開発のガイド（Dock バンドは `.github/skills/add-dock-band/SKILL.md`）

## 制約

- Deploy（Visual Studio の「ビルド > Deploy」）と Command Palette の「Reload」はユーザーが行う。AI はコード編集、`dotnet build` での確認、コミットまで
- Visual Studio はこのフォルダを Deploy するので、別の worktree を作らずここで作業する
- `**/Properties/launchSettings.json` と `*.pubxml` は Deploy に必要なため、`.gitignore` に追加しない
- 大きな設計判断と、新しい NuGet パッケージの追加は、実施前にユーザーに確認する

## 進め方

1. フェーズ1: 拡張のソリューションに含めない別フォルダの検証用コンソールアプリ（ImeProbe）で、IME の状態が取れることを確認する。実装前に方針の確認を取る
2. フェーズ2: 検証結果を踏まえて Dock 化する（`GetDockBands()` と `WrappedDockItem`、表示はタイトルの文字、切り替えから 0.5 秒以内を目安に追従）

## Git

- `main` に直接コミット・push しない。`feature/<短い英語>` ブランチで PR を作り、マージはユーザーが GitHub で行う
- 公開リポジトリ。個人のメールアドレスや、ローカルのユーザー名を含むパスを、ファイルやコミットに書かない（コミットの作者は GitHub の noreply アドレス）
