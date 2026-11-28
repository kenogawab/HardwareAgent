# 設計のフォルダ（HardwareAgent）

1. このフォルダで AI エージェント（Claude Code・Codex など）を開き、作りたい物を伝える
2. AI がこのフォルダに形（部品の STL）と、見せる物を書いた `<名前>.haproj` を出す。HardwareAgent の窓でこのフォルダ（か .haproj）を開いて見る
   回路図・部品の表・解析の図なども、AI に頼めば窓のタブに足せる
3. 直したい所を押して印と一言を残し、AI に「直して」と言う
4. AI の返事は `answer.md` にある
5. AI が守る決まりは `CLAUDE.md`（Codex は `AGENTS.md`）。読まなくても使える

## English

1. Open an AI agent (Claude Code, Codex, etc.) in this folder and tell it what you want to make
2. The AI writes the shapes (parts as STL) and a `<name>.haproj` that lists what to show into this folder. Open this folder (or the .haproj) in the HardwareAgent window
   Schematics, parts lists, analysis charts and more can be added as tabs in the window — just ask the AI
3. Click the point you want to change, write a comment, save the mark, then tell the AI "fix it"
4. The AI's reply is in `answer.md` (in the language you wrote in)
5. The rules the AI follows are in `CLAUDE.md` (`AGENTS.md` for Codex). You do not need to read them
   The window starts in your Windows display language (otherwise English). Press 日本語 / English at the top right to switch
