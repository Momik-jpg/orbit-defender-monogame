# Orbit Defender: CI-Vorschau

Dies ist ein Build zum Ausprobieren, kein Installer und kein neuer Release.
Du brauchst die [.NET-10-Runtime](https://dotnet.microsoft.com/download/dotnet/10.0), aber kein SDK. Entpacke das Paket und öffne ein Terminal im entpackten Ordner:

```text
dotnet 10-orbit-defender-monogame.dll
```

Das Spiel braucht einen grafischen Desktop mit OpenGL. Die Linux-CI rendert Menü und Spiel aus derselben Spielassembly mit Software-OpenGL. Ein OpenGL-Fenstertest auf Windows ist damit nicht abgedeckt. Die Prüfsummen der Vorschau stehen in `SHA256SUMS.txt`.

## Spielvorschau ansehen

[Spielszene (640 × 480)](orbit-defender-gameplay.png) · [Startmenü (640 × 360)](orbit-defender-menu-small.png)

Die Spielszene zeigt einen echten OpenGL-Frame aus der Vorschau. Der Test startet einen Lauf per synthetischer Eingabe und wartet, bis mindestens zwei Asteroiden vollständig unterhalb der Statusanzeige im Bild stehen. Es werden keine lokalen Highscores gelesen oder geschrieben.
