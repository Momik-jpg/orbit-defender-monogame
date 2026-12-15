# Orbit Defender

[![CI](https://github.com/Momik-jpg/orbit-defender-monogame/actions/workflows/ci.yml/badge.svg)](https://github.com/Momik-jpg/orbit-defender-monogame/actions/workflows/ci.yml) [![Lizenz: Projektlizenz](https://img.shields.io/badge/Lizenz-Project-lightgrey.svg)](LICENSE)

Orbit Defender ist ein Arcade-Spiel in C# und MonoGame DesktopGL. Du steuerst ein Schiff, weichst Asteroiden aus und sammelst Punkte. Die zehn besten Ergebnisse bleiben lokal gespeichert.

**Ohne Installation ansehen:** [Spielaufbau](#architektur) · [Highscore-Fix und Regressionstests](https://github.com/Momik-jpg/orbit-defender-monogame/pull/3) · [CI auf GitHub](https://github.com/Momik-jpg/orbit-defender-monogame/actions/workflows/ci.yml)

![Echte Orbit-Defender-Spielszene: Ein blaues Schiff weicht zwei Asteroiden aus; Spielstand und Leben bleiben oben lesbar.](docs/orbit-defender-gameplay.png)

*Spielszene aus dem [Linux-OpenGL-Test](https://github.com/Momik-jpg/orbit-defender-monogame/actions/runs/47587830640). [Startmenü](docs/orbit-defender-menu.png) · [Kleines Startmenü mit fiktiven Highscores](docs/orbit-defender-menu-small.png).*

## Ausprobieren ohne SDK

Ein grüner CI-Lauf bietet das Artefakt `orbit-defender-preview`. Es braucht nur die .NET-10-Runtime und einen Desktop mit OpenGL. [Anleitung zur CI-Vorschau](docs/ci-preview.md).

## Was kann das Projekt?
- Echtzeit-Gameplay mit Game-Loop (`Menu`, `Playing`, `Paused`, `GameOver`)
- Steuerung per WASD oder Pfeiltasten
- Schusssystem mit Cooldown, Score und Level-Fortschritt
- Gegner-Spawn mit steigender Schwierigkeit
- Kollisionen zwischen Schiff und Asteroiden sowie zwischen sichtbarem Laserstrahl und Asteroiden
- Namenseingabe für personalisierte Highscores
- persistente Top-10-Highscores als JSON im lokalen Benutzerprofil, nicht im Startordner
- atomare Highscore-Speicherung mit Schreibsperre für parallele Spielinstanzen; das Spiel unterscheidet fehlende Platzierung und Speicherfehler

Beim Ändern der Fenstergrösse bleiben die Spielregeln gleich: Das Spielfeld bleibt logisch 1280 × 720 gross. Bei einem anderen Seitenverhältnis wird es passend eingerahmt, ohne dass bereits sichtbare Asteroiden plötzlich als verpasst zählen.

## Projektaufbau (OOP)
```text
Core/
  GameMode, GameSettings, GameSession
Models/
  PlayerShip, LaserShot, Asteroid, Star, HighScoreEntry
Services/
  IInputService + InputService
  ISpawnService + SpawnService
  ICollisionService + CollisionService
  IHighScoreService + HighScoreService
OrbitDefenderGame.cs
```

## Architektur

`OrbitDefenderGame` koordiniert die Spielsitzung und die klar getrennten Dienste.

```mermaid
flowchart TD
    Game["OrbitDefenderGame"] --> Session["GameSession"]
    Game --> Input["InputService"]
    Game --> Spawn["SpawnService"]
    Game --> Collision["CollisionService"]
    Game --> Scores["HighScoreService"]
    Scores --> File[("Top-10-Highscores · JSON")]
```

## Start

Das Repository enthält den Quellcode. Es gibt keinen veröffentlichten Installer. Für eine schnelle Code-Review reichen die Links oben; du musst nichts installieren.

Mit dem [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) und einer OpenGL-fähigen Desktop-Umgebung kannst du im Repository-Ordner starten:

```powershell
dotnet run --project ./10-orbit-defender-monogame.csproj
```

### Ältere Highscores unter Linux übernehmen

Wenn die Rangliste nach dem Wechsel auf diese Version leer erscheint, suche im früheren **Startordner** des Spiels nach `AndrinPortfolio/OrbitDefender/highscores.json`. Eine ältere Version konnte bei einem noch nicht vorhandenen Profilordner dorthin speichern. Diese Version verwendet `$XDG_DATA_HOME/AndrinPortfolio/OrbitDefender/highscores.json`, normalerweise `~/.local/share/AndrinPortfolio/OrbitDefender/highscores.json`.

Beende alle Spielinstanzen und sichere die alte Datei ausserhalb des Repositories. Kopiere eine geprüfte Sicherung nur ins Benutzerprofil, wenn dort noch **keine** `highscores.json` vorhanden ist. Falls beide Dateien existieren, behalte beide. Das Spiel übernimmt oder überschreibt alte Dateien nicht automatisch. Liegt die aktuelle JSON-Datei hinter einer symbolischen Verknüpfung, verwenden Speichern und Sperre ihr Ziel, ohne die Verknüpfung zu ersetzen.

## Tests

```powershell
dotnet test ./tests/OrbitDefender.Tests/OrbitDefender.Tests.csproj
```

Die Tests brauchen kein Spielfenster. Sie prüfen reproduzierbare Asteroiden, Spawn-Grenzen, Skalierung und Wiederverwendung von Sternen. Die [Highscore-Tests](tests/OrbitDefender.Tests/HighScoreSafetyTests.cs) setzen beschädigte oder gesperrte Dateien ein: Der Speicherdienst meldet keinen Erfolg, die Originaldatei bleibt unangetastet und nach der Reparatur sind neue Einträge wieder möglich. Auch doppelte Felder oder unbekannte Felder aus einer anderen Version werden nicht stillschweigend überschrieben. Die CI führt die Tests unter Windows und Linux aus. Ein separater Linux-Starttest öffnet das Spiel mit Software-OpenGL und führt drei Frames aus. Gerenderte Startmenüs und eine Spielansicht mit synthetischer Eingabe liegen im jeweiligen [CI-Lauf](https://github.com/Momik-jpg/orbit-defender-monogame/actions/workflows/ci.yml) als Vorschau-Artefakt. Der Starttest ersetzt keinen Spieltest auf einem echten Windows-PC.

## Steuerung
- Im Hauptmenü startet `ENTER` einen Lauf.
- Den Pilotennamen gibst du im Hauptmenü mit deinem Tastaturlayout ein. Darstellbare Akzente wie Ä, Ö, Ü, É und Ç sind möglich. Der Name hat höchstens zwölf Zeichen. Mit `BACKSPACE` löschst du das letzte Zeichen.
- Im Spiel bewegst du das Schiff mit `WASD` oder den Pfeiltasten und schiesst mit `SPACE`.
- Mit `P` oder `ESC` pausierst du das Spiel. In der Pause setzt du es mit `P`, `ESC` oder `ENTER` fort.
- Beim Wechsel zu einem anderen Fenster pausiert der laufende Spielstand. Setze ihn nach der Rückkehr bewusst fort.
- Nach Game Over startest du mit `ENTER` oder `R` neu. Mit `ESC` kehrst du ins Hauptmenü zurück.

### Gamepad

Mit linkem Stick oder Steuerkreuz bewegen. Ein kleiner Stick-Ausschlag bewegt das Schiff langsamer; **A** startet, schiesst oder startet einen neuen Lauf. **Start** pausiert und setzt fort. **A** setzt einen pausierten Lauf ebenfalls fort. Wird der zuletzt benutzte Controller im laufenden Spiel getrennt, pausiert der Lauf. Der Pausenbildschirm zeigt an, sobald wieder ein Controller verbunden ist. Mit Tastatur oder wieder verbundenem Controller kannst du bewusst fortsetzen. **B** führt nach Game Over zurück ins Menü, **Back/Select** beendet das Spiel nur im Hauptmenü; ein laufender oder pausierter Spielstand wird dadurch nicht geschlossen. Den Pilotennamen gibst du weiterhin über die Tastatur ein.

## Was ich gelernt habe
- grössere C#-Projekte in klare Komponenten aufteilen
- stabile Game-Loop mit Zustandswechseln bauen
- Services und Interfaces für wartbaren Code nutzen
- JSON-Persistenz robust in ein Spiel integrieren

## Warum im Portfolio?
Orbit Defender zeigt, dass ich OOP-Strukturen nicht nur für Business-Apps, sondern auch für interaktive Echtzeit-Anwendungen einsetzen kann.


## Mein Beitrag

Ich habe die Spielmechanik, den Game Loop, die Service-Struktur, die Kollisionslogik und die persistente Highscore-Verwaltung umgesetzt.

## Lizenz

Für die eigenen Projektinhalte gilt die [Projektlizenz](LICENSE). Nutzung, Bearbeitung, Weitergabe und Verkauf sind auch kommerziell erlaubt. Pro Anbieter, Projekt und Kalenderjahr sind die ersten CHF 10’000 Umsatz aus der Software abgabefrei. Auf den Umsatz darüber gehen 5 % an die Rechteinhaber. Bei CHF 12’000 Umsatz beträgt die Abgabe CHF 100. Bei der Weitergabe müssen die Namensnennung von Andrin Maag (Momik-jpg), die übrigen Urheberhinweise und der Lizenztext erhalten bleiben. Die Nutzung muss dem anwendbaren Recht entsprechen. Die Bereitstellung erfolgt ohne Gewähr und, soweit gesetzlich zulässig, ohne Haftung.
