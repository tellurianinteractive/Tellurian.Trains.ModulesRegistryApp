# UIC-standard för lok- och vagnsnumrering
Förenklad till att bara gälla Europa och modelljärnvägsdrift.
## Översikt
|Typ av rullande materiel|Fordonstyp och interoperabilitet|Land|Klass|Serienummer|Kontrollsiffra|
|---------------------|:----------------------------------:|:-----:|:---:|:-----------:|:--------:|
|Godsvagnar|00-89|01-99|0000-9999|000-999|0-9|
|Personvagnar|50-79|01-99|0000-9999|001-999|0-9|
|Dragfordon|90-99|01-99||0000001-9999999 betydelsen beror på landet|0-9|
|Specialfordon|90-99|01-99|0000-9999|001-999|0-9|

I ett visst land räcker de 7 siffrorna för tekniska egenskaper och serienummer
för att entydigt identifiera ett fordon inom varje grupp av godsvagnar,
personvagnar, dragfordon och specialfordon.

## Interoperabilitetskoder
Interoperabilitetskoder beskriver hur en vagn kan användas.
### Godsvagnar

|     |*andra siffran*| 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|:---:|:------------:|:-:|:--|:-:|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
|***första siffran***|**Trafik**|Nationell eller internationell|Internationell|Nationell|Internationell|Nationell|Internationell|Nationell|Internationell|Nationell|Nationell eller internationell|
|**0**|med axlar||TSI/COTIF|TSI/COTIF||||||||
|**1**|med boggier|Används av industrin|TSI/COTIF|TSI/COTIF||||||||
|**2**|med axlar||TSI/COTIF|TSI/COTIF||||||||
|**3**|med boggier||TSI/COTIF|TSI/COTIF|||||||
|**4**|med axlar|Tjänstevagnar|Övriga vagnar|Övriga vagnar|||||||Vagnar med särskild numrering|
|**8**|med boggier|Tjänstevagnar|Övriga vagnar|Övriga vagnar|||||||Vagnar med särskild numrering|

#### Exempel
- 01 Vagnar med axlar för internationell användning som uppfyller TSI/COTIF.
- 02 Vagnar med axlar för nationell användning som uppfyller TSI/COTIF.
- 10 Vagnar med boggier som används av industrin.
- 11 Vagnar med boggier för internationell användning som uppfyller TSI/COTIF.
- 12 Vagnar med boggier för nationell användning som uppfyller TSI/COTIF.
- 21 Vagnar med axlar för internationell användning som uppfyller TSI/COTIF.
- 22 Vagnar med axlar för nationell användning som uppfyller TSI/COTIF.
- 31 Vagnar med boggier för internationell användning som uppfyller TSI/COTIF.
- 32 Vagnar med boggier för nationell användning som uppfyller TSI/COTIF.
- 41 Vagnar med axlar för internationell användning bara enligt särskild överenskommelse.
- 42 Vagnar med axlar för bara nationell användning.
- 81 Vagnar med boggier för internationell användning bara enligt särskild överenskommelse.
- 82 Vagnar med boggier för bara nationell användning.

### Personvagnar
#### Exempel
- 50 Personvagnar för bara nationell användning.
- 51 Personvagnar med luftkonditionering och för internationell användning som uppfyller TSI/RIC/COTIF/PPW.
- 55 Personvagnar med särskild numrering för tekniska egenskaper, för internationell användning enligt särskild överenskommelse.
- 56 Personvagnar för internationell användning som uppfyller TSI/RIC/COTIF/PPW.
- 60 Personvagnar som inte går i betald trafik, för bara nationell användning.
- 61 Personvagnar med luftkonditionering och för internationell användning som uppfyller TSI/RIC/COTIF/PPW.
