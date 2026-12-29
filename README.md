<p align="center">
  <img src="icon.png" alt="UnziPop" width="120">
</p>

# UnziPop

**ZIP、ダブルクリックでぽん。**  
**Double-click. Unzip. Done.**

ZIPファイルをダブルクリックするだけで、同じ場所に解凍できる無料のWindowsアプリです。解凍が成功しても新しいウィンドウは開きません。

UnziPop is a free Windows utility that extracts ZIP files into a new folder next to the archive, without opening an extra window on success.

## Links / リンク

- [公式サイト・プライバシーポリシー / Privacy Policy](https://tomlle.github.io/unzipop/)
- [Microsoft Store](https://apps.microsoft.com/detail/9P118B56BR6F)
- [お問い合わせ・不具合報告 / Support and bug reports](https://github.com/tomlle/unzipop/issues)

## Features / 特徴

- ダブルクリックで自動解凍 / Double-click to extract
- 元ZIPを保持し、既存フォルダーは上書きしない / Preserves archives and avoids overwrites
- UTF-8・CP932ファイル名とZIP64に対応 / Supports UTF-8 and CP932 filenames and ZIP64
- 危険なパスやリンクを拒否し、CRCを検証 / Rejects unsafe archive paths and links; verifies CRC
- Mark of the Webの継承 / Preserves Mark of the Web on extracted files
- 広告・常駐・アプリ独自のネット通信なし / No ads, background service, or app-initiated network communication

Windows 10 (version 2004 or later) / Windows 11, x64. Password-protected and split ZIPs are not supported.

## Usage / 使い方

Windowsの「設定」→「アプリ」→「既定のアプリ」で `.zip` をUnziPopに設定してください。既定アプリを変えずにUnziPopからZIPを選択することもできます。

Set UnziPop as the default app for `.zip` in Windows Settings, or open UnziPop and choose archives without changing the default.

## Source and build / ソースとビルド

| Path | Purpose |
| --- | --- |
| `src/` | C# WinForms application, .NET Framework 4.8 |
| `package/` | MSIX manifest and required icons |
| `tests/` | Extraction, package, and runtime checks |
| `store/` | Store images and application icon resource |
| `user-provided-icon/` | Original approved icon assets |
| `index.html` | Public privacy policy (GitHub Pages) |

UnziPop uses Windows and .NET Framework standard APIs only at runtime. There are no third-party runtime libraries or unpacking engines. Microsoft SDK tools are used to build the package; Python is used for optional development checks, and Pillow only for icon regeneration/validation. Neither Python nor Pillow is shipped.

On Windows x64 with .NET Framework 4.8, run from the repository root in PowerShell:

```powershell
# Use the official Windows SDK if installed, or fetch the pinned Microsoft build-tools package:
.\Get-Sdk.ps1
.\Build.ps1 -Store
```

The unsigned package and Store upload package are generated under `release/`. Microsoft Store signs the distributed package. Do not distribute the unsigned package to end users.

Existing icons are ready to build. If necessary, regenerate them after creating the release directory with:

```powershell
New-Item -ItemType Directory -Path release -Force | Out-Null
.\MakeAssets.ps1 -Python python
```

For the icon command, use a Python environment with Pillow installed.

## Tests / テスト

After building:

```powershell
python tests/test_zip.py
python tests/ValidatePackage.py
.\tests\ValidateRuntime.ps1
```

The extraction suite covers archive integrity, filenames, collision handling, unsafe paths, links, Mark of the Web, and streamed extraction. The package/runtime checks inspect package identity, block hashes, assets, and the runtime assembly allowlist. The optional `tests/TestPackage.ps1` registers a package temporarily to test real Windows file association; use an isolated Windows test environment without an installed UnziPop package.

## Support / サポート

Issues are public. Please do not include personal or confidential information in reports. / Issuesは公開されるため、個人情報や機密情報は記載しないでください。
