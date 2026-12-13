#!/usr/bin/env python3
"""
Rohbilder für die Store-Screenshots aus dem Emulator (läuft in GitHub Actions, Workflow store-screenshots.yml):

    python3 tools/store_screenshots.py <pfad-zur-debug.apk> <ausgabeordner> [sprache]

Sprache: en (Standard) oder de. Ergebnis im Ausgabeordner, Namen wie in docs/store/screenshots/:
1-tippen.png, 2-vorschlaege.png, 3-emoji.png, 4-einstellungen.png (1080 × 2160).
Danach nach docs/store/screenshots/<sprache>/ kopieren (Deutsch: docs/store/screenshots/) und
`node tools/render_marketing.js` ausführen.

Die Hilfsfunktionen (adb, Tippen, Screenshots) kommen aus tools/emulator_test.py.
"""
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import emulator_test as et  # noqa: E402

TEXTS = {
    # Satz im normalen Feld (danach zeigt die Leiste die Vorhersage fürs nächste Wort),
    # angefangenes Wort im Suchfeld (Leiste mit Vorschlägen), zweite aktive Sprache
    "en": {"sentence": "see you at the cafe ", "partial": "wea", "languages": "en,de"},
    "de": {"sentence": "hallo das haus ", "glide": "gut", "partial": "hau", "languages": "de,en"},
}


def type_on(layout, text):
    keys = et.KEYBOARD.wait_for(layout)
    for ch in text:
        et.tap(keys["Space"] if ch == " " else keys[ch.lower()])


def open_field(lang, cfg, search=False):
    extra = " --ez search true" if search else ""
    et.shell(f"am start -W --activity-clear-task -n {et.TEST_ACTIVITY}{extra}"
             f" --es languages {cfg['languages']} --es language {lang}")
    time.sleep(3)


def main():
    apk, out_dir = sys.argv[1], sys.argv[2]
    lang = sys.argv[3] if len(sys.argv) > 3 else "en"
    cfg = TEXTS[lang]
    os.makedirs(out_dir, exist_ok=True)

    # Gleiche Auflösung wie die bisherigen Rohbilder; Bildschirm aufgeräumt (Uhr 10:00, volle Anzeigen)
    et.shell("wm size 1080x2160")
    et.shell("settings put global sysui_demo_allowed 1", check=False)
    for cmd in ("enter", "clock -e hhmm 1000", "battery -e level 100 -e plugged false",
                "network -e wifi show -e level 4", "notifications -e visible false"):
        name, _, args = cmd.partition(" ")
        et.shell(f"am broadcast -a com.android.systemui.demo -e command {name} {args}".strip(), check=False)

    print(et.adb("install", "-r", apk, timeout=300).strip())
    et.wait_for_ime()
    et.shell(f"ime enable {et.IME}")
    et.shell(f"ime set {et.IME}")
    et.adb("logcat", "-c", check=False)
    et.dismiss_system_dialogs()

    # Sprachen über das Testfeld setzen; erscheint die Tastatur nicht im gewünschten Layout, neu laden
    keys = None
    for attempt in range(4):
        open_field(lang, cfg)
        try:
            keys = et.KEYBOARD.wait_for(lang, timeout=60)
            break
        except RuntimeError:
            et.KEYBOARD.refresh()
            print(f"Versuch {attempt + 1}: Layout {lang} nicht da, gemeldet: {sorted(et.KEYBOARD.layouts)}",
                  "– Tastatur:", et.shell("settings get secure default_input_method", check=False).strip())
            et.dismiss_system_dialogs()
            et.shell(f"am force-stop {et.PACKAGE}")
            time.sleep(2)
            et.shell(f"ime enable {et.IME}", check=False)
            et.shell(f"ime set {et.IME}", check=False)
            et.KEYBOARD.layouts.clear()
            et.adb("logcat", "-c", check=False)
    if keys is None:
        et.screenshot(out_dir, "fehler")
        raise RuntimeError(f"Tastatur mit Layout {lang} erscheint nicht")
    time.sleep(5)  # Wörterbuch und Sprachmodell laden im Hintergrund
    print(f"Layout {lang}: {len(keys)} Tasten")

    # 1: Satz getippt, Leiste mit Vorhersage
    type_on(lang, cfg["sentence"])
    if cfg.get("glide"):
        et.glide(None, cfg["glide"])  # nutzt das deutsche Layout, deshalb nur bei de eingetragen
    time.sleep(1.5)
    et.screenshot(out_dir, "1-tippen")
    print("Feld:", et.field_text())

    # 3: Emoji-Tastatur über demselben Text
    et.tap(et.KEYBOARD.wait_for(lang)["Emoji"])
    time.sleep(2.5)
    et.screenshot(out_dir, "3-emoji")
    et.shell("input keyevent KEYCODE_BACK", check=False)
    time.sleep(1)

    # 2: Suchfeld mit angefangenem Wort, Leiste mit Vorschlägen
    open_field(lang, cfg, search=True)
    type_on(lang, cfg["partial"])
    time.sleep(1.5)
    et.screenshot(out_dir, "2-vorschlaege")
    print("Suchfeld:", et.field_text())

    # 4: Startseite der Einstellungen (Oberfläche in der Systemsprache des Emulators)
    et.shell("input keyevent KEYCODE_BACK", check=False)
    et.shell(f"am start -W --activity-clear-task -n {et.PACKAGE}/{et.PACKAGE}.SettingsActivity")
    time.sleep(3)
    et.screenshot(out_dir, "4-einstellungen")

    et.shell("am broadcast -a com.android.systemui.demo -e command exit", check=False)
    et.shell("wm size reset", check=False)
    # Bilder zusätzlich ins Log (base64), weil Artefakte nicht überall herunterladbar sind
    import base64
    for name in sorted(os.listdir(out_dir)):
        if name.endswith(".png"):
            with open(os.path.join(out_dir, name), "rb") as f:
                data = base64.b64encode(f.read()).decode()
            for i in range(0, len(data), 3000):
                print(f"SCREENSHOT {name} {i // 3000} {data[i:i + 3000]}")

    found = et.crashes()
    if found:
        print("Abstürze:", "; ".join(found[:3]))
        sys.exit(1)


if __name__ == "__main__":
    main()
