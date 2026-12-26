# Datenschutzerklärung für zBoard

*Stand: 26. Dezember 2026 · English version below*

zBoard ist eine Tastatur-App für Android von World of Bytes, Patrick Zeriadtke, Dickhardtstr. 52, 12159 Berlin
(kontakt@world-of-bytes.de). Diese Erklärung gilt für zBoard (`de.World_of_Bytes.zBoard`) und die Plugin-Apps
zBoard Sync (`….Sync`), zBoard Pen (`….Pen`), zBoard Voice (`….Voice`), zBoard Reader
(`….Reader`) und zBoard DeepL (`….DeepL`).

Veröffentlicht unter https://world-of-bytes.de/zboard/datenschutz/ – Quelle der Seite:
[docs/website/zboard/datenschutz/index.html](website/zboard/datenschutz/index.html). Bei Änderungen beide anpassen.

## Kurz gesagt

zBoard erhebt, speichert und überträgt **keine** personenbezogenen Daten an World of Bytes oder an Dritte.
Die App hat keine Internet-Berechtigung und kann deshalb selbst nichts ins Internet senden.

## Was auf dem Gerät gespeichert wird

- **Gelernte Wörter und Wortfolgen**, damit Vorschläge zu deinem Schreibstil passen. Die Daten bleiben in dem
  geschützten App-Speicher auf deinem Gerät. In Passwort-, E-Mail-, Adress- und Zahlenfeldern sowie in Feldern, in
  denen die App das Lernen untersagt (Inkognito-Modus), lernt zBoard nichts. Du kannst das Lernen ausschalten und
  alles Gelernte in den Einstellungen unter „Wörterbuch“ löschen.
- **E-Mail-Adressen**, die du in E-Mail-Feldern eingibst, damit zBoard sie dort wieder vorschlagen kann (höchstens 50,
  im geschützten App-Speicher). Nicht in Inkognito-Fenstern und Feldern, in denen die App das Lernen untersagt.
  Einzelne Adressen entfernst du per langem Druck in der Vorschlagsleiste, alle unter „Wörterbuch“; dort lässt sich
  das Merken auch ausschalten.
- **Zwischenablage-Verlauf**: Kopierte Texte werden eine Stunde lang nur im Arbeitsspeicher gehalten. Gespeichert
  werden nur Einträge, die du selbst anheftest. Als vertraulich markierte Inhalte (z. B. aus Passwort-Managern)
  und Kopien aus Passwortfeldern übernimmt zBoard nie. Der Verlauf lässt sich in den Einstellungen ausschalten.
- **Zuletzt verwendete Emoji** und deine **Einstellungen**.

Beim Deinstallieren der App löscht Android alle diese Daten.

## Sichern und wiederherstellen

Unter „Sichern & wiederherstellen“ kannst du selbst eine Sicherungsdatei erstellen (Einstellungen, gelernte Wörter,
E-Mail-Adressen, angeheftete Zwischenablage – jeweils abwählbar). Den Speicherort wählst du in der Dateiauswahl des
Systems; landet die Datei in einem Cloud-Speicher, gelten dessen Bedingungen. zBoard überträgt dabei nichts an World
of Bytes oder Dritte. Die Datei ist nicht verschlüsselt – bewahre sie entsprechend sorgfältig auf.

## Synchronisation (Plugin „zBoard Sync“)

Installierst du die separate App „zBoard Sync“ und schaltest die Synchronisation ein, übergibt zBoard deine
Einstellungen, gelernten Wörter und E-Mail-Adressen an diese App. Sie speichert sie als Datei in dem Cloud-Speicher,
den du gewählt hast (Google Drive, OneDrive, Dropbox oder ein WebDAV-Server wie HiDrive); es gilt dessen
Datenschutzerklärung. World of Bytes erhält nichts. Die Anmeldedaten bleiben verschlüsselt auf deinem Gerät; Abmelden
in zBoard Sync löscht sie. Um die Daten aus der Cloud zu entfernen, lösche dort die Datei `zboard-sync.zip` (bei
Google Drive: Drive-Einstellungen → Apps verwalten → zBoard Sync → Ausgeblendete App-Daten löschen).

zBoard Sync fordert bei Google nur den Bereich `drive.appdata` an (eigene Datei im versteckten App-Ordner, kein
Zugriff auf andere Dateien oder das Profil). Die Datei dient nur der Synchronisation, wird nicht weitergegeben, nicht
für Werbung genutzt, nicht verkauft und nicht zum Training von KI-Modellen verwendet. Die Nutzung und Übermittlung
von Informationen, die zBoard Sync über Google-APIs erhält, entspricht der
[Google API Services User Data Policy](https://developers.google.com/terms/api-services-user-data-policy),
einschließlich der Anforderungen zur eingeschränkten Nutzung („Limited Use“).

## Handschrift (Plugin „zBoard Pen“)

Installierst du die separate App „zBoard Pen“ und schaltest sie ein, übergibt zBoard ihr, was du auf der
Schreibfläche schreibst (die Striche), und bis zu 20 Zeichen vor dem Cursor. zBoard Pen erkennt den Text mit Google ML
Kit auf dem Gerät; die Striche verlassen das Gerät nicht. Internet nutzt zBoard Pen, um die Schriftmodelle der
Sprachen von Google zu laden. Google ML Kit kann dabei und bei der Nutzung anonyme Nutzungsdaten (z. B. Laufzeiten,
Fehler, Geräteangaben) an Google senden; es gilt die Datenschutzerklärung von Google. World of Bytes erhält nichts.

## Spracheingabe

Wenn du auf das Mikrofon tippst, nutzt zBoard die Spracherkennung, die auf deinem Gerät installiert ist
(z. B. von Google oder dem Gerätehersteller). zBoard selbst zeichnet dabei nichts auf und speichert keine Audiodaten.
Standardmäßig fordert zBoard eine Erkennung **auf dem Gerät** an. Schaltest du „Nur Offline-Erkennung“ aus, kann der
Erkennungsdienst die Sprache zur Verarbeitung an seinen Anbieter senden. Dafür gilt dessen Datenschutzerklärung.

Hast du das Plugin „zBoard Voice“ eingeschaltet und erkennt dein Gerät die Sprache nicht offline, nimmt zBoard nach
dem Tippen auf das Mikrofon selbst auf (höchstens 60 Sekunden, bis zur nächsten Sprechpause) und übergibt die Aufnahme
an zBoard Voice. Sie liegt nur im Arbeitsspeicher und wird nach dem Erkennen verworfen.

Die Berechtigung für das Mikrofon fragt zBoard erst beim ersten Tippen auf das Mikrofon ab.

## Spracherkennung (Plugin „zBoard Voice“)

zBoard Voice erkennt die Aufnahme mit Whisper auf dem Gerät. Weder die Aufnahme noch der Text verlassen das Gerät oder
werden gespeichert; eine eigene Mikrofon-Berechtigung hat die App nicht. Internet nutzt zBoard Voice nur, wenn du ein
Sprachmodell lädst: Es kommt von Hugging Face, Inc. (USA), die dabei technisch notwendige Daten wie deine IP-Adresse
erhält; es gilt die Datenschutzerklärung von Hugging Face. World of Bytes erhält nichts.

## Antworten vorlesen (Plugin „zBoard Reader“)

Hast du „zBoard Reader“ eingeschaltet, übergibt zBoard ihm nach jedem Diktat den diktierten Text und den Namen der App,
in die du diktiert hast (nie aus Passwortfeldern). zBoard Reader liest dann über die Bedienungshilfen von Android den
sichtbaren Text dieser App, auch Nachrichten anderer, bis die nächste Antwort vorgelesen ist. Er wartet höchstens je
zehn Minuten auf das Abschicken und auf die Antwort. Vorher und danach liest er nichts. Der Text geht nur an die
Sprachausgabe, die auf deinem Gerät eingestellt ist (z. B. von Google; für sie gilt die Datenschutzerklärung ihres
Anbieters). zBoard Reader speichert ihn nicht und hat keine Internet-Berechtigung. World of Bytes erhält nichts. Die App
liest erst, wenn du in ihr zugestimmt und sie in den Bedienungshilfen eingeschaltet hast; beides kannst du jederzeit
zurücknehmen.

## Plugins

zBoard kann um Plugins erweitert werden – eigene Apps wie „zBoard DeepL“, die z. B. Internet zum Übersetzen nutzen.
zBoard selbst bekommt dadurch keinen Internetzugriff. Ein Plugin erhält nur Text, wenn du es in den Einstellungen
eingeschaltet hast und in der Leiste eine seiner Aktionen antippst (markierter Text oder Inhalt des Felds, nie aus
Passwortfeldern). Für Plugins anderer Herausgeber gilt deren eigene Datenschutzerklärung.

## Übersetzen (Plugin „zBoard DeepL“)

Nur wenn du in der Leiste eine Übersetzung antippst, sendet zBoard DeepL den markierten Text bzw. den Inhalt des
Felds, die Zielsprache und deinen eigenen DeepL-API-Schlüssel per HTTPS direkt an die DeepL SE, Maarweg 165,
50825 Köln. Es gilt die Datenschutzerklärung von DeepL; wie lange DeepL Texte speichert, hängt von deinem Tarif ab
(API Free oder Pro). Der Schlüssel liegt im geschützten App-Speicher und wird nur an DeepL gesendet. World of Bytes
erhält nichts.

## Google Play

Für Download und Updates ist Google verantwortlich. In der Play Console sieht World of Bytes nur zusammengefasste
Statistiken (Installationen, Bewertungen, Absturz- und Leistungsberichte von Nutzern, die das in Android erlaubt
haben) – ohne eingegebene Texte – und nutzt sie nur zur Fehlerbehebung.

## Berechtigungen

| Berechtigung | Zweck |
| --- | --- |
| Mikrofon (`RECORD_AUDIO`) | Spracheingabe, nur auf deinen Wunsch |
| Vibration (`VIBRATE`) | Haptisches Feedback beim Tippen |

## Deine Rechte

Auskunft, Berichtigung, Löschung, Einschränkung, Datenübertragbarkeit und Widerspruch (Art. 15–21 DSGVO) über
kontakt@world-of-bytes.de. Beschwerde z. B. bei der Berliner Beauftragten für Datenschutz und Informationsfreiheit.
Übermittlungen an Cloud-Anbieter, DeepL oder den Erkennungsdienst erfolgen nur, weil du die Funktion einrichtest
oder auslöst (Art. 6 Abs. 1 lit. b DSGVO); für die Verarbeitung dort sind diese Anbieter verantwortlich.

## Kontakt

World of Bytes, Patrick Zeriadtke · Dickhardtstr. 52, 12159 Berlin · kontakt@world-of-bytes.de

---

# Privacy policy for zBoard

*Last updated: 26 December 2026*

zBoard is a keyboard app for Android by World of Bytes, Patrick Zeriadtke, Dickhardtstr. 52, 12159 Berlin, Germany
(kontakt@world-of-bytes.de). This policy covers zBoard (`de.World_of_Bytes.zBoard`) and the plugin apps
zBoard Sync (`….Sync`), zBoard Pen (`….Pen`), zBoard Voice (`….Voice`), zBoard Reader
(`….Reader`) and zBoard DeepL (`….DeepL`).

Published at https://world-of-bytes.de/zboard/datenschutz/ – source of the page:
[docs/website/zboard/datenschutz/index.html](website/zboard/datenschutz/index.html). Keep both in sync.

## In short

zBoard does **not** collect, store or transmit any personal data to World of Bytes or third parties.
The app has no internet permission, so it cannot send anything to the internet itself.

## What is stored on your device

- **Learned words and phrases**, so suggestions match the way you write. The data stays in the app's private storage
  on your device. zBoard learns nothing in password, email, address and number fields, or in fields where the app
  disallows learning (incognito mode). You can turn learning off and delete everything learned under
  "Dictionary" in the settings.
- **Email addresses** you enter in email fields, so zBoard can suggest them there again (at most 50, in the app's
  private storage). Not in incognito windows or fields where the app disallows learning. Remove a single address by
  long-pressing it in the suggestion bar, or all of them under "Dictionary", where you can also turn this off.
- **Clipboard history**: copied text is kept in memory only, for one hour. Only items you pin are saved.
  zBoard never takes content marked as sensitive (e.g. from password managers) or copies from password fields.
  You can turn the history off.
- **Recently used emoji** and your **settings**.

Android deletes all of this data when you uninstall the app.

## Backup and restore

Under "Backup & restore" you can create a backup file yourself (settings, learned words, email addresses, pinned
clipboard items – each optional). You choose where it is saved in the system file picker; if it ends up in a cloud
storage service, that service's terms apply. zBoard sends nothing to World of Bytes or third parties. The file is not
encrypted, so keep it somewhere safe.

## Sync (plugin "zBoard Sync")

If you install the separate app "zBoard Sync" and turn on sync, zBoard hands your settings, learned words and email
addresses to that app, which stores them as a file in the cloud storage you chose (Google Drive, OneDrive, Dropbox or
a WebDAV server such as HiDrive). That provider's privacy policy applies. World of Bytes receives nothing. The sign-in
data stays encrypted on your device; signing out in zBoard Sync deletes it. To remove the data from the cloud, delete
the file `zboard-sync.zip` there (for Google Drive: Drive settings → Manage apps → zBoard Sync → Delete hidden data).

zBoard Sync requests only the Google scope `drive.appdata` (its own file in the hidden app folder, no access to other
files or your profile). The file is used only for sync; it is not shared, not used for advertising, not sold and not
used to train AI models. zBoard Sync's use and transfer of information received from Google APIs adheres to the
[Google API Services User Data Policy](https://developers.google.com/terms/api-services-user-data-policy),
including the Limited Use requirements.

## Handwriting (plugin "zBoard Pen")

If you install the separate app "zBoard Pen" and turn it on, zBoard hands it what you write on the writing area (the
strokes) and up to 20 characters before the cursor. zBoard Pen recognizes the text with Google ML Kit on the device;
the strokes do not leave the device. zBoard Pen uses the internet to download the languages' handwriting models from
Google. Google ML Kit may send anonymous usage data (such as timings, errors, device details) to Google in the
process and during use; Google's privacy policy applies. World of Bytes receives nothing.

## Voice typing

When you tap the microphone, zBoard uses the speech recognition installed on your device (e.g. from Google or your
device manufacturer). zBoard itself does not record or store any audio in this case. By default zBoard requests **on-device**
recognition. If you turn off "Offline recognition only", the recognition service may send your speech to its
provider for processing; that provider's privacy policy applies.

If you have turned on the plugin "zBoard Voice" and your device can't recognize the language offline, zBoard records
the audio itself after you tap the microphone (at most 60 seconds, until you pause) and hands the recording to zBoard
Voice. It is only kept in memory and discarded after recognition.

zBoard asks for the microphone permission only when you first tap the microphone.

## Speech recognition (plugin "zBoard Voice")

zBoard Voice recognizes the recording with Whisper on the device. Neither the recording nor the text leaves the device
or is stored; the app has no microphone permission of its own. zBoard Voice only uses the internet when you download a
speech model: it comes from Hugging Face, Inc. (USA), which receives technically necessary data such as your IP
address; Hugging Face's privacy policy applies. World of Bytes receives nothing.

## Reading answers aloud (plugin "zBoard Reader")

If you have turned on "zBoard Reader", zBoard hands it the dictated text and the name of the app you dictated into after
each dictation (never from password fields). zBoard Reader then uses Android's accessibility features to read the visible
text of that app, including other people's messages, until the next answer has been read aloud. It waits at most ten
minutes each for you to send and for the answer. It reads nothing before or after that. The text only goes to the
text-to-speech engine set on your device (e.g. from Google; its provider's privacy policy applies). zBoard Reader does
not store it and has no internet permission. World of Bytes receives nothing. The app only reads after you have agreed in
it and turned it on in the accessibility settings; you can withdraw both at any time.

## Plugins

zBoard can be extended with plugins – separate apps such as “zBoard DeepL” that use e.g. the internet to translate.
zBoard itself does not gain internet access. A plugin only receives text when you have turned it on in the settings
and tap one of its actions in the bar (the selected text or the field's content, never from password fields). What
plugins from other publishers are governed by their own privacy policies.

## Translation (plugin "zBoard DeepL")

Only when you tap a translation in the bar does zBoard DeepL send the selected text or the field's content, the
target language and your own DeepL API key over HTTPS directly to DeepL SE, Maarweg 165, 50825 Cologne, Germany.
DeepL's privacy policy applies; how long DeepL keeps texts depends on your plan (API Free or Pro). The key is kept in
the app's private storage and only sent to DeepL. World of Bytes receives nothing.

## Google Play

Google is responsible for downloads and updates. In the Play Console, World of Bytes only sees aggregated statistics
(installs, ratings, crash and performance reports from users who allowed this in Android) – without any typed text –
and uses them only to fix bugs.

## Permissions

| Permission | Purpose |
| --- | --- |
| Microphone (`RECORD_AUDIO`) | Voice typing, only when you ask for it |
| Vibration (`VIBRATE`) | Haptic feedback while typing |

## Your rights

Access, rectification, erasure, restriction, data portability and objection (Art. 15–21 GDPR) via
kontakt@world-of-bytes.de. You may complain e.g. to the Berlin Commissioner for Data Protection and Freedom of
Information. Data is sent to cloud providers, DeepL or the recognition service only because you set up or trigger
the feature (Art. 6(1)(b) GDPR); those providers are responsible for their processing.

## Contact

World of Bytes, Patrick Zeriadtke · Dickhardtstr. 52, 12159 Berlin, Germany · kontakt@world-of-bytes.de
