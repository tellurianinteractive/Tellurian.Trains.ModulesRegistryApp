## Hilfe - Modul
Was ist ein Modul? Wenn Du Segmente hast, die zusammengebaut werden müssen, gib sie als *ein* Modul mit einer Anzahl von Segmenten ein.
Das ist typisch für ein Bahnhofsmodul, aber auch andere feste Kombinationen von Segmenten sollten als *ein* Modul betrachtet werden.
Nur wenn ein Segment mit beliebigen anderen Modulen kombiniert werden kann, sollte es als eigenes Modul eingegeben werden.

> HINWEIS: Ein *Modul* ist nicht automatisch ein *Bahnhof*. Um *Bahnhofsgleise* und *Frachtkunden* hinzuzufügen, musst Du es zu einem *Bahnhof* machen.
> Der *Bahnhof* wird dann mit Deinem Modul verknüpft.

Neben den selbsterklärenden Feldern im Formular brauchen einige Felder eine Erklärung:
- **Name** und **FREMO Nr.**
Du kannst Deinem Modul einen beliebigen beschreibenden Namen geben, es muss nicht Dein *FREMO-Eigentümerkürzel* + FREMO-Nummer sein.
Die FREMO-Nummer wird stattdessen mit dem *FREMO-Eigentümerkürzel* aus Deinen persönlichen Daten kombiniert, damit die FREMO-Kennung des Moduls stimmt.
#### Variante oder Box-Markierung
Gib entweder **Variante** oder **Box-Markierung** an, nicht beides.
> **WICHTIG: Die Kombination aus *Name* und *Variante* muss für alle Deine Module eindeutig sein.**
> Es darf nur ein Modul mit einem *Namen* ohne *Variante* geben, sonst müssen alle Module mit demselben *Namen* eine *Variante* haben.
- **Variante** wird verwendet, wenn ein Modul auf verschiedene Weise zusammengebaut werden kann,
sodass Du jede Variante als *eigenes* Modul mit *demselben* Namen,
aber mit anderen Eigenschaften und Zeichnungen eingeben musst. Gib für jedes eine andere *Variante* an, zum Beispiel *kurz* und *lang*.
- **Box-Markierung** wird in allen anderen Fällen verwendet und soll die Bezeichnung der Box sein, in der das Modul gelagert wird. Wenn mehrere Module in derselben Box sind, sollen sie dieselbe *Box-Markierung* haben.
#### Jahre des Vorbilds
Weder **Modell ab Jahr** noch **Modell bis Jahr** ist ein Pflichtfeld.
- Wenn Du **Modell ab Jahr** leer lässt, bedeutet das vor 1900.
- Wenn Du **Modell bis Jahr** leer lässt, bedeutet das *bis auf Weiteres*.
#### Themen
- **Primäres Thema** ist das, wofür das Modul gebaut ist: *Europa* oder *Nordamerika*. Frachtbriefe werden nur zwischen Bahnhöfen erstellt, deren Module dasselbe primäre Thema haben.
Lass es leer, um das Thema des Modulstandards zu verwenden, oder *Europa*, wenn der Standard für jedes Thema gilt.
- **Sekundäres Thema** ist freiwillig. Damit kannst Du das Modul auch zu Anlagen mit diesem Thema anmelden; es ergibt keine Frachtbriefe.
- **Themenhinweis** ist ein freier Text über die Landschaft des Moduls.
#### Maße
Ein Modul kann eine Kurve, eine Gerade oder eine Kombination aus beidem sein. Die Länge eines Moduls ergibt sich aus:
- **Radius** und **Winkel** des Kurventeils plus der Länge des geraden Teils, **Gerade**.
- Die Gesamtlänge des Moduls wird von der Anwendung berechnet.
- Du kannst auch die **Breite** des Moduls angeben, gemessen an der breitesten Stelle.
- Wenn das Modul eine **Modulzeichnung** hat, werden die Maße aus der Zeichnung übernommen. Ein Modul mit mehr als zwei Endplatten oder mit einer anderen Form als einer Geraden und einer Kurve zeigt stattdessen **Siehe Zeichnung für Maße**.
#### Durchg. Gleise
- Ein durchgehendes Gleis bedeutet ein eingleisiges Modul.
- Zwei durchgehende Gleise bedeuten ein zweigleisiges Modul.

Es kann Module mit mehr als zwei durchgehenden Gleisen geben, aber eher selten und für besondere Anlagen.
#### Kontrollkästchen
- **Ist nicht verfügbar?** bedeutet, dass das Modul nicht zu einem Treffen angemeldet werden kann.
- **Ist eigenständig?** bedeutet, dass das Modul frei auf seinen Beinen stehen kann.
- **Ist Signalmodul?** bedeutet, dass das Modul ein eigenes Signalmodul ist, das mit anderen Modulen
zwischen dem Signal und dem Bahnhof oder der Strecke, die es schützt, aufgestellt werden kann.
- **Ist Drehscheibe?** bedeutet, dass das Modul eine Drehscheibe hat oder ist.
- **Ist duckunder?** bedeutet, dass das Modul als Durchgang unter den Gleisen geeignet ist.
#### Sichtbarkeit
Du kannst steuern, wer die Daten Deiner Module und Bahnhöfe sehen kann:
- **Private** bedeutet, dass nur Du und *Datenadministratoren* der Gruppen, in denen Du Mitglied bist, Dein Modul oder Deinen Bahnhof sehen können.
- **Gruppenmitglieder** bedeutet, dass *alle Mitglieder* aller Gruppen, in denen Du Mitglied bist, Dein Modul oder Deinen Bahnhof sehen können.
- **Domain-Mitglieder** bedeutet, dass *alle Mitglieder* aller Gruppen derselben *Domain* wie eine Gruppe, in der Du Mitglied bist, Dein Modul oder Deinen Bahnhof sehen können.
- **Alle Nutzer** bedeutet, dass alle angemeldeten Benutzer Dein Modul oder Deinen Bahnhof sehen können.
>In allen Fällen können nur Du und *Datenadministratoren* der Gruppen, in denen Du Mitglied bist, die Daten Deines Moduls oder Bahnhofs ändern.
>Wenn Du ein Modul zu einem Treffen anmeldest, kann auch der *Datenadministrator* der organisierenden Gruppe die Daten Deines Moduls oder Bahnhofs ändern.

#### Zeichnungen
Unter **Dokumente hochladen** auf der Bearbeitungsseite des Moduls kannst Du Zeichnungen des Moduls hinzufügen:
- **Modulzeichnung** ist eine Zeichnung aus einer Zeichen-App, siehe [Werkzeug](/Tools). Wenn das Modul keine hat, erstellt **Zeichnung erstellen** eine aus den Maßen des Moduls,
mit den Endprofilen, die Du wählst. Ein Kurvenmodul kann gerade Längsseiten bekommen. Du kannst sie danach in der Zeichen-App ändern.
- **Zeichnung** ist eine Zeichnung im DWG-Format. Benutzer mit besonderer Berechtigung können auch eine im SketchUp-Format hochladen.

#### Ausfahrten und Richtungen
Jede Endplatte eines Moduls ist eine *Ausfahrt*. Du gibst Ausfahrten nicht im Formular ein: Es sind die in der Modulzeichnung.

Für die Richtungen von *Bahnhofsmodulen* stell Dir vor, dass Du an der Bedienstelle stehst und das Modul nördlich von Dir liegt.
Dann ist *West* *links* und *Ost* *rechts*.
Diese Richtungen sind wichtig, wenn Du die Richtungen der *Bahnhofsgleise* angibst.
