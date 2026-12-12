## Hjälp - Godskund
Utöver de mer självklara fälten i formuläret behöver några fält en förklaring:
- **Spår nr. eller lastområde**
är ett fritextfält där du anger platsen där kundens gods normalt hämtas eller lämnas.
Det kan vara ett *spårnummer* eller ett särskilt *lastområde* med egen beteckning.
Du kan sedan ersätta den i varje *godsflöde* när gods hämtas eller lämnas på ett annat spår eller lastområde,
till exempel när ankommande och avgående gods hanteras på olika platser.
- **Färg** kan användas om du har flera kunder på en station och vill göra det lättare att hitta för dem som växlar på din station.
Du kan ge varje plats där du har godsutväxling en *färg*.
Färgerna bör stämma med någon orienterande dokumentation som finns på stationen.
Färgerna för din stations kunder ska inte förväxlas med färgerna för externa destinationer.
- **Öppnad år** och **Stängd år** styr under vilken driftperiod kunden är relevant.
Fyll särskilt inte i *stängd år* om du vill att kunden ska finnas kvar *tills vidare*.
Bara *godskunder* som är verksamma under något av *banans* driftår används vid *matchning av gods*.
### Godsflöde
Anger gods som kunden levererar eller förbrukar:
- **Lasttyp** måste väljas. Försök att välja rätt lasttyp, eller en liknande.
Om listan inte innehåller det gods du söker
kan administratörer lägga till nya lasttyper, så be någon av dem om hjälp med det.
- **Förpackningsenhet** är ytterligare information om hur godset är förpackat, dvs. enheterna som lastas eller lossas,
och här finns också de flesta typer av *containrar*. Du kan också ange att den inte är tillämplig.
- **Dagar** är de dagar då kunden skickar eller väntar sig att ta emot godset. Förvalt är *dagligen*.
Andra dagar än *dagligen* är bara relevanta för träffar där tågen körs per veckodag och
där *matchning av gods* används.
- **Riktning** anger om kunden levererar (*skicka* eller *export*) eller förbrukar (*motta* eller *import*) godset.
*Import* och *export* matchar fraktsedlar över landsgränser, *skicka* och *motta*
matchar bara fraktsedlar med kunder i samma land.
- **Mängd** och **Mängdenhet** är mängden gods i varje sändning.
Det enklaste är att använda *vagnar* eller *tågsätt*, men andra mer avancerade mängder kan användas,
och då måste användaren räkna ut hur många vagnar som verkligen behövs med hänsyn till varje vagnstyps kapacitet.
- **Max tågsättslängd (vagnar)** är det högsta antalet *vagnar* som kan tas emot i ett tågsätt.
- **Lastning/lossning klar** används för att styra när vagnar är klara att användas
för en annan sändning eller skickas tomma till en annan plats.
Du kan välja relativa eller absoluta tider, eller ange att det inte är tillämpligt.
#### Annat...-fälten
Fyll bara i de här fälten för att ersätta det som anges för *kunden* och den valda *lasttypen*:
- **Annan vagnslittera** ersätter de förvalda vagnslitterorna för den valda *lasttypen*.
- **Annat spår nr. eller lastningsområde** ersätter det *spår eller lastområde* som anges för kunden.
- **Annan färg** ersätter den *färg* som anges för kunden.
- **Annat från-år** och **Annat till-år** ska bara fyllas i om det är historiskt relevant och skiljer sig från kundens *öppnad år* och *stängd år*.
Fyll särskilt inte i det sista året om du vill att godsflödet ska finnas kvar *tills vidare*.
