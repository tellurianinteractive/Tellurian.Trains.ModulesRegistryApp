## Hjelp - Modul
Hva er en modul? Hvis du har seksjoner som må settes sammen med hverandre, legger du dem inn som *én* modul med et antall seksjoner.
Slik er det vanligvis for en stasjonsmodul, men også andre faste kombinasjoner av seksjoner bør regnes som *én* modul.
Bare når en modulseksjon kan kombineres med vilkårlige andre moduler, skal den legges inn som en egen modul.

> MERK: En *modul* er ikke automatisk en *stasjon*. For å legge til *stasjonsspor* og *fraktkunder* må du gjøre den til en *stasjon*.
> *Stasjonen* blir da knyttet til modulen din.

I tillegg til de mer selvsagte feltene i skjemaet trenger noen felt en forklaring:
- **Navn** og **FREMO nr.**
Du kan gi modulen din et hvilket som helst beskrivende navn, det trenger ikke å være din *FREMO-eiersignatur* + FREMO-nummer.
FREMO-nummeret kombineres i stedet med *FREMO-eiersignaturen* som er lagret i persondataene dine, slik at modulens FREMO-id blir riktig.
#### Variant eller boksmerking
Angi enten **Variant** eller **Boks merking**, ikke begge.
> **VIKTIG: Kombinasjonen av *navn* og *variant* må være unik for alle modulene dine.**
> Det kan bare være én modul med et *navn* uten *variant*, ellers må alle moduler med samme *navn* ha en *variant*.
- **Variant** brukes når en modul kan settes sammen på ulike måter,
slik at du må legge inn hver variant som en *egen* modul med *samme* navn,
men med ulike egenskaper og tegninger. Du angir en egen *variant* for hver, for eksempel *kort* og *lang*.
- **Boks merking** brukes i alle andre tilfeller og skal være betegnelsen på boksen der modulen oppbevares. Hvis flere moduler er i samme boks, skal de ha samme *boksmerking*.
#### Forbildets år
Verken **Modell fra år** eller **Modell til år** er obligatorisk.
- Hvis du lar **Modell fra år** stå tomt, betyr det før 1900.
- Hvis du lar **Modell til år** stå tomt, betyr det *inntil videre*.
#### Temaer
- **Primært tema** er det modulen er bygd for: *Europa* eller *Nord-Amerika*. Fraktbrev lages bare mellom stasjoner der modulene har samme primære tema.
La det stå tomt for å bruke temaet til modulens standard, eller *Europa* når standarden gjelder alle temaer.
- **Sekundært tema** er valgfritt. Det gjør bare at du også kan melde modulen på baner med det temaet; det gir ingen fraktbrev.
- **Temanotat** er en fri tekst om modulens landskap.
#### Mål
En modul kan være en kurve, rett eller en kombinasjon av begge. Modulens lengde bestemmes av:
- **Radius** og **Vinkel** for modulens kurvedel pluss lengden på den rette delen, **Rett**.
- Modulens totale lengde beregnes av applikasjonen.
- Du kan også angi modulens **Bredde**, som skal være modulens bredeste del.
- Når modulen har en **modultegning**, tas målene fra tegningen. En modul med flere enn to endeplater, eller med en annen form enn en rett del og én kurve, viser **Se tegning for mål** i stedet.
#### Spor gjennom
- Ett gjennomgående spor betyr en enkeltsporet modul.
- To gjennomgående spor betyr en dobbeltsporet modul.

Det kan finnes moduler med mer enn to gjennomgående spor, men det er ganske sjeldent og for spesielle baner.
#### Avmerkingsbokser
- **Er ikke tilgjengelig?** betyr at modulen ikke kan meldes på et treff.
- **Er frittstående?** betyr at modulen kan stå fritt på beina sine.
- **Er signalmodul?** betyr at modulen er en egen signalmodul som kan plasseres med andre moduler
mellom signalet og stasjonen eller linjen den beskytter.
- **Er vendeskive?** betyr at modulen har eller er en svingskive.
- **Er duckunder?** betyr at modulen egner seg som passasje under sporene.
#### Synlighet
Du kan styre hvem som kan se data om modulene og stasjonene dine:
- **Privat** betyr at bare du og *dataadministratorer* i grupper der du er medlem, kan se modulen eller stasjonen din.
- **Gruppemedlemmer** betyr at *alle medlemmer* i alle grupper der du er medlem, kan se modulen eller stasjonen din.
- **Domenemedlemmer** betyr at *alle medlemmer* i alle grupper i samme *domene* som en gruppe der du er medlem, kan se modulen eller stasjonen din.
- **Alle brukere** betyr at alle innloggede brukere kan se modulen eller stasjonen din.
>I alle tilfeller er det bare du og *dataadministratorer* i grupper der du er medlem, som kan endre data for modulen eller stasjonen din.
>Når du melder en modul på et treff, kan også arrangørgruppens *dataadministrator* endre data for modulen eller stasjonen din.

#### Tegninger
Under **Last opp dokumenter** på modulens redigeringsside kan du legge til tegninger av modulen:
- **Modultegning** er en tegning fra en tegneapp, se [Verktøy](/Tools). Hvis modulen ikke har noen, lager **Lag tegning** en ut fra modulens mål,
med endeprofilene du velger. En kurvemodul kan få rette langsider. Du kan endre den i tegneappen etterpå.
- **Tegning** er en tegning i DWG-format. Brukere med spesiell tilgang kan også laste opp en i SketchUp-format.

#### Utkjørsler og retninger
Hver endeplate på en modul er en *utkjørsel*. Du legger ikke inn utkjørsler i skjemaet: de er de som finnes i modultegningen.

For retningene på *stasjonsmoduler* tenker du deg at du står ved betjeningsstedet og har modulen nord for deg.
Da er *vest* til *venstre* og *øst* til *høyre*.
Retningene er viktige når du angir retninger for *stasjonsspor*.
