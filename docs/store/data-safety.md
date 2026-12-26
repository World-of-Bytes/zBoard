# Angaben für die Play Console

## Datensicherheit (Data safety)

| Frage | Antwort |
| --- | --- |
| Erhebt oder teilt deine App erforderliche Nutzerdatentypen? | **Nein** |
| Werden alle Nutzerdaten bei der Übertragung verschlüsselt? | entfällt (keine Übertragung) |
| Können Nutzer das Löschen ihrer Daten anfordern? | Daten liegen nur auf dem Gerät; Löschen in der App unter „Wörterbuch“ bzw. durch Deinstallieren |

Begründung: zBoard hat keine Internet-Berechtigung. Gelernte Wörter, angeheftete Zwischenablage-Einträge und
Einstellungen bleiben auf dem Gerät. Eine Sicherungsdatei erstellt nur der Nutzer selbst und legt sie über die
Dateiauswahl des Systems ab; zBoard überträgt sie nirgendwohin. Daten, die nur auf dem Gerät verarbeitet werden, gelten bei Google nicht als
„erhoben“. Die Spracheingabe läuft über den Erkennungsdienst des Systems; zBoard selbst überträgt nichts.

## App-Inhalte

| Bereich | Antwort |
| --- | --- |
| Datenschutzerklärung | URL der veröffentlichten `docs/PRIVACY.md` |
| Werbung | Enthält keine Werbung |
| App-Zugriff | Alle Funktionen ohne Anmeldung verfügbar |
| Einstufung des Inhalts (IARC) | Fragebogen: Kategorie „Dienstprogramm/Tools“, alle Fragen zu Gewalt, Sex, Glücksspiel usw. mit Nein → USK 0 / PEGI 3 |
| Zielgruppe | 13 Jahre und älter (vermeidet die zusätzlichen Familien-Richtlinien) |
| Nachrichten-App, Behörden-App, Finanz-App, Gesundheits-App | Nein |
| Berechtigung „Mikrofon“ | Wird nur für die Spracheingabe auf Wunsch genutzt (in der Datenschutzerklärung beschrieben) |

## Hinweis für Tastatur-Apps

Google prüft Tastaturen genauer, weil sie alle Eingaben sehen. Hilfreich für die Prüfung:
keine Internet-Berechtigung, Lernen abschaltbar, keine Speicherung in Passwortfeldern, Quellcode öffentlich.

## Datensicherheit der Plugin-Apps

Vorschlag – die Plugins haben anders als zBoard eine Internet-Berechtigung. Was ein Plugin vom Gerät überträgt, gilt
bei Google als „erhoben“, auch wenn es nur an einen Dienst geht, den der Nutzer selbst gewählt hat. Eine solche vom
Nutzer ausgelöste Übertragung an einen Dritten gilt dagegen nicht als „Teilen“. Die Verantwortung für die Angaben
liegt beim Herausgeber; bitte vor dem Absenden mit `docs/PRIVACY.md` abgleichen.

Für alle: Verschlüsselung bei der Übertragung **Ja** (nur HTTPS) · Keine Werbung · Alle Funktionen ohne Konto bei
uns · Zielgruppe 13+ · IARC wie zBoard.

### zBoard DeepL

| Datentyp | Erhoben | Geteilt | Kurzlebig verarbeitet | Pflicht/optional | Zweck |
| --- | --- | --- | --- | --- | --- |
| App-Aktivitäten → Sonstige nutzergenerierte Inhalte (zu übersetzender Text) | Ja | Nein (vom Nutzer ausgelöst) | Ja | Optional | App-Funktionen |

Löschen: nichts gespeichert; API-Schlüssel wird mit der App gelöscht.

### zBoard Pen

| Datentyp | Erhoben | Geteilt | Kurzlebig verarbeitet | Pflicht/optional | Zweck |
| --- | --- | --- | --- | --- | --- |
| App-Info und -Leistung → Diagnosedaten (ML Kit: Gerätemodell, Laufzeiten, Fehlercodes, eingestellte Sprachen) | Ja | Nein | Nein | Pflicht | Analysen |

Die Striche selbst verlassen das Gerät nicht. Google beschreibt die von ML Kit erhobenen Daten unter
https://developers.google.com/ml-kit/android-data-disclosure.

### zBoard Voice

Keine Daten erhoben, keine geteilt: Aufnahme und Text bleiben auf dem Gerät. Beim Laden des Sprachmodells sieht Hugging
Face nur die IP-Adresse.

### zBoard Reader

Keine Daten erhoben, keine geteilt: Der gelesene Text geht nur an die Sprachausgabe auf dem Gerät, die App hat keine
Internet-Berechtigung. Zusätzlich nötig: das Formular zur AccessibilityService API (siehe `README.md`).

### zBoard Sync

| Datentyp | Erhoben | Geteilt | Kurzlebig verarbeitet | Pflicht/optional | Zweck |
| --- | --- | --- | --- | --- | --- |
| App-Aktivitäten → Sonstige nutzergenerierte Inhalte (gelernte Wörter, Wortfolgen, Wörterbuch, Einstellungen) | Ja | Nein (geht in den Speicher des Nutzers) | Nein | Optional | App-Funktionen |
| Personenbezogene Daten → E-Mail-Adressen (gemerkte Adressen) | Ja | Nein | Nein | Optional | App-Funktionen |

Löschen: Abmelden in zBoard Sync löscht die Zugangsdaten; die Datei `zboard-sync.zip` löscht der Nutzer in seinem Speicher.
