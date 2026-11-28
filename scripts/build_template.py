"""設計のひな形の CLAUDE.md・AGENTS.md を、決まり（rules/hardware.md）から作る。

正本は rules/hardware.md の 1 つ。ひな形の 2 つは、先頭の数行 ＋ 決まりの「## 1.」から下。
  python3 scripts/build_template.py          書き出す
  python3 scripts/build_template.py --check  ずれていたら 1 で終わる（CI で使う）
"""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RULES = ROOT / "rules" / "hardware.md"
OUTS = [ROOT / "template" / "CLAUDE.md", ROOT / "template" / "AGENTS.md"]

HEAD = """# ハードウェアの設計のフォルダ

このフォルダは HardwareAgent の設計のフォルダです。利用者が作りたい物を言ったら、AI エージェントは下の決まりに従って設計します。
形はこのフォルダに出し（§2）、利用者は HardwareAgent の窓で見て、印を付けて直させます（§3）。

<!-- この文は HardwareAgent の rules/hardware.md から作った物です（scripts/build_template.py）。直すときは、そちらを直します -->

"""


def build() -> str:
    text = RULES.read_text(encoding="utf-8")
    i = text.find("\n## 1.")
    if i < 0:
        raise SystemExit("rules/hardware.md に「## 1.」が見つかりません")
    return HEAD + text[i + 1:]


def main() -> int:
    want = build()
    if "--check" in sys.argv:
        bad = [p for p in OUTS if not p.exists() or p.read_text(encoding="utf-8") != want]
        for p in bad:
            print(f"ずれています: {p.relative_to(ROOT)}（python3 scripts/build_template.py で作り直す）")
        return 1 if bad else 0
    for p in OUTS:
        p.write_text(want, encoding="utf-8", newline="\n")
        print(f"書きました: {p.relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
