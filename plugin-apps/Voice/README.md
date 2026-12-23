# zBoard Voice

Plugin-App für zBoard: **Spracherkennung** für Geräte, die eine Sprache nicht selbst offline erkennen. Erkannt wird mit
**Whisper** (whisper.cpp über Whisper.net) auf dem Gerät. zBoard selbst bleibt ohne Internet-Berechtigung; nur diese App
hat sie – zum Laden des Sprachmodells.

## So funktioniert es

- zBoard fragt zuerst das System (`Speech/VoiceRouting.cs`): Ist die Tastatursprache dort offline verfügbar, bleibt es
  dabei. Sonst nimmt zBoard selbst auf, bis nicht mehr gesprochen wird (`Speech/VoiceRecorder.cs`), und schickt die
  Aufnahme an das Plugin (Schnittstelle: `MsgVoicePrepare` und `MsgVoiceRecognize` in `Plugins/PluginContract.cs`,
  beschrieben in `docs/PLUGINS.de.md`). Eine Mikrofon-Berechtigung hat das Plugin deshalb nicht.
- Silero-VAD (`Assets/silero-vad.bin`, unter 1 MB) schneidet die Stille heraus, danach erkennt Whisper den Text. Ohne
  diesen Schnitt erfindet Whisper in Pausen gern Sätze; bekannte Beispiele filtert `TranscriptCleanup`.
- Das Modell bleibt nach einem Diktat drei Minuten im Speicher.
- Antwortet nur der aktiven Systemtastatur.

## Modelle

| Modell | Größe | |
| --- | --- | --- |
| Whisper small (Q5) | 190 MB | empfohlen |
| Whisper base | 148 MB | schneller, ungenauer |

Der Nutzer lädt eines davon in der App, von `huggingface.co/ggerganov/whisper.cpp`, über den Download-Dienst von Android.

## Einschränkungen

- Nur 64-Bit-Geräte: Whisper.net hat für Android keine Bibliothek für 32-Bit-ARM.
- Kein Zwischenergebnis während des Sprechens; der Text erscheint nach der Sprechpause.

## Bauen

```bash
dotnet build plugin-apps/Voice/ZBoard.Voice.csproj -t:Run -f net10.0-android
```
