# HardwareAgent

[English](README.md)

HardwareAgent は、AI エージェント（Claude Code・Codex など）にハードウェアを設計させ、できた物を **見て・指して・直させる** ための道具です。

- AI は設計を 1 つのフォルダに書きます: 部品の形（STL）・回路図（SVG）・部品の表（CSV）・解析の図（PNG）・AI の返事（Markdown）
- HardwareAgent の窓は、それをタブで見せます。直したい所を押して一言を書き、AI に「直して」と言います
- AI が守る決まり（正しさ・出典・見せ方）は、設計のフォルダに最初から入っています。読まなくても使えます

> **AI が作った設計は、人が確かめてから作る・使ってください。
> HardwareAgent は何も保証しません（[LICENSE](LICENSE)）。**

## インストール（Windows 10/11・x64）

1. [Releases](https://github.com/kenogawab/HardwareAgent/releases) から `HardwareAgent-<版>-win-x64.zip` と `SHA256SUMS.txt` を取る
2. （推奨）SHA-256 を確かめる。PowerShell で、取ったフォルダで:
   ```powershell
   Get-FileHash .\HardwareAgent-<版>-win-x64.zip -Algorithm SHA256
   ```
   出た `Hash` が `SHA256SUMS.txt` の zip の行と同じなら、壊れずに取れています（大文字・小文字は気にしない）
3. どこかに展開して `HardwareAgent.exe` を開く。入れる手順（インストーラー）はありません。窓の設定は `%LOCALAPPDATA%\HardwareAgent` に置きます
4. exe は **署名していない** ので、「Windows によって PC が保護されました」が出ることがあります。
   「**詳細情報**」→「**実行**」を押してください

窓は Microsoft Edge WebView2 を使います。Windows 11 には入っています。Windows 10 では入っていないことがあります。無いときは、窓が取り方を出します。

ほかに、フォルダで作業できる AI エージェント（[Claude Code](https://claude.com/claude-code)・Codex など）が要ります。
設計に要る道具（Python の build123d・KiCad など）は、AI が入れることがあります。

## 消すとき

1. `HardwareAgent.exe` を展開したフォルダと、`%LOCALAPPDATA%\HardwareAgent` を消す
2. 「.haproj をこの窓で開くようにする」を押したときは、レジストリ エディター（regedit）で次の 2 つのキーも消す:
   `HKEY_CURRENT_USER\Software\Classes\.haproj` と `HKEY_CURRENT_USER\Software\Classes\HardwareAgent.Project`

## 最初の設計

1. 窓の「**新しい設計を始める**」を押し、名前と置き場所を決める（設計のフォルダができ、窓で開く）
2. 窓に出るコマンド（例 `cd -LiteralPath '<フォルダ>'; claude`）をコピーして PowerShell に貼り、AI エージェントに作りたい物を伝える
3. AI が形を出すと、窓に出る
4. 直したい所を押し、一言を書いて印を残す
5. AI に「直して」と言う。AI は印を読んで直し、返事を `answer.md` に書く

前に作った設計は「フォルダを開く」で開きます。「.haproj をこの窓で開くようにする」を 1 回押すと、`<名前>.haproj` のダブルクリックでも開けます。
窓は、Windows の表示言語で始まります（日本語なら日本語、ほかは英語）。右上の「**日本語**」（英語にするときは「**English**」）で切り替えます。

設計は、パソコンの設計のフォルダに置かれます。git や GitHub は無くても使えます。AI は、git で履歴を残すか（「1 つ前に戻して」ができる）を 1 回だけ聞き、上げる（push）のは頼まれたときだけです。

## プロジェクトファイル（.haproj）

設計のフォルダには `<名前>.haproj`（JSON）が 1 つあり、窓に出すタブを書きます。
書き方: [rules/hardware.md の §2](https://github.com/kenogawab/HardwareAgent/blob/main/rules/hardware.md)。例: [examples/](https://github.com/kenogawab/HardwareAgent/tree/main/examples)

## 中身

| 物 | 中身 |
|---|---|
| `app/` | パソコンの窓（C#・WPF ＋ WebView2） |
| `viewer/index.html` | 窓の中身 |
| `rules/hardware.md` | AI が守る決まり（`template/CLAUDE.md`・`template/AGENTS.md` の正本） |
| `template/` | 新しい設計のフォルダ。`python3 scripts/build_template.py` で決まりから作る |
| `examples/` | 設計の例 |

## ライセンス

- HardwareAgent: [MIT](LICENSE)。「HardwareAgent」という名前は MIT ライセンスに含みません（[TRADEMARKS.md](TRADEMARKS.md)）
- `template/`（設計のフォルダにコピーされる物）: [MIT No Attribution（MIT-0）](https://opensource.org/license/mit-0)。あなたの設計に HardwareAgent の条件は残りません。ライセンスのファイルは写さないので、設計のライセンスはあなたが決めます
- 第三者の部品: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)
