<!-- LastModified: 2026-12-03T00:00:00Z -->
Denne side indeholder nogle nyttige links til dokumenter og værktøjer til forberedelse af modultræf.

#### AI-assistent (MCP)
Modulregistret har en *MCP-server*, så din AI-assistent, for eksempel Claude, ChatGPT eller GitHub Copilot, kan søge i registret for dig:
hjælpetekster, moduler, modulstandarder og endeprofiler, godstyper, stationer, eksterne stationer og godskunder, modultræf og deres mødesteder,
for eksempel hvem der sender eller modtager en bestemt slags gods. Den kan også oprette en ny godstype for dig, efter at have tjekket at der ikke findes en lignende, at navnene passer på fragtbrevene, og at en NHM-kode passer. Ellers læser den kun, og den udleverer aldrig personoplysninger.

For at tilføje den i din AI-assistent skal du bruge din API-nøgle, som du finder i dine [brugerindstillinger](/Users/Settings?tab=rights). Tilføj en MCP-server med:
- **Adresse:** `https://moduleregistry.azurewebsites.net/mcp`
- **Transport:** Streamable HTTP
- **Header:** `X-API-Key` med din API-nøgle, eller `Authorization: Bearer` med din API-nøgle, hvis assistenten kun kan sende et bearer-token

For eksempel i Claude Code:
```
claude mcp add --transport http module-registry https://moduleregistry.azurewebsites.net/mcp --header "X-API-Key: din-api-nøgle"
```
Hold din API-nøgle hemmelig, ligesom en adgangskode. Assistenter, der kun kan få en adresse, for eksempel forbindelser i webchats, kan ikke bruge den endnu.

**Bemærk:** to kald uden en gyldig API-nøgle, manglende eller forkert, spærrer din adresse i en uge, så kontrollér nøglen og headeren, før du forbinder.

#### Vejledning til forberedelse af lokomotiver
Denne [guide](/tools/locopreparationguide) fortæller, hvordan du forbereder dine lokomotiver derhjemme eller i klubben, inden du rejser til træffet.

#### Lav vogn- og lokokort online
Der er flere ressourcer og måder at lave vogn- og lokokort på.
[Online-appen](https://wagoncardapp.azurewebsites.net/) gør det virkelig nemt at oprette og udskrive sådanne kort i A6L-format, velegnet til de fleste H0-træf.
Disse kort har et rent og letlæseligt design, der sparer blæk/toner.
Kortene indeholder grundlæggende informationer om et køretøj, der passer til de fleste modultræf.
Kort kan udskrives på flere sprog.

#### Hurtig-ur i skyen
Dette er et [hurtigt ur](https://telluriantrainsclocksappserver.azurewebsites.net/)
som altid er tilgængeligt og ikke kræver lokal installation.
Det understøtter de fleste europæiske sprog og har flere nyttige funktioner end noget andet hurtigt ur. Lær mere:
- Læs [ofte stillede spørgsmål](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Frequently-Asked-Questions).
- Tjek [administratormanualen](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/Administrators-Manual)
for at lære mere om alle funktioner og hvordan du kører dit eget ur på et modultræf.
- Tjek de [åbne API-retningslinjer](https://github.com/tellurianinteractive/Tellurian.Trains.ModuleMeetingApp/wiki/API-Guidelines)
hvordan du integrerer uret med dine egne applikationer.


#### Module Draw
[Module Draw](https://victorious-ocean-0a8bfd603.4.azurestaticapps.net/) er en app til at tegne moduler og deres endeprofiler, lokaler og anlæg til et bestemt træf, direkte i browseren.

#### Timetable Planner
[Timetable Planner](https://happy-island-09315cf03.7.azurestaticapps.net/) er en app til at planlægge køreplanen for et modultræfs anlæg, direkte i browseren.

#### Vognfejlkort
Når en vogn ikke opfylder de krævede standarder, tages vognen ofte ud af drift.
Ejeren af vognen kan få besked ved et *fejlkort* lagt i vognkortets lomme.

Her kan du printe sådanne *fejlkort* i to varianter:
- [Sort tekst på hvid baggrund](/tools/wagonerrorcards/true), velegnet til udskrivning på rødt eller pink farvet papir.
- [Hvid tekst på rød baggrund](/tools/wagonerrorcards), velegnet til udskrivning på hvidt papir. Bruger mere blæk eller toner.


