"""Rifà open-soundboard.json, il file da importare in PhoneBox, da pagina.html."""
import json
from pathlib import Path

here = Path(__file__).parent
widget = {"type": "html", "x": 0, "y": 0, "w": 12, "h": 6,
          "options": {"html": (here / "pagina.html").read_text("utf-8"), "url": "", "transparent": True, "swipe": True}}
page = {"phonebox": "pages", "version": 1, "pages": [{"title": "Suoni", "icon": "🔊", "widgets": [widget]}]}
(here / "open-soundboard.json").write_text(json.dumps(page, ensure_ascii=False, indent=2) + "\n", "utf-8", newline="\n")
