## Hjälp - Modul
Vad är en modul? Om du har sektioner som måste sättas ihop med varandra lägger du in dem som *en* modul med ett antal sektioner.
Så är det oftast för en stationsmodul, men också andra fasta kombinationer av sektioner ska ses som *en* modul.
Bara när en modulsektion kan kombineras med vilka andra moduler som helst ska den läggas in som en egen modul.

> OBS: En *modul* är inte automatiskt en *station*. För att lägga till *stationsspår* och *godskunder* måste du göra den till en *station*.
> *Stationen* kopplas då till din modul.

Utöver de mer självklara fälten i formuläret behöver några fält en förklaring:
- **Namn** och **FREMO nr.**
Du kan ge din modul vilket beskrivande namn som helst, det behöver inte vara din *FREMO-ägarsignatur* + FREMO-nummer.
FREMO-numret kombineras i stället med den *FREMO-ägarsignatur* som finns i dina personuppgifter, så att modulens FREMO-id blir rätt.
#### Variant eller lådetikett
Ange antingen **Variant** eller **Lådetikett**, inte båda.
> **VIKTIGT: Kombinationen av *namn* och *variant* måste vara unik för alla dina moduler.**
> Det får bara finnas en modul med ett *namn* utan *variant*, annars måste alla moduler med samma *namn* ha en *variant*.
- **Variant** används när en modul kan sättas ihop på olika sätt,
så att du behöver lägga in varje variant som en *egen* modul med *samma* namn
men med olika egenskaper och ritningar. Du anger en egen *variant* för var och en, till exempel *kort* och *lång*.
- **Lådetikett** används i alla andra fall och ska vara beteckningen på lådan där modulen förvaras. Om flera moduler ligger i samma låda ska de ha samma *lådetikett*.
#### Förebildens år
Varken **Modell från år** eller **Modell till år** är obligatoriskt.
- Om du lämnar **Modell från år** tomt betyder det före 1900.
- Om du lämnar **Modell till år** tomt betyder det *tills vidare*.
#### Teman
- **Primärt tema** är det som modulen är byggd för: *Europa* eller *Nordamerika*. Fraktsedlar görs bara mellan stationer vars moduler har samma primära tema.
Lämna det tomt för att använda temat för modulens standard, eller *Europa* när standarden gäller alla teman.
- **Sekundärt tema** är frivilligt. Det gör bara att du också kan anmäla modulen till banor med det temat; det ger inga fraktsedlar.
- **Temanotering** är en fri text om modulens landskap.
#### Mått
En modul kan vara en kurva, rak eller en kombination av båda. Modulens längd bestäms av:
- **Radie** och **Vinkel** för modulens kurvdel plus längden på den raka delen, **Rakt**.
- Modulens totala längd beräknas av applikationen.
- Du kan också ange modulens **Bredd**, som ska vara modulens bredaste del.
- När modulen har en **modulritning** tas måtten från ritningen. En modul med fler än två ändplattor, eller med annan form än en raksträcka och en kurva, visar **Se ritning för mått** i stället.
#### Spår igenom
- Ett genomgående spår betyder en enkelspårig modul.
- Två genomgående spår betyder en dubbelspårig modul.

Det kan finnas moduler med fler än två genomgående spår, men det är ganska sällsynt och för särskilda banor.
#### Kryssrutor
- **Är inte tillgänglig?** betyder att modulen inte kan anmälas till en träff.
- **Är fristående?** betyder att modulen kan stå fritt på sina ben.
- **Är signalmodul?** betyder att modulen är en separat signalmodul som kan placeras med andra moduler
mellan signalen och stationen eller linjen som den skyddar.
- **Är vändskiva?** betyder att modulen har eller är en vändskiva.
- **Är duckunder?** betyder att modulen är lämplig som passage under spåren.
#### Synlighet
Du kan styra vem som kan se uppgifterna om dina moduler och stationer:
- **Privat** betyder att bara du och *dataadministratörer* i grupper där du är medlem kan se din modul eller station.
- **Gruppmedlemmar** betyder att *alla medlemmar* i alla grupper där du är medlem kan se din modul eller station.
- **Domänmedlemmar** betyder att *alla medlemmar* i alla grupper i samma *domän* som en grupp där du är medlem kan se din modul eller station.
- **Alla användare** betyder att alla inloggade användare kan se din modul eller station.
>I samtliga fall är det bara du och *dataadministratörer* i grupper där du är medlem som kan ändra uppgifter om din modul eller station.
>När du anmäler en modul till en träff kan också arrangörsgruppens *dataadministratör* ändra uppgifter om din modul eller station.

#### Ritningar
Under **Ladda upp dokument** på modulens redigeringssida kan du lägga till ritningar av modulen:
- **Modulritning** är en ritning från en ritapp, se [Verktyg](/Tools). Om modulen inte har någon gör **Skapa ritning** en av modulens mått,
med de ändprofiler du väljer. En kurvmodul kan få raka långsidor. Du kan ändra den i ritappen efteråt.
- **Ritning** är en ritning i DWG-format. Användare med särskild behörighet kan också ladda upp en i SketchUp-format.

#### Utfarter och riktningar
Varje ändplatta på en modul är en *utfart*. Du anger inte utfarter i formuläret: de är de som finns i modulritningen.

För riktningarna på *stationsmoduler* tänker du dig att du står vid driftplatsen och har modulen norr om dig.
Då är *väst* till *vänster* och *öst* till *höger*.
Riktningarna är viktiga när du anger riktningar för *stationsspår*.
