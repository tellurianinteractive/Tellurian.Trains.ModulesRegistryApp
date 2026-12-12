<!-- LastModified: 2026-12-03T00:00:00Z -->
Diese Seite enthält einige nützliche Links zu Tools und Hilfsmitteln zur Vorbereitung von Modultreffen.

#### KI-Assistent (MCP)
Das Modulregister hat einen *MCP-Server*, damit Dein KI-Assistent, zum Beispiel Claude, ChatGPT oder GitHub Copilot, für Dich im Register suchen kann:
Hilfetexte, Module, Modulnormen und Endprofile, Güterarten, Bahnhöfe, externe Bahnhöfe und Güterkunden, Modultreffen und ihre Veranstaltungsorte,
zum Beispiel wer ein bestimmtes Gut versendet oder empfängt. Er kann für Dich auch eine neue Güterart anlegen, nachdem er geprüft hat, dass es keine ähnliche gibt, die Namen auf die Frachtbriefe passen und ein NHM-Code passt. Sonst liest er nur, und er gibt nie personenbezogene Daten heraus.

Um ihn in Deinem KI-Assistenten hinzuzufügen, brauchst Du Deinen API-Schlüssel, den Du in Deinen [Benutzereinstellungen](/Users/Settings?tab=rights) findest. Füge einen MCP-Server hinzu mit:
- **Adresse:** `https://moduleregistry.azurewebsites.net/mcp`
- **Transport:** Streamable HTTP
- **Header:** `X-API-Key` mit Deinem API-Schlüssel, oder `Authorization: Bearer` mit Deinem API-Schlüssel, wenn der Assistent nur ein Bearer-Token senden kann

Zum Beispiel in Claude Code:
```
claude mcp add --transport http module-registry https://moduleregistry.azurewebsites.net/mcp --header "X-API-Key: dein-api-schlüssel"
```
Halte Deinen API-Schlüssel geheim, wie ein Passwort. Assistenten, denen man nur eine Adresse geben kann, zum Beispiel Konnektoren in Web-Chats, können ihn noch nicht nutzen.

**Achtung:** Zwei Aufrufe ohne gültigen API-Schlüssel, fehlend oder falsch, sperren Deine Adresse für eine Woche. Prüfe also den Schlüssel und den Header, bevor Du Dich verbindest.

#### Anleitung zur Lokomotivvorbereitung
In diesem [Leitfaden](/tools/locopreparationguide) erfährst Du, wie Du Deine Lokomotiven zu Hause oder im Verein vorbereitest, bevor Du zum Treffen reist.

#### Wagen- und Lokkarten online erstellen
Es gibt verschiedene Ressourcen und Möglichkeiten, Wagen- und Lokkarten zu erstellen.

Die [Online-App](https://wagoncardapp.azurewebsites.net/) macht es wirklich einfach, solche Karten im A6L-Format zu erstellen und auszudrucken, das für die meisten H0-Treffen geeignet ist.
Diese Karten haben ein sauberes und gut lesbares Design, das Tinte/Toner spart.
Die Karten enthalten grundlegende Informationen zu einem Fahrzeug, die für die meisten Modultreffen geeignet sind.
Karten können in mehreren Sprachen gedruckt werden.

#### Schnelle Uhr in der Cloud
Dies ist die [schnelle Uhr](https://telluriantrainsclocksappserver.azurewebsites.net/),
die immer verfügbar ist und keine lokale Installation erfordern.
Sie unterstützt die meisten europäischen Sprachen und hat mehr nützliche Funktionen als jede andere schnelle Uhr. Mehr erfahren:
- Lies die [häufig gestellten Fragen](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Frequently-Asked-Questions)
- Sieh Dir das [Administratorhandbuch](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Administrators-Manual) an
um bei einem Modultreffen mehr über alle Funktionen zu erfahren und wie Du Deine eigene Uhr laufen lassen kannst.
- Sieh Dir die [Richtlinien für offene APIs](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/API-Guidelines) an,
wie Du die Uhr in Deine eigenen Anwendungen integrierst.


#### Module Draw
[Module Draw](https://victorious-ocean-0a8bfd603.4.azurestaticapps.net/) ist eine App zum Zeichnen von Modulen und ihren Endprofilen, Räumen und Anlagen für ein bestimmtes Treffen, direkt im Browser.

#### Timetable Planner
[Timetable Planner](https://happy-island-09315cf03.7.azurestaticapps.net/) ist eine App zur Planung des Fahrplans für die Anlage eines Modultreffens, direkt im Browser.

#### Wagenfehlerkarte
Wenn ein Waggon die geforderten Standards nicht erfüllt, wird der Waggon oft außer Betrieb genommen.
Der Eigentümer des Wagens kann durch eine *Fehlerkarte* benachrichtigt werden, die in die Frachtbrief-/Fahrplantasche gesteckt wird.

Hier kannst Du solche *Fehlerkarten* in zwei Varianten ausdrucken:
- [Schwarzer Text auf weißem Hintergrund](/tools/wagonerrorcards/true), geeignet zum Drucken auf rotem oder rosafarbenem Papier.
- [Weißer Text auf rotem Grund](/tools/wagonerrorcards), geeignet für den Druck auf weißem Papier. Verbraucht mehr Tinte oder Toner.


