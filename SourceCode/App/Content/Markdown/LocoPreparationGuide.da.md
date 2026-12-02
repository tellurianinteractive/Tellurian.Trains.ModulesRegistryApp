## Forbered dit lokomotiv til modultræffet
Her er nogle retningslinjer for at forberede dine lokomotiver, før du sætter dem på sporet
ved modultræf.

### Forberedelse inden træffet
Det er de ting, du kan gøre derhjemme eller i klubben, inden du rejser til træffet.
 
#### Forberedelse af dekoderindstillinger
Hvis du har evnerne eller har nogen, der kan hjælpe dig, så gør følgende for at justere indstillingerne for dit lokomotivs DCC-dekoder:
- Læs CV 29. Bits er nummereret fra 0 til 7.
  - Hvis bit 2 er sat, betyder det analog drift. Den skal slås fra ved at sætte denne bit til nul. Det forhindrer lokomotivet i at køre af sted med fuld fart, hvis en booster svigter.
  - Anbefalede CV 29-værdier er:
	- 0 er et lokomotiv med kort adresse 1-99 og 14 hastighedstrin.
	- 2 er et lokomotiv med kort adresse 1-99 og 28/126 hastighedstrin.
	- 32 er et lokomotiv med lang adresse 128-9999 og 14 hastighedstrin.
	- 34 er et lokomotiv med lang adresse 128-9999 og 28/126 hastighedstrin.
	- For lokomotiv i *omvendt* retning, læg 1 til ovenstående CV29-værdier.
- Hvis CV 19 er > 0, er dette den adresse, lokomotivet vil svare på. Det anbefales at indstille CV 19=0 for at deaktivere denne adresse.
- Lokomotivadresse nummer 3 er forbudt. Dette er den mest almindelige standardadresse for nye dekodere.
- Få dit lokomotiv til at starte og stoppe jævnt, ideelt set med en hastighed, der er proportional med, hvor meget du drejer på FRED-knappen. Et lokomotiv, der springer af sted, er ikke sjovt at køre.
  - CV 3 styrer accelerationen, og du kan bruge enhver værdi, men ikke for lang.
  - CV 4 styrer nedbremsningen, og du bør bruge en lille værdi, så lokomotivet kan stoppes på en kort strækning.
- Lokomotivets tophastighed skal være "sikker". Juster værdien CV 5 for dette.

#### Klargøring af lokomotivet
- Brug hjul, der opfylder kravene, se nedenfor.
- Rengør hjulene og strømaftagerne for optimal strømoptagelse.
- Hvis dit lokomotiv har gummiringe mod hjulslip, så tjek at de er i orden. Lokomotiver med hjul til gummiringe vil ikke køre godt uden disse ringe.
- Test dine lokomotiver før træffet ved at køre dem på en bane, ikke kun på en testbænk.
- Hvis dit lokomotiv svigter under træffet, er der forhåbentlig nogen, der kan stille et reservelokomotiv til rådighed. Så tag nogle ekstra lokomotiver med.
 
For H0-lokomotiver:
- Hjul [NEM 310](https://www.morop.eu/images/NEM_register/NEM_E/nem310_en_2009_20111116.pdf) bør betragtes som et minimumskrav,
men [RP 25](https://www.nmra.org/sites/default/files/standards/sandrp/pdf/RP-25%202009.07.pdf) er ofte påkrævet.
- Brug FREMO-godkendte koblinger - *Fleischmann 6511* eller [*Weinert 8641*](https://weinert-modellbau.de/shop/weinert-modellbau-h0/bauteile-h0/grosspackung-kupplungen-zum-einsetzen-in-die-pufferbohle-detail).
- Juster hjulenes back-to-back til 14,5 mm ± 0,1 mm.

#### Klargøring af passagertog med styrevogn
Det anbefales, at lokomotivet og styrevognen i den anden ende har synkroniseret lys, der skifter med togets retning.
Det betyder, at de skal have samme DCC-adresse og samme funktioner for frontlys og baglygter. Disse indstillinger ændres i dekoderindstillingerne.

#### Forberedelse af FRED
FRED-kørehåndtaget er det eneste, der skal bruges ved FREMO-træf.
- Sørg for, at din FRED er mærket med operatør, litra og inventarnummer, eksempel **DB MZ 1456**. Det hjælper folk med at finde den rigtige FRED.
- Det anbefales også at skrive de vigtigste lokomotivfunktioner på FRED-mærkatet. Som minimum skal lysfunktioner, horn og motor dokumenteres.
- Bemærk, at funktioner over F8 nogle gange ikke virker ved FREMO-træf på grund af begrænsninger i den digitale central, der anvendes. Så gør alle vigtige funktioner tilgængelige på F1-F8.
- Selvom du ikke har en FRED til dine lokomotiver, skal du forberede et FRED-mærkat.

#### Forberedelse af lokomotivkort
- Alle lokomotiver, der kører køreplanlagte tog, skal normalt have et lokomotivkort.
- Et lokomotivkort skal have en gennemsigtig lomme i kreditkortstørrelse, hvor lokomotivets omløbsplan sættes i.
- Lokomotivkort kan du f.eks. fremstille med [Lok- og vognkortappen](https://wagoncardapp.azurewebsites.net/).

### På træffet
Man **kan** ikke bare sætte et lokomotiv med en ikke-reserveret adresse på banen.
Ved modultræf skal lokomotivadresser koordineres. Der er to hovedmåder at gøre dette på:
- **Brug reserverede FREMO-adresser:** du har fået et sæt adresser af FREMO, eller du skal låne en reserveret adresse fra en, der har, eller
- **Brug adressereservation pr. træf:** Reserver din eksisterende lokomotivadresse på forhånd eller på stedet, før du sætter lokomotivet på banen.
Hvis din adresse allerede er optaget af en anden, skal du reservere en anden adresse, der er fri, og ændre dit lokomotivs adresse til den.