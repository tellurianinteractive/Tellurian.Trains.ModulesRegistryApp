## Forbered loket ditt til modultreffet
Her er noen retningslinjer for å forberede lokene dine før du setter dem på sporet
på modultreff.

### Forberedelse før treffet
Dette er tingene du kan gjøre hjemme eller i klubben før du reiser til treffet.
 
#### Forberedelse av dekoderinnstillinger
Hvis du har ferdighetene eller har noen som kan hjelpe deg, gjør følgende for å justere innstillingene til lokets DCC-dekoder:
- Les CV 29. Bits er nummerert fra 0 til 7.
  - Hvis bit 2 er satt, betyr det analog drift. Den må slås av ved å sette denne biten til null. Dette hindrer loket i å kjøre i full fart hvis en booster svikter.
  - Anbefalte CV 29-verdier er:
	- 0 er et lok med kort adresse 1-99 og 14 hastighetstrinn.
	- 2 er et lok med kort adresse 1-99 og 28/126 hastighetstrinn.
	- 32 er et lok med lang adresse 128-9999 og 14 hastighetstrinn.
	- 34 er et lok med lang adresse 128-9999 og 28/126 hastighetstrinn.
	- For lok i *revers* retning, legg til 1 til CV29-verdiene ovenfor.
- Hvis CV 19 er > 0, er dette adressen loket vil svare på. Det anbefales å sette CV 19=0 for å deaktivere denne adressen.
- Lokadresse nummer 3 er forbudt. Dette er den vanligste standardadressen til nye dekodere.
- Få loket til å starte og stoppe jevnt, ideelt sett med en hastighet som er proporsjonal med hvor mye du dreier på FRED-knappen. Et lok som hopper av gårde er ikke morsomt å kjøre.
  - CV 3 styrer akselerasjonen og du kan bruke hvilken som helst verdi, men ikke for lang.
  - CV 4 styrer nedbremsingen og du bør bruke en liten verdi slik at loket kan stoppes på en kort strekning.
- Toppfarten til loket skal være "sikker". Juster verdien CV 5 for dette.

#### Klargjøring av lok
- Bruk hjul som oppfyller kravene, se nedenfor.
- Rengjør hjulene og kontaktbladene for optimalt strømopptak.
- Hvis loket ditt har gummiringer mot hjulspinn, sjekk at de er i orden. Lok med hjul for gummiringer vil ikke gå bra uten disse ringene.
- Test lokene dine før treffet ved å kjøre dem på en bane, ikke bare i en testbenk.
- Hvis loket ditt svikter under treffet, er det forhåpentligvis noen som kan skaffe et reservelok. Så ta med noen ekstra lok.
 
For H0-lok:
- Hjul [NEM 310](https://www.morop.eu/images/NEM_register/NEM_E/nem310_en_2009_20111116.pdf) bør betraktes som et minimumskrav,
men [RP 25](https://www.nmra.org/sites/default/files/standards/sandrp/pdf/RP-25%202009.07.pdf) er ofte nødvendig.
- Bruk FREMO-godkjente koblinger - *Fleischmann 6511* eller [*Weinert 8641*](https://weinert-modellbau.de/shop/weinert-modellbau-h0/bauteile-h0/grosspackung-kupplungen-zum-einsetzen-in-die-pufferbohle-detail).
- Juster hjulenes back-to-back til 14,5 mm ± 0,1 mm.

#### Klargjøring av persontog med styrevogn
Det anbefales at loket og styrevognen i den andre enden har synkroniserte lys som skifter med togets retning.
Dette betyr at de må ha samme DCC-adresse og samme funksjoner for frontlys og baklys. Disse innstillingene endres i dekoderinnstillingene.

#### Forberedelse av FRED
FRED-kjørehåndtaket er oftest det eneste som skal brukes på FREMO-treff.
- Sørg for at din FRED er merket med togoperatør, klasse og inventarnummer, eksempel **DB MZ 1456**. Dette hjelper folk til å finne riktig FRED.
- Det anbefales også å sette viktige lokfunksjoner på FRED-klistremerket. Minst lysfunksjoner, horn og motor bør dokumenteres.
- Merk at funksjoner over F8 noen ganger ikke fungerer på FREMO-treff, på grunn av begrensninger i den digitale sentralen som brukes. Så gjør alle viktige funksjoner tilgjengelige på F1-F8.
- Selv om du ikke har en FRED til lokene dine, forbered et FRED-klistremerke.

#### Forberedelse av lokkort
- Alle lok som kjører rutetog skal vanligvis ha lokkort.
- Et lokkort må ha en gjennomsiktig lomme i kredittkortstørrelse, hvor lokets omløpsplan settes inn.
- Lokkort kan du f.eks. lage med [lok- og vognkort-appen](https://wagoncardapp.azurewebsites.net/).

### På treffet
Du **kan ikke** bare sette et lok med en ikke-reservert adresse på banen.
Ved modultreff skal lokadresser koordineres. Det er to hovedmåter å gjøre dette på:
- **Bruk reserverte FREMO-lokadresser:** du har fått et sett med lokadresser av FREMO, eller du må låne en reservert adresse fra noen som har, eller
- **Bruk adressereservasjon per treff:** Reserver din eksisterende lokadresse på forhånd eller på stedet før du setter loket på banen.
Hvis adressen din allerede er opptatt av noen andre, må du reservere en annen adresse som er ledig, og endre lokadressen til den.