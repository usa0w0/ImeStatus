# ImeStatus

PowerToys の Command Palette Dock に、今の IME がオンなら「あ」、オフなら「A」を表示する拡張機能です。表示だけで、IME の切り替えはできません。

## 必要なもの

- Windows 11
- Command Palette と Dock を有効にした PowerToys
- Visual Studio 2026（WinUI application development ワークロード）と開発者モード

## 使い方

1. `ImeStatus.sln` を Visual Studio で開き、「ビルド > Deploy」を実行する
2. Command Palette で `Reload` を実行して拡張を読み込み直す
3. 表示したいモニターの Dock を編集モードにし、バンドの追加（Add band）で「IME Status」を選んで保存する

コマンドの「Pin to Dock」で追加できるのはトップレベルの項目で、「あ」/「A」を表示するバンドではありません。Deploy の直後は、拡張の起動に十数秒かかることがあります。

## 別の PC に入れる

配布用のインストーラーはないため、入れる PC でもビルドして Deploy します（この手順は、別の PC では未確認です）。

1. PowerToys を入れ、Command Palette と Dock を有効にする
2. Visual Studio 2026（WinUI application development ワークロード）を入れ、Windows の開発者モードを有効にする
3. リポジトリを取得する

   ```powershell
   git clone https://github.com/usa0w0/ImeStatus.git
   ```

4. `ImeStatus.sln` を開き、PC の CPU に合わせてプラットフォームを x64 か ARM64 にする
5. 上の「使い方」の手順で Deploy、`Reload`、バンドの追加を行う

Visual Studio の Deploy は、署名した MSIX ファイルをインストールするのではなく、ビルド出力の `bin\<プラットフォーム>\...\AppX` フォルダを開発モードのパッケージとして登録します。インストール先はこのフォルダのままなので（`Get-AppxPackage ImeStatus` の `InstallLocation` で確認できます）、Deploy 後にリポジトリを移動したり削除したりすると、拡張が動かなくなります。移動したときは、移動先でもう一度 Deploy してください。

更新するときは、`git pull` のあとにもう一度 Deploy して `Reload` します。

## 仕組み

150ms ごとに、前面ウィンドウのフォーカス先を `GetGUIThreadInfo` で調べ、その IME ウィンドウ（`ImmGetDefaultIMEWnd`）に `WM_IME_CONTROL` / `IMC_GETOPENSTATUS` を送ります。他のプロセスの IME 切り替えを通知で受け取る手段がないため、ポーリングしています。

## 「?」になるケースと制限

状態を3回続けて（約0.5秒）取得できないと「?」を表示します。それより短い失敗の間は、直前の表示のままです。

- **管理者権限で動くウィンドウ**: 対応していません。Windows の UIPI が、権限の低い拡張からのメッセージを遮断するため、状態を取得できない想定です（実機では未確認）。
- **IME ウィンドウがないウィンドウ**: エクスプローラーの一部（`Windows.UI.Input.InputSite.WindowClass`）で、一時的に取得できないことを確認しています。
- **応答していないウィンドウ**: 100ms で打ち切ります。
- 全角カタカナや半角カナなどの入力モードは区別しません。IME がオンなら、どのモードでも「あ」です。
- `WM_IME_CONTROL` / `IMC_GETOPENSTATUS` に頼る方式のため、ここに挙げた以外にも取得できないアプリがある可能性があります。

メモ帳、ブラウザ、VS Code、Windows Terminal では、取得できることを確認しています。

## 検証用ツール

`ImeProbe` は、同じ取得処理の結果をコンソールに出すアプリです。表示がおかしいアプリを調べるときに使います。

```powershell
dotnet run --project ImeProbe
```
