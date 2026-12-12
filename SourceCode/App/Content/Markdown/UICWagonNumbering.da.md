# UIC-standard for nummerering af lokomotiver og vogne
Forenklet til kun at gælde Europa og modeljernbanedrift.
## Oversigt
|Type af rullende materiel|Køretøjstype og interoperabilitet|Land|Klasse|Serienummer|Kontrolciffer|
|---------------------|:----------------------------------:|:-----:|:---:|:-----------:|:--------:|
|Godsvogne|00-89|01-99|0000-9999|000-999|0-9|
|Personvogne|50-79|01-99|0000-9999|001-999|0-9|
|Trækkraft|90-99|01-99||0000001-9999999 betydningen afhænger af landet|0-9|
|Specialkøretøjer|90-99|01-99|0000-9999|001-999|0-9|

I et givet land er de 7 cifre for tekniske egenskaber og serienummer tilstrækkelige
til entydigt at identificere et køretøj inden for hver gruppe af godsvogne,
personvogne, trækkraft og specialkøretøjer.

## Interoperabilitetskoder
Interoperabilitetskoder beskriver, hvordan en vogn kan bruges.
### Godsvogne

|     |*andet ciffer*| 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|:---:|:------------:|:-:|:--|:-:|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
|***første ciffer***|**Trafik**|National eller international|International|National|International|National|International|National|International|National|National eller international|
|**0**|med aksler||TSI/COTIF|TSI/COTIF||||||||
|**1**|med bogier|Bruges af industrien|TSI/COTIF|TSI/COTIF||||||||
|**2**|med aksler||TSI/COTIF|TSI/COTIF||||||||
|**3**|med bogier||TSI/COTIF|TSI/COTIF|||||||
|**4**|med aksler|Tjenestevogne|Andre vogne|Andre vogne|||||||Vogne med særlig nummerering|
|**8**|med bogier|Tjenestevogne|Andre vogne|Andre vogne|||||||Vogne med særlig nummerering|

#### Eksempler
- 01 Vogne med aksler til international brug, der opfylder TSI/COTIF.
- 02 Vogne med aksler til national brug, der opfylder TSI/COTIF.
- 10 Vogne med bogier, der bruges af industrien.
- 11 Vogne med bogier til international brug, der opfylder TSI/COTIF.
- 12 Vogne med bogier til national brug, der opfylder TSI/COTIF.
- 21 Vogne med aksler til international brug, der opfylder TSI/COTIF.
- 22 Vogne med aksler til national brug, der opfylder TSI/COTIF.
- 31 Vogne med bogier til international brug, der opfylder TSI/COTIF.
- 32 Vogne med bogier til national brug, der opfylder TSI/COTIF.
- 41 Vogne med aksler til international brug kun efter særlig aftale.
- 42 Vogne med aksler udelukkende til national brug.
- 81 Vogne med bogier til international brug kun efter særlig aftale.
- 82 Vogne med bogier udelukkende til national brug.

### Personvogne
#### Eksempler
- 50 Personvogne udelukkende til national brug.
- 51 Personvogne med klimaanlæg og til international brug, der opfylder TSI/RIC/COTIF/PPW.
- 55 Personvogne med særlig nummerering for tekniske egenskaber, til international brug efter særlig aftale.
- 56 Personvogne til international brug, der opfylder TSI/RIC/COTIF/PPW.
- 60 Personvogne, der ikke kører i betalt trafik, udelukkende til national brug.
- 61 Personvogne med klimaanlæg og til international brug, der opfylder TSI/RIC/COTIF/PPW.
