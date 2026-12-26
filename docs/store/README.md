# Store-Material für zBoard und die Plugin-Apps

Alles, was die App-Stores brauchen – für **zBoard**, **zBoard DeepL**, **zBoard Pen** und **zBoard Sync**,
jeweils auf Deutsch (de-DE) und Englisch (en-US).

Regel für alle Stores: Die Marke „Gboard“ nicht nennen und zBoard nicht als Kopie bewerben. Verglichen wird nur mit
„üblichen Cloud-Tastaturen“. Das „z“ in zBoard ist in allen Grafiken weiß oder schwarz.

## Wo liegt was

Die Texte und Bilder liegen im **fastlane-Format**. F-Droid und IzzyOnDroid lesen es direkt aus dem Repo,
`fastlane supply` lädt es in die Play Console, und für alle anderen Stores kopierst du die Texte von dort.

| App | Ordner | Paketname |
| --- | --- | --- |
| zBoard | `fastlane/metadata/android/<locale>/` | `de.World_of_Bytes.zBoard` |
| zBoard DeepL | `plugin-apps/DeepL/fastlane/metadata/android/<locale>/` | `de.World_of_Bytes.zBoard.DeepL` |
| zBoard Pen | `plugin-apps/Pen/fastlane/metadata/android/<locale>/` | `de.World_of_Bytes.zBoard.Pen` |
| zBoard Sync | `plugin-apps/Sync/fastlane/metadata/android/<locale>/` | `de.World_of_Bytes.zBoard.Sync` |
| zBoard Voice | `plugin-apps/Voice/fastlane/metadata/android/<locale>/` | `de.World_of_Bytes.zBoard.Voice` |
| zBoard Reader | `plugin-apps/Reader/fastlane/metadata/android/<locale>/` | `de.World_of_Bytes.zBoard.Reader` |

Je Sprache: `title.txt` (≤ 30 Zeichen), `short_description.txt` (≤ 80), `full_description.txt` (≤ 4000),
`changelogs/<versionCode>.txt` (≤ 500), `images/icon.png` (512 × 512), `images/featureGraphic.png` (1024 × 500),
bei zBoard zusätzlich `images/phoneScreenshots/1–4.png` (1080 × 1920, mit Überschrift im Geräterahmen).

Weitere Dateien in `docs/store/assets/`:

| Datei | Wofür |
| --- | --- |
| `<app>-icon-512.png` | Play, Samsung, Amazon (großes Symbol), Huawei |
| `<app>-icon-216.png` | Huawei AppGallery |
| `<app>-icon-114.png` | Amazon (kleines Symbol) |
| `social-de.png`, `social-en.png` | 1200 × 630: Website (Open Graph), Mastodon, LinkedIn, GitHub-Social-Preview |

Alle Grafiken neu erzeugen (nach neuen Screenshots oder Logo-Änderungen): `node tools/render_marketing.js`
(braucht Playwright mit Chromium). Die Store-Screenshots entstehen aus den Rohbildern in `docs/store/screenshots/`
(Deutsch) und `docs/store/screenshots/en/` (Englisch). Neue Rohbilder macht der Workflow **Store-Screenshots**
(`tools/store_screenshots.py`, von Hand starten oder Push auf einen Branch `store/…`); die Bilder stehen als Artefakt
und base64 im Log. Keine Preis- oder Werbewörter („free“, „best“, „#1“) in Titel, Symbol und Grafiken – Google Play lehnt das ab.

## Welche App in welchen Store

| Store | zBoard | DeepL | Pen | Sync | Voice | Format |
| --- | --- | --- | --- | --- | --- | --- |
| Google Play | ✓ | ✓ | ✓ | ✓ | ✓ | AAB |
| F-Droid | ✓ ¹ | ✓ Anti-Feature *NonFreeNet* | ✗ ² | ✓ Anti-Feature *NonFreeNet* | ✓ | baut selbst aus dem Quellcode |
| IzzyOnDroid | ✓ | ✓ | ✗ ² | ✓ | ✓ | APK aus dem GitHub-Release |
| Samsung Galaxy Store | ✓ | ✓ | ✓ | ✓ | ✓ | APK ³ |
| Amazon Appstore | ✓ | ✓ | ⚠ ⁴ | ✓ | ✓ | APK |
| Huawei AppGallery | ✓ | ✓ | ⚠ ⁴ | ✓ | ✓ | APK |
| GitHub Releases | ✓ | ✓ | ✓ | ✓ | ✓ | APK (macht der Release-Workflow) |

1. F-Droid baut jede App selbst. Ein .NET-for-Android-Build ist dort ungewöhnlich (SDK und Android-Workload werden
   heruntergeladen) – vor dem Merge Request mit dem F-Droid-Team klären. IzzyOnDroid ist der schnellere Weg.
2. zBoard Pen nutzt Google ML Kit, das nicht quelloffen ist und Nutzungsdaten an Google sendet. Das schließt F-Droid
   aus und voraussichtlich auch IzzyOnDroid.
3. Samsung nimmt keine App Bundles an. Für kostenlose Apps ist trotzdem der Status „Commercial Seller“ nötig.
   Mit mehr als einem Vertriebsland muss die Beschreibung auf Englisch sein.
4. Fire-Tablets und neue Huawei-Geräte haben keine Google-Dienste. Vor dem Einreichen auf so einem Gerät prüfen, ob
   ML Kit die Schriftmodelle laden kann. Wenn nicht: Pen in diesen Stores weglassen.

## Store-spezifische Felder

### Google Play

- Titel, Kurz- und Langbeschreibung, Changelog: aus den fastlane-Dateien.
- Kategorie: Tools. Werbung: Nein. In-App-Käufe: Nein. Website: https://world-of-bytes.de
- Datenschutzerklärung: https://world-of-bytes.de/zboard/datenschutz (Inhalt: `docs/PRIVACY.md`, Seite: `docs/website/zboard/datenschutz/index.html`, liegt auch als `zboard-datenschutz.html` am Release; von Hand als `/zboard/datenschutz/index.html` zu goneo hochladen) – gilt für alle vier Apps. Plugins mit Sprungmarke: `#sync`, `#pen`, `#deepl`.
- Datensicherheit: siehe `data-safety.md` (zBoard und Plugins).
- **zBoard Reader** nutzt die AccessibilityService API: In der Play Console das Formular dazu ausfüllen, mit einem Video,
  das den Hinweis in der App, Zustimmen, Ablehnen und das Vorlesen zeigt
  ([Vorgaben](https://support.google.com/googleplay/android-developer/answer/10964491)). `isAccessibilityTool` bleibt
  weg: Das ist Apps vorbehalten, deren Hauptzweck die Hilfe bei Behinderungen ist. Mit dem erweiterten Schutz von
  Android 17 lässt sich die Bedienungshilfe deshalb nicht einschalten.
- Mindestens 2 Screenshots je App. Für die Plugins fehlen sie noch – siehe „Offen“.

### F-Droid / IzzyOnDroid

Liest Texte und Bilder aus `fastlane/` im Repo, bei den Plugins aus `plugin-apps/<Plugin>/fastlane/`
(im F-Droid-Build-Rezept `subdir: plugin-apps/<Plugin>` angeben). Nichts zusätzlich hochzuladen.

### Samsung Galaxy Store

- Titel: wie Play. Beschreibung: `full_description.txt` (max. 4000 Byte – bei Umlauten etwas Luft lassen).
- Icon: 512 × 512. Screenshots: dieselben wie bei Play. Kategorie: Tools / Utilities.
- Tags: `keyboard, tastatur, privacy, offline, open source, glide typing, emoji`
  (Plugins zusätzlich: DeepL → `translate, übersetzen`, Pen → `handwriting, handschrift, stylus`, Sync → `sync, backup, cloud`).

### Amazon Appstore

- Display Title: wie Play. Short description (max. 1200): die ersten beiden Absätze von `full_description.txt`.
  Long description: `full_description.txt`.
- Icons: `<app>-icon-114.png` und `<app>-icon-512.png`. Mindestens 3 Screenshots.
- **Product feature bullets** (3–10 Zeilen):

zBoard (de):
```
Komplett offline – keine Internet-Berechtigung, keine Werbung, kein Tracking
Wortvorschläge und Autokorrektur in 18 Sprachen, bis zu drei gleichzeitig
Wischeingabe, Cursor per Leertaste, Wort-Löschen per Wischen
Persönliches Wörterbuch mit Kürzeln und Wortfolgen-Vorschläge
Über 1.800 Emoji mit Suche, Zwischenablage-Verlauf, Spracheingabe
Designs mit eigenem Bild, schwebende und geteilte Tastatur
Open Source (BSD-2-Clause)
```
zBoard (en):
```
Fully offline – no internet permission, no ads, no tracking
Suggestions and auto-correction in 18 languages, up to three at once
Glide typing, space-bar cursor, swipe to delete words
Personal dictionary with shortcuts and phrase suggestions
Over 1,800 emoji with search, clipboard history, voice typing
Themes with your own image, floating and split keyboard
Open source (BSD 2-Clause)
```
zBoard DeepL (en): `Translate in any app without switching` · `15 target languages` · `Works with a free DeepL API key` · `Text only leaves the device when you tap Translate` · `Undo restores the original`
zBoard Pen (en): `Handwriting in 18 languages` · `Recognition on the device` · `Up to eight suggestions per word` · `Great for tablets and stylus devices`
zBoard Voice (en): `Voice typing on the device with Whisper` · `One speech model for 18 languages` · `Recordings are never stored` · `No microphone permission of its own`
zBoard Sync (en): `Google Drive, OneDrive, Dropbox or WebDAV` · `Merges learned words – nothing gets lost` · `No servers of ours, no account with us` · `Sign-in data encrypted on the device`

- Keywords: `keyboard, tastatur, privacy, offline, open source, glide, swipe, emoji, autocorrect`

### Huawei AppGallery

- App-Name: wie Play. **Kurzvorstellung** (max. 80): `short_description.txt` passt 1:1.
  Vorstellung: `full_description.txt`.
- Icon: `<app>-icon-216.png` oder 512. Mindestens 3 Screenshots, sie müssen die echte App zeigen.

## Offen vor dem Einreichen

- **Screenshots der Plugins** (Play: mindestens 2, Amazon/Huawei: mindestens 3) – auf einem echten Gerät aufnehmen und
  in `plugin-apps/<Plugin>/fastlane/metadata/android/<locale>/images/phoneScreenshots/` legen:
  - DeepL: Einrichtung (Schlüssel, Zielsprachen) · Puzzle-Menü über der Tastatur · übersetzter Text mit „Rückgängig“
  - Pen: Schreibfläche mit Vorschlägen · Modellverwaltung in der App · Ergebnis im Textfeld
  - Sync: Anbieterauswahl · verbundener Speicher · „Jetzt synchronisieren“ in zBoard
- **Englische zBoard-Screenshots**: Die Rohbilder zeigen ein deutsches Layout; für en-US einmal mit englischem
  Layout und Text aufnehmen, als `docs/store/screenshots/en/` ablegen und im Skript eintragen.
- **Neue Funktionen zeigen**: ein Screenshot mit eigenem Design oder schwebender Tastatur würde die Reihe stärken.
- DeepL-Plugin: Der Markenhinweis steht am Ende der Beschreibung. Sollte ein Store den Namen beanstanden, Titel auf
  „zBoard Translate“ ändern und DeepL nur in der Beschreibung nennen.

## Ankündigung zum Start

Kurztext für Mastodon, LinkedIn, Website (Bild: `assets/social-de.png` bzw. `social-en.png`):

> zBoard 1.0 ist da: eine freie Android-Tastatur, die komplett offline arbeitet. Wortvorschläge in 18 Sprachen,
> Wischeingabe, Emoji, Zwischenablage, eigene Designs – und kein Byte verlässt dein Gerät. Wer mehr will, holt sich
> Plugins für Übersetzen, Handschrift oder Synchronisation. Open Source unter BSD-Lizenz.
> github.com/World-of-Bytes/zBoard

> zBoard 1.0 is here: a free Android keyboard that works completely offline. Suggestions in 18 languages, glide typing,
> emoji, clipboard, custom themes – and not a single byte leaves your device. Want more? Add plugins for translation,
> handwriting or sync. Open source under the BSD license.
> github.com/World-of-Bytes/zBoard

Hashtags: `#Android #OpenSource #Privacy #FOSS #Tastatur`
