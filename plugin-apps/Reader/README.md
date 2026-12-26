# zBoard Reader

Plugin-App für zBoard: liest nach einem **Diktat** die **nächste Antwort** in derselben App vor, in Messengern und in
KI-Chats. Eigene App, damit nicht die Tastatur selbst den Bildschirm lesen darf, und ohne Internet-Berechtigung.

## So funktioniert es

- Nach jedem Diktat schickt zBoard den diktierten Text und den Paketnamen der App (`Ime/ZBoardImeService.Reader.cs`,
  Schnittstelle: `MsgReaderArm` und `MsgReaderStop` in `Plugins/PluginContract.cs`).
- `ReaderService` ist eine Bedienungshilfe. Ohne Auftrag bekommt sie keine Ereignisse fremder Apps, mit Auftrag nur die
  dieser einen App. `ScreenReader` sammelt die sichtbaren Texte, ohne Passwortfelder und Schaltflächen.
- `ReplyTracker` findet die Antwort: Erst muss das Diktat als Nachricht im Verlauf stehen, dann gilt neuer Text darunter
  als Antwort. Bleibt sie zwei Sekunden unverändert, wird sie vorgelesen; wächst sie weiter, folgt der Rest.
- Nach der Antwort ist Schluss. Auf das Abschicken und auf die Antwort wartet es je höchstens zehn Minuten.
- Das nächste Diktat beendet das Vorlesen.

## Einschränkungen

- Der Chat muss geöffnet bleiben. Benachrichtigungen liest zBoard Reader nicht vor.
- Apps, die ihre Texte nicht für Bedienungshilfen freigeben, bleiben stumm.
- Ist TalkBack an, können beide gleichzeitig sprechen.
- Mit dem erweiterten Schutz von Android 17 lässt sich die Bedienungshilfe nicht einschalten.
- Per APK installiert, verlangt Android ab Version 13 zuerst App-Info → ⋮ → „Eingeschränkte Einstellungen zulassen“.
