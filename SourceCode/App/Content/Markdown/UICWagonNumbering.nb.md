# UIC-standard for nummerering av lokomotiver og vogner
Forenklet til bare å gjelde Europa og modelljernbanedrift.
## Oversikt
|Type rullende materiell|Kjøretøytype og interoperabilitet|Land|Klasse|Serienummer|Kontrollsiffer|
|---------------------|:----------------------------------:|:-----:|:---:|:-----------:|:--------:|
|Godsvogner|00-89|01-99|0000-9999|000-999|0-9|
|Personvogner|50-79|01-99|0000-9999|001-999|0-9|
|Trekkraftmateriell|90-99|01-99||0000001-9999999 betydningen avhenger av landet|0-9|
|Spesialkjøretøy|90-99|01-99|0000-9999|001-999|0-9|

I et gitt land er de 7 sifrene for tekniske egenskaper og serienummer nok
til entydig å identifisere et kjøretøy innenfor hver gruppe av godsvogner,
personvogner, trekkraftmateriell og spesialkjøretøy.

## Interoperabilitetskoder
Interoperabilitetskoder beskriver hvordan en vogn kan brukes.
### Godsvogner

|     |*andre siffer*| 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|:---:|:------------:|:-:|:--|:-:|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
|***første siffer***|**Trafikk**|Nasjonal eller internasjonal|Internasjonal|Nasjonal|Internasjonal|Nasjonal|Internasjonal|Nasjonal|Internasjonal|Nasjonal|Nasjonal eller internasjonal|
|**0**|med aksler||TSI/COTIF|TSI/COTIF||||||||
|**1**|med boggier|Brukes av industrien|TSI/COTIF|TSI/COTIF||||||||
|**2**|med aksler||TSI/COTIF|TSI/COTIF||||||||
|**3**|med boggier||TSI/COTIF|TSI/COTIF|||||||
|**4**|med aksler|Tjenestevogner|Andre vogner|Andre vogner|||||||Vogner med spesiell nummerering|
|**8**|med boggier|Tjenestevogner|Andre vogner|Andre vogner|||||||Vogner med spesiell nummerering|

#### Eksempler
- 01 Vogner med aksler for internasjonal bruk som oppfyller TSI/COTIF.
- 02 Vogner med aksler for nasjonal bruk som oppfyller TSI/COTIF.
- 10 Vogner med boggier som brukes av industrien.
- 11 Vogner med boggier for internasjonal bruk som oppfyller TSI/COTIF.
- 12 Vogner med boggier for nasjonal bruk som oppfyller TSI/COTIF.
- 21 Vogner med aksler for internasjonal bruk som oppfyller TSI/COTIF.
- 22 Vogner med aksler for nasjonal bruk som oppfyller TSI/COTIF.
- 31 Vogner med boggier for internasjonal bruk som oppfyller TSI/COTIF.
- 32 Vogner med boggier for nasjonal bruk som oppfyller TSI/COTIF.
- 41 Vogner med aksler for internasjonal bruk bare etter særskilt avtale.
- 42 Vogner med aksler utelukkende for nasjonal bruk.
- 81 Vogner med boggier for internasjonal bruk bare etter særskilt avtale.
- 82 Vogner med boggier utelukkende for nasjonal bruk.

### Personvogner
#### Eksempler
- 50 Personvogner utelukkende for nasjonal bruk.
- 51 Personvogner med klimaanlegg og for internasjonal bruk som oppfyller TSI/RIC/COTIF/PPW.
- 55 Personvogner med spesiell nummerering for tekniske egenskaper, for internasjonal bruk etter særskilt avtale.
- 56 Personvogner for internasjonal bruk som oppfyller TSI/RIC/COTIF/PPW.
- 60 Personvogner som ikke går i betalt trafikk, utelukkende for nasjonal bruk.
- 61 Personvogner med klimaanlegg og for internasjonal bruk som oppfyller TSI/RIC/COTIF/PPW.
