<!-- LastModified: 2026-12-02T00:00:00Z -->
Denne siden inneholder noen nyttige lenker til dokumenter og verktøy for forberedelse av modultreffet.

#### AI-assistent (MCP)
Modulregisteret har en *MCP-server*, slik at AI-assistenten din, for eksempel Claude, ChatGPT eller GitHub Copilot, kan søke i registeret for deg:
hjelpetekster, modulstandarder og endeprofiler, godstyper, stasjoner, eksterne stasjoner og godskunder,
for eksempel hvem som sender eller mottar en bestemt type gods. Den leser bare og gir aldri ut personopplysninger.

For å legge den til i AI-assistenten din trenger du API-nøkkelen din, som du finner i [brukerinnstillingene](/Users/Settings). Legg til en MCP-server med:
- **Adresse:** `https://moduleregistry.azurewebsites.net/mcp`
- **Transport:** Streamable HTTP
- **Header:** `X-API-Key` med API-nøkkelen din

For eksempel i Claude Code:
```
claude mcp add --transport http module-registry https://moduleregistry.azurewebsites.net/mcp --header "X-API-Key: din-api-nøkkel"
```
Hold API-nøkkelen hemmelig, som et passord. Assistenter som bare kan få en adresse, for eksempel koblinger i nettchatter, kan ikke bruke den ennå.

#### Forberede lokomotiver
Denne [guiden](/tools/locopreparationguide) forteller hvordan du forbereder lokomotivene hjemme eller i klubben før du reiser til treffet.

#### Lag vogn- og lokokort online
Det er flere ressurser og måter å lage vogn- og lokokort på.

[Online-appen](https://wagoncardapp.azurewebsites.net/) gjør det veldig enkelt å lage og skrive ut slike kort i A6L-format, egnet for de fleste H0-treff.
Disse kortene har et rent og lettlest design som sparer blekk/toner.
Kortene inneholder grunnleggende informasjon om et kjøretøy, egnet for de fleste modultreff.
Kort kan skrives ut på flere språk. Velg språk i nettleseren din.

#### Hurtigklokke i skyen
Dette er den [hurtigklokken](https://telluriantrainsclocksappserver.azurewebsites.net/)
som alltid er tilgjengelig og ikke krever lokal installasjon.
Den støtter de fleste europeiske språk, og har flere nyttige funksjoner enn noen annen hurtigklokke. Lær mer:
- Les [ofte stilte spørsmål](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Frequently-Asked-Questions)
- Sjekk ut [administratorhåndboken](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Administrators-Manual)
for å lære mer om alle funksjoner og hvordan du kjører din egen klokke på et modultreff.
- Sjekk ut [åpne API-retningslinjer](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/API-Guidelines)
for å se hvordan du integrerer klokken med dine egne applikasjoner.


#### Module Draw
[Module Draw](https://victorious-ocean-0a8bfd603.4.azurestaticapps.net/) er en app for å tegne moduler og endeprofilene deres, lokaler og anlegg for et bestemt treff, direkte i nettleseren.

#### Timetable Planner
[Timetable Planner](https://happy-island-09315cf03.7.azurestaticapps.net/) er en app for å planlegge ruteplanen for et modultreffs anlegg, direkte i nettleseren.

#### Vognfeilkort
Når en vogn ikke oppfyller de påkrevde standardene, tas vognen ofte ut av drift.
Eieren av vognen kan bli varslet ved et *feilkort* lagt i fraktbrevlommen/rutelommen.

Her kan du skrive ut slike *feilkort* i to varianter:
- [Svart tekst i hvit bakgrunn](/tools/wagonerrorcards/true), egnet for utskrift på rødt eller rosa farget papir.
- [Hvit tekst på rød bakgrunn](/tools/wagonerrorcards), egnet for utskrift på hvitt papir. Bruker mer blekk eller toner.

