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
