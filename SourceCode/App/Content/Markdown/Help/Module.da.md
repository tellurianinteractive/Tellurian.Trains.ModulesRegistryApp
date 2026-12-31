## Hjælp - Modul
Hvad er et modul? Hvis du har sektioner, der skal samles med hinanden, opretter du dem som *ét* modul med et antal sektioner.
Det vil typisk være tilfældet for et stationsmodul, men også andre faste kombinationer af sektioner bør betragtes som *ét* modul.
Kun når en modulsektion kan kombineres med vilkårlige andre moduler, skal den oprettes som et selvstændigt modul.

> BEMÆRK: Et *modul* er ikke automatisk en *station*. For at tilføje *stationsspor* og *fragtkunder* skal du gøre det til en *station*.
> *Stationen* bliver så knyttet til dit modul.

Ud over de mere indlysende felter i formularen har nogle felter brug for en forklaring:
- **Navn** og **FREMO nr.**
Du kan give dit modul et hvilket som helst beskrivende navn, det behøver ikke at være din *FREMO-ejersignatur* + FREMO-nummer.
FREMO-nummeret kombineres i stedet med den *FREMO-ejersignatur*, der er gemt i dine persondata, så modulets FREMO-id bliver korrekt.
#### Variant eller boksmærkning
Angiv enten **Variant** eller **Boks mærkning**, ikke begge.
> **VIGTIGT: Kombinationen af *navn* og *variant* skal være unik for alle dine moduler.**
> Der må kun være ét modul med et *navn* uden *variant*, ellers skal alle moduler med samme *navn* have en *variant*.
- **Variant** bruges, når et modul kan samles på forskellige måder,
så du skal oprette hver variant som et *selvstændigt* modul med *samme* navn,
men med forskellige egenskaber og tegninger. Du angiver en egen *variant* for hver, for eksempel *kort* og *lang*.
- **Boks mærkning** bruges i alle andre tilfælde og skal være betegnelsen for den boks, hvor modulet opbevares. Hvis flere moduler er i samme boks, skal de have samme *boksmærkning*.
#### Forbilledets år
Hverken **Model fra år** eller **Model til år** er obligatorisk.
- Hvis du lader **Model fra år** være tomt, betyder det før 1900.
- Hvis du lader **Model til år** være tomt, betyder det *indtil videre*.
#### Temaer
- **Primært tema** er det, modulet er bygget til: *Europa* eller *Nordamerika*. Der laves kun fragtbreve mellem stationer, hvis moduler har samme primære tema.
Lad det være tomt for at bruge temaet for modulets standard, eller *Europa*, når standarden gælder for alle temaer.
- **Sekundært tema** er valgfrit. Det gør kun, at du også kan tilmelde modulet til baner med det tema; det giver ingen fragtbreve.
- **Tema note** er en fri tekst om modulets landskab.
#### Mål
Et modul kan være en kurve, lige eller en kombination af begge. Modulets længde bestemmes af:
- **Radius** og **Vinkel** for modulets kurvedel plus længden af den lige del, **Lige**.
- Modulets samlede længde beregnes af applikationen.
- Du kan også angive modulets **Bredde**, som skal være modulets bredeste del.
- Når modulet har en **modultegning**, tages målene fra tegningen. Et modul med mere end to endeplader, eller med en anden form end et lige stykke og én kurve, viser **Se tegning for mål** i stedet.
#### Spor igennem
- Ét gennemgående spor betyder et enkeltsporet modul.
- To gennemgående spor betyder et dobbeltsporet modul.

Der kan findes moduler med mere end to gennemgående spor, men det er ret sjældent og til særlige baner.
#### Afkrydsningsfelter
- **Er ikke tilgængelig?** betyder, at modulet ikke kan tilmeldes et træf.
- **Er enkeltstående?** betyder, at modulet kan stå frit på sine ben.
- **Er signal modul?** betyder, at modulet er et separat signalmodul, der kan placeres med andre moduler
mellem signalet og den station eller strækning, det beskytter.
- **Er vendeskive?** betyder, at modulet har eller er en drejeskive.
- **Er duckunder?** betyder, at modulet er egnet som passage under sporene.
#### Synlighed
Du kan styre, hvem der kan se data om dine moduler og stationer:
- **Privat** betyder, at kun du og *dataadministratorer* i grupper, hvor du er medlem, kan se dit modul eller din station.
- **Gruppemedlemmer** betyder, at *alle medlemmer* af alle grupper, hvor du er medlem, kan se dit modul eller din station.
- **Domæne medlemmer** betyder, at *alle medlemmer* af alle grupper i samme *domæne* som en gruppe, hvor du er medlem, kan se dit modul eller din station.
- **Alle brugere** betyder, at alle brugere, der er logget ind, kan se dit modul eller din station.
>I alle tilfælde er det kun dig og *dataadministratorer* i grupper, hvor du er medlem, der kan ændre data for dit modul eller din station.
>Når du tilmelder et modul til et træf, kan arrangørgruppens *dataadministrator* også ændre data for dit modul eller din station.

#### Tegninger
Under **Upload dokumenter** på modulets redigeringsside kan du tilføje tegninger af modulet:
- **Modultegning** er en tegning fra en tegneapp, se [Værktøjer](/Tools). Hvis modulet ikke har en, laver **Opret tegning** en ud fra modulets mål,
med de endeprofiler du vælger. Et kurvemodul kan få lige langsider. Du kan ændre den i tegneappen bagefter.
- **Tegning** er en tegning i DWG-format. Brugere med særlig adgang kan også uploade en i SketchUp-format.

#### Udkørsler og retninger
Hver endeplade på et modul er en *udkørsel*. Du indtaster ikke udkørsler i formularen: de er dem, der findes i modultegningen.

For retningerne på *stationsmoduler* skal du forestille dig, at du står ved betjeningsstedet og har modulet nord for dig.
Så er *vest* til *venstre* og *øst* til *højre*.
Retningerne er vigtige, når du angiver retninger for *stationsspor*.
