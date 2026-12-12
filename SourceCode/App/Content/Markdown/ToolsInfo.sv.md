<!-- LastModified: 2026-12-03T00:00:00Z -->
Den här sidan innehåller några användbara länkar till riktlinjer och program som underlättar dina förberedelser inför modulträffar.

#### AI-assistent (MCP)
Modulregistret har en *MCP-server*, så att din AI-assistent, till exempel Claude, ChatGPT eller GitHub Copilot, kan söka i registret åt dig:
hjälptexter, moduler, modulstandarder och ändprofiler, godsslag, stationer, externa stationer och godskunder, modulträffar och deras träfflokaler,
till exempel vem som skickar eller tar emot ett visst gods. Den kan också lägga till ett nytt godsslag åt dig, efter att ha kontrollerat att det inte finns något liknande, att namnen får plats på fraktsedlarna och att en NHM-kod passar. Annars läser den bara, och den lämnar aldrig ut personuppgifter.

För att lägga till den i din AI-assistent behöver du din API-nyckel, som du hittar i dina [användarinställningar](/Users/Settings?tab=rights). Lägg till en MCP-server med:
- **Adress:** `https://moduleregistry.azurewebsites.net/mcp`
- **Transport:** Streamable HTTP
- **Header:** `X-API-Key` med din API-nyckel, eller `Authorization: Bearer` med din API-nyckel om assistenten bara kan skicka en bearer-token

Till exempel i Claude Code:
```
claude mcp add --transport http module-registry https://moduleregistry.azurewebsites.net/mcp --header "X-API-Key: din-api-nyckel"
```
Håll din API-nyckel hemlig, som ett lösenord. Assistenter som bara kan få en adress, till exempel kopplingar i webbchattar, kan inte använda den ännu.

**Obs:** två anrop utan giltig API-nyckel, saknad eller fel, spärrar din adress i en vecka, så kontrollera nyckeln och headern innan du ansluter.

#### Guide för att förbereda lok till modulträff
Denna [guide](/tools/locopreparationguide) berättar hur du förbereder dina lok hemma eller i klubben innan du reser till modulträffen.

#### Gör vagn- och lokkort online
Det finns flera resurser och sätt att skapa vagn- och lokkort.

[Onlineappen](https://wagoncardapp.azurewebsites.net/) gör det väldigt enkelt att skapa och skriva ut vagn/lok-kort i A6L-format, lämpligt för de flesta H0-träffar.
Dessa kort har en ren och lättläst design som sparar bläck/toner.
Korten innehåller grundläggande information om ett fordon, tillräckligt för de flesta modulträffar.
Kort kan skrivas ut på flera språk, detta styrs av inställda språkpreferenser i din webbläsare.

#### Snabbklocka i molnet
Det här är [snabbklockan](https://telluriantrainsclocksappserver.azurewebsites.net/)
som alltid är tillgänglig och inte kräver lokal installation.
Den stöder de flesta europeiska språk och har mer användbara funktioner än någon annan snabbklocka. Läs mer:
- Läs [vanliga frågor](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Frequently-Asked-Questions).
- Kolla in [administratörsmanualen](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Administrators-Manual)
för att lära dig mer om alla funktioner och hur du kör din egen klocka på en modulträff.
- Kolla in [riktlinjerna för det öppna API:et](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/API-Guidelines)
om hur du integrerar klockan med dina egna applikationer.


#### Module Draw
[Module Draw](https://victorious-ocean-0a8bfd603.4.azurestaticapps.net/) är en app för att rita moduler och deras ändprofiler, lokaler och banor för en viss modulträff, direkt i webbläsaren.

#### Timetable Planner
[Timetable Planner](https://happy-island-09315cf03.7.azurestaticapps.net/) är en app för att planera tidtabellen för en modulträffs bana, direkt i webbläsaren.

#### Vagnfelskort
När en vagn inte uppfyller kraven tas vagnen ofta ur drift.
Ägaren av vagnen kan meddelas genom ett *felkort* som stoppas i fraktsedels-/omloppsfickan.

Här kan du skriva ut sådana *felkort* i två varianter:
- [Svart text på vit bakgrund](/tools/wagonerrorcards/true), lämplig för utskrift på rött eller rosa färgat papper.
- [Vit text på röd bakgrund](/tools/wagonerrorcards), lämplig för utskrift på vitt papper. Använder mer bläck eller toner.


