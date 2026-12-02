## Bereite Deine Lok für das Modultreffen vor
Hier sind einige Richtlinien, wie Du Deine Lokomotiven vorbereitest, bevor Du sie
bei Modultreffen aufs Gleis stellst.

### Vorbereitung vor dem Treffen
Dies sind die Dinge, die Du zu Hause oder im Club erledigen kannst, bevor Du zum Treffen reist.
 
#### Vorbereitung der Decodereinstellungen
Wenn Du es selbst kannst oder jemanden hast, der Dir helfen kann, gehe wie folgt vor, um die Einstellungen des DCC-Decoders Deiner Lok anzupassen:
- CV 29 lesen. Die Bits sind von 0 bis 7 nummeriert.
  - Wenn Bit 2 gesetzt ist, bedeutet dies Analogbetrieb. Dieser muss ausgeschaltet werden, indem dieses Bit auf Null gesetzt wird. Dadurch wird verhindert, dass die Lok bei Ausfall eines Boosters mit voller Geschwindigkeit losfährt.
  - Empfohlene Werte für CV 29 sind:
	- 0 ist eine Lok mit Kurzadresse 1-99 und 14 Fahrstufen.
	- 2 ist eine Lok mit Kurzadresse 1-99 und 28/126 Fahrstufen.
	- 32 ist eine Lok mit langer Adresse 128-9999 und 14 Fahrstufen.
	- 34 ist eine Lok mit langer Adresse 128-9999 und 28/126 Fahrstufen.
	- Für eine Lok in *Rückwärts*-Richtung addiere 1 zu den obigen CV29-Werten.
- Wenn CV 19 > 0 ist, ist dies die Adresse, auf die die Lok antwortet. Es wird empfohlen, CV 19=0 zu setzen, um diese Adresse zu deaktivieren.
- Lokadresse Nummer 3 ist verboten. Dies ist die häufigste Standardadresse neuer Decoder.
- Lass Deine Lok sanft anfahren und anhalten, idealerweise mit einer Geschwindigkeit, die proportional dazu ist, wie weit Du den FRED-Knopf drehst. Mit einer losspringenden Lok macht das Fahren keinen Spaß.
  - CV 3 steuert die Beschleunigung und Du kannst jeden Wert verwenden, aber nicht zu lange.
  - CV 4 steuert die Verzögerung und Du solltest einen kleinen Wert verwenden, damit die Lok auf einer kurzen Strecke angehalten werden kann.
- Die Höchstgeschwindigkeit der Lok sollte „sicher“ sein. Stelle dazu den Wert CV 5 ein.

#### Vorbereitung der Lok
- Verwende Räder, die den Anforderungen entsprechen, siehe unten.
- Reinige die Räder und Stromabnehmer für eine optimale Stromabnahme.
- Wenn Deine Lok Haftreifen hat, überprüfe, ob diese in Ordnung sind. Lokomotiven mit Rädern für Haftreifen fahren ohne diese nicht gut.
- Teste Deine Lokomotiven vor dem Treffen, indem Du sie auf einem Gleis fährst, nicht nur auf einem Prüfstand.
- Wenn Deine Lok während des Treffens ausfällt, gibt es hoffentlich jemanden, der eine Ersatzlok zur Verfügung stellen kann. Bringe also ein paar zusätzliche Loks mit.
 
Für H0-Lokomotiven:
- Räder nach [NEM 310](https://www.morop.eu/images/NEM_register/NEM_E/nem310_en_2009_20111116.pdf) sollten als Mindestanforderung angesehen werden,
aber [RP 25](https://www.nmra.org/sites/default/files/standards/sandrp/pdf/RP-25%202009.07.pdf) ist oft erforderlich.
- FREMO-zugelassene Kupplungen verwenden - *Fleischmann 6511* oder [*Weinert 8641*](https://weinert-modellbau.de/shop/weinert-modellbau-h0/bauteile-h0/grosspackung-kupplungen-zum-einsetzen-in-die-pufferbohle-detail).
- Das Radinnenmaß (Back-to-back) auf 14,5 mm ± 0,1 mm einstellen.

#### Vorbereitung von Wendezügen
- Es wird empfohlen, dass die Lok und der Steuerwagen am anderen Ende synchronisierte Lichter haben, die mit der Fahrtrichtung wechseln.
Das heißt, sie müssen die gleiche DCC-Adresse und die gleichen Funktionen für Spitzen- und Schlusslicht haben. Diese Einstellungen werden in den Decodereinstellungen geändert.

#### Vorbereitung des FRED
Der FRED-Regler ist der einzige, der bei FREMO-Treffen verwendet wird.
- Stelle sicher, dass Dein FRED mit Betreiber, Baureihe und Inventarnummer gekennzeichnet ist, z. B. **DB MZ 1456**. Das hilft anderen, den richtigen FRED zu finden.
- Es wird auch empfohlen, die wichtigsten Lokfunktionen auf dem FRED-Aufkleber anzugeben. Mindestens Lichtfunktionen, Horn und Motor sollten dokumentiert werden.
- Beachte, dass Funktionen über F8 bei FREMO-Treffen aufgrund von Einschränkungen der verwendeten Digitalzentrale manchmal nicht funktionieren. Lege also alle wichtigen Funktionen auf F1-F8.
- Auch wenn Du keinen FRED für Deine Loks hast, bereite einen FRED-Aufkleber vor.

#### Vorbereitung der Lokkarte
- Alle Loks, die planmäßige Züge fahren, müssen normalerweise eine Lokkarte haben.
- Eine Lokkarte muss eine transparente Tasche in Kreditkartengröße haben, in die der Lokumlaufplan gesteckt wird.
- Lokkarten kannst Du z. B. mit der [Lok- und Wagenkarten-App](https://wagoncardapp.azurewebsites.net/) erstellen.

### Beim Treffen
Du **kannst** nicht einfach eine Lok mit einer nicht reservierten Adresse aufs Gleis stellen.
Bei Modultreffen müssen Lokadressen abgestimmt werden. Dazu gibt es im Wesentlichen zwei Möglichkeiten:
- **Reservierte FREMO-Lokadressen verwenden:** Du hast von FREMO einen Satz Lokadressen erhalten, oder Du musst Dir eine reservierte Adresse von jemandem leihen, der welche hat, oder
- **Adressreservierung pro Treffen verwenden:** Reserviere Deine bestehende Lokadresse im Voraus oder am Veranstaltungsort, bevor Du die Lok aufs Gleis stellst.
Wenn Deine Adresse bereits von jemand anderem belegt ist, musst Du eine andere freie Adresse reservieren und die Adresse Deiner Lok auf diese ändern.