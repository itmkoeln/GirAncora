# GirAncora

**Deutsch** · [English](README.en.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [Türkçe](README.tr.md) · [Français](README.fr.md)

Kreisförmiger Programmstarter für Windows 10, 11 und Windows Server 2016 bis 2025.

**Schnellzugriff statt überladenem Startmenü:** Deine wichtigsten Programme, Ordner und Links liegen in einem Kreis, eine Taste entfernt. Keine Werbung, keine Vorschläge, kein Konto.

**[Neueste Version herunterladen](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

Der Name verbindet italienisch *giro* (Kreis) und *ancora* (Anker); „gira ancora“ heißt „dreht sich weiter“. Die Idee stammt von Circle Dock, der Code ist vollständig neu.

## Bedienung

| Aktion | Wirkung |
|---|---|
| Strg+Alt+Leertaste | Dock öffnen oder schließen |
| Mausrad auf der Mitte, Strg+Bild ab/auf | Dock wechseln, wenn es mehrere gibt |
| Mausrad, Pfeiltasten | Drehen |
| Strg+Mausrad | Transparenz ändern |
| Klick | Starten, Gruppe oder Ordner öffnen |
| Klick auf ein laufendes Programm | Zu seinem Fenster wechseln; mehrere Fenster erscheinen als Ring |
| Mittelklick | Gruppe: alles darin starten. Programm: neues Fenster |
| Klick in die Mitte einer Gruppe, Esc | Zurück; Esc schließt auf oberster Ebene |
| Strg+Umschalt+F oder Klick in die Mitte, dann tippen | Alle installierten Apps durchsuchen und starten; Pfeil rechts vervollständigt |
| Programm gedrückt halten | Zuletzt benutzte Dateien als Ring |
| Datei auf ein Programm ziehen | Damit öffnen; auf einem Ordner fragt das Dock nach Kopieren oder Verschieben |
| Strg+Umschalt+Eingabe | Als Administrator starten |
| Tab | Symbol per Tastatur wählen |
| Dateien, Ordner oder Links hineinziehen | Hinzufügen |
| Symbol ziehen | Umsortieren, in eine Gruppe legen, auf die Mitte = eine Ebene höher |
| Mitte oder freie Fläche ziehen | Dock verschieben |
| Rechtsklick | Menü mit allen Funktionen |
| Strg+Umschalt+E, Strg+Umschalt+Entf | Bearbeiten, entfernen |

Alle Tasten lassen sich unter **Einstellungen > Bedienung > Tastenkürzel** ändern. Das Dock startet mit Windows, erscheint an seiner letzten Position und bleibt wahlweise im Vordergrund oder im Hintergrund, also hinter den Fenstern und vor dem Desktop. Umschalten per Rechtsklick oder unter **Bedienung**.

**Mini-Dock:** Unter **Einstellungen** > **Bedienung** schaltest du einen kleinen Kreis am Bildschirmrand ein. Er zeigt bis zu fünf Symbole und bleibt immer zu sehen. Ein Klick auf seine Mitte öffnet das große Dock daneben. Ziehen verschiebt ihn, auch an einen anderen Rand oder Monitor. Mit der rechten Maustaste wählst du die Symbole.

**Hinausziehen und entfernen:** Ziehst du eine Datei, einen Ordner oder ein Programm aus dem Kreis hinaus, legst du es dort ab, etwa in einer E-Mail oder einem Ordner. Programme werden dabei als Verknüpfung abgelegt, alles andere als Kopie; das Original bleibt, wo es ist. Innerhalb des Kreises ordnest du um. Beim Ziehen wird die Mitte zum Papierkorb: Was du dort loslässt, nimmt GirAncora nach einer Rückfrage aus dem Dock.

**Fächer:** Mit **Beim Schweben über einem Programm Fenster, Dateien und Aufgaben zeigen** in den Einstellungen klappt neben einem Programm eine Liste auf, sobald der Zeiger kurz darauf ruht: offene Fenster, zuletzt benutzte Dateien und Aufgaben wie „Neues privates Fenster“.

## Suchen, rechnen, umrechnen

Die Suche findet Apps und Seiten der Windows-Einstellungen. Sie rechnet (`12*7`, `200+10%`) und wandelt um (`5 km in mi`, `20 usd in eur`).

Unter **Einstellungen > Bedienung** schaltest du mehr dazu, ab Werk ist es aus:

- **Befehle:** „timer 10 Nudeln“, „wecker 14:30“, „aufgabe Milch morgen“, „nicht stören 1h“ oder „notiz …“. Auch die Seiten der Einstellungen finden sich so.
- **Websuche:** „g Köln“ sucht bei Google, „d“ bei DuckDuckGo, „k“ in der OpenStreetMap-Karte. Eigene Kürzel trägst du unter **Erweitert** ein. Der Text geht erst beim Öffnen an deinen Browser.
- **Emojis:** „:lachen“ zeigt passende Zeichen, ein Klick kopiert.
- **Kontakte:** Aus einer vCard-Datei auf deinem PC. Ein Klick öffnet Mail oder Telefon.

**In Dateien suchen:** Beginnt die Eingabe mit `?`, etwa `?mietvertrag`, folgen hinter Apps und Befehlen auch Dateien, in denen das Wort steht. Dafür fragt GirAncora den Index, den Windows für die eigene Suche ohnehin führt; es liest selbst keine Datei und schickt nichts ins Internet. Gefunden wird nur, was Windows indiziert (**Windows-Einstellungen > Datenschutz und Sicherheit > Suche**).

## Docks, Abläufe und Systemaktionen

Rechtsklick auf die Mitte: Unter **Docks** legst du weitere an, zum Beispiel für Arbeit und Privat. Jedes kann eine eigene Taste haben oder von selbst erscheinen: nach Uhrzeit und Wochentag, aktivem Programm, Netzwerk, Zahl der Monitore, Remotedesktop, Akkubetrieb oder einer vorhandenen Datei, auch kombiniert. Unter **Hinzufügen** findest du außerdem **Ablauf** (mehrere Programme nacheinander, mit Pausen) und **Systemaktionen** wie Sperren, Lautstärke oder Bildschirmfoto.

Ein Symbol muss nicht immer da sein: **Rechtsklick > Nur anzeigen, wenn…** bindet es an Zeit, Netzwerk, Programm, Monitore und mehr. Ausgeblendetes findest du mit einem Rechtsklick auf die Mitte. Ein Ablauf kann von selbst starten, sobald du ein bestimmtes USB-Laufwerk einsteckst (Rechtsklick auf das Laufwerk).

**Aufzeichnen:** **Hinzufügen** > **Ablauf aufzeichnen** merkt sich, welche Programme du der Reihe nach startest und wo ihre Fenster liegen. Am Ende entscheidest du, ob die Pausen dazwischen zum Ablauf gehören. Tasten, Dateien und Webseiten werden nicht aufgezeichnet.

**Bedingungen verbinden:** Bei Docks, Symbolen und Regeln wählst du „**selbst verbinden (und/oder)**“ und legst für jede Bedingung fest, ob sie mit „und“ oder „oder“ anschließt. „Und“ gilt zuerst: Netzwerk Büro und Montag bis Freitag, oder drei Monitore.

**Regeln:** Unter **Docks** > **Regeln** schaltet eine Regel „Nicht stören“ ein, solange sie zutrifft, oder schlägt einen Ablauf oder ein Fensterlayout vor. Gestartet wird erst, wenn du auf den Hinweis klickst.

**Profile:** Unter **Docks > Profile verwalten** legst du weitere Profile an, für Arbeit und Privat oder für mehrere Personen. Jedes hat eigene Docks, Einstellungen, Kalender, Aufgaben, Zettel, Layouts und Abläufe. Ein neues fängt leer an oder übernimmt alles. Mit Bedingungen wechselt GirAncora von selbst, etwa im WLAN der Firma oder nach Feierabend; ein Klick auf den Hinweis bringt dich zurück. Beim Wechsel startet GirAncora kurz neu, laufende Timer ziehen mit um.

**Kennwort:** Jedes weitere Profil kann ein Kennwort bekommen. Seine Daten werden verschlüsselt, sobald du wechselst, GirAncora beendest, Windows sperrst oder 15 Minuten nichts tust; danach fragt GirAncora nach Kennwort oder Windows Hello. Solange das Profil offen ist, liegen die Dateien unverschlüsselt auf dem PC. Ein vergessenes Kennwort lässt sich nicht zurücksetzen, die Daten sind dann verloren. Das erste Profil bleibt ohne Kennwort.

**Sperrzeit und Sicherung eines geschützten Profils:** Unter **Profile verwalten** stellst du ein, nach wie vielen Minuten ohne Eingabe das Profil verschlossen wird. Mit **Sichern** speicherst du es verschlüsselt in eine Datei, mit **Von selbst in einen Ordner** geschieht das bei jedem Verschließen. Auf einem anderen PC öffnest du sie mit **Sicherung öffnen**; es entsteht immer ein weiteres Profil, nichts wird überschrieben. Eine Sicherung öffnet nur das Kennwort, das beim Sichern galt. Anmeldungen bei Kalendern und Servern hängen am Windows-Konto und sind auf dem anderen PC neu einzugeben.

**Mini-Dock:** Dateien lassen sich direkt auf ein Symbol im Mini-Dock ziehen. Auf der Mitte geht nach einem Moment das große Dock auf. Ungelesene Nachrichten stehen auch hier als Zahl am Symbol.

## Mehrere Monitore

Unter **Einstellungen > Anordnung > Monitore** legst du fest, ob ein Dock frei beweglich ist, auf jedem Monitor eines liegt oder nur auf ausgewählten. Je Monitor wählst du das Dock: überall dasselbe oder verschiedene. Weitere Docks legst du per Rechtsklick auf die Mitte unter **Docks** an.

- Steckst du einen Monitor ab, wandert sein Dock auf den Hauptmonitor und kehrt beim Anstecken zurück.
- **Kombination:** von links nach rechts eintippen oder auswählen, zum Beispiel `1/2` für zwei, `1/2/1` für drei oder `1/2/3/4` für vier Monitore. `0` heißt kein Dock, `a` automatisch nach den Bedingungen. Fehlende Docks legt GirAncora an.
- **Profile:** Die Verteilung gilt für genau die angeschlossenen Monitore. Richtest du sie im Büro und zu Hause je einmal ein, wechselt GirAncora danach von selbst. Mehrere Profile für dieselben Monitore schaltest du im Menü des Docks um.
- Auf Wunsch öffnen Programme auf dem Monitor des Docks, und die Punkte zeigen nur Fenster auf diesem Monitor.
- **Fenster verschieben:** Rechtsklick auf das Symbol oder überall `Strg+Alt+Umschalt+M` für den nächsten Monitor.

Drei Mini-Helfer sind für mehrere Monitore gedacht: **Fenster zwischen Monitoren tauschen**, **Andere Monitore abdunkeln** (von Hand, bei Vollbild oder während Pomodoro) und **Helligkeit der Monitore**. Die Helligkeit externer Monitore geht über DDC/CI, das bei manchen erst im Menü des Monitors eingeschaltet werden muss.

## Laufwerke

Drei Wege, einzeln einschaltbar unter **Einstellungen > Laufwerke**, ab Werk ist keiner an:

- **Symbol „Laufwerke“:** öffnet einen Ring mit allen Laufwerken.
- **USB beim Einstecken:** Das Laufwerk erscheint von selbst im gewählten Dock und verschwindet beim Abziehen.
- **Anheften:** ein einzelnes Laufwerk per Rechtsklick fest ins Dock.

Ein Bogen um das Symbol zeigt den belegten Platz und wird rot, wenn wenig frei ist. Per Rechtsklick wirfst du USB-Laufwerke sicher aus; blockiert ein Programm das, nennt GirAncora es, soweit Windows es verrät. Getrennte Netzlaufwerke verbindest du dort neu. Freigaben ohne Buchstaben wie `\\nas\daten` trägst du selbst ein. Interne Festplatten, leere Kartenleser und DVD-Laufwerke, Disketten und getrennte Netzlaufwerke sind zunächst ausgeblendet, das ist für jedes Laufwerk einzeln änderbar. GirAncora sieht nur nach, solange ein Dock Laufwerke zeigt.

## Ringe, die sich selbst füllen

Die Symbole fügst du über **Hinzufügen > Mini-Helfer** ein.

- **Meistbenutzt** zeigt, was du am häufigsten über GirAncora startest. Gezählt wird nur, solange das Symbol im Dock liegt, und nur auf diesem PC. Ältere Starts zählen nach und nach weniger; per Rechtsklick löschst du einzelne Einträge oder alles.
- **Projekte** zeigt die Unterordner deiner Projektordner, zuletzt bearbeitete zuerst. Ein Projekt öffnest du im Explorer, im Terminal, in VS Code und verwandten Editoren, als Projektmappe oder auf der Seite seines Repositorys.
- **Lesezeichen** zeigt die Lesezeichen aus Edge, Chrome, Vivaldi, Brave und Firefox. Sie öffnen sich im Standardbrowser. GirAncora liest sie nur; per Rechtsklick wählst du, welche Browser und Profile erscheinen. In Firefox frisch angelegte Lesezeichen erscheinen manchmal etwas später.

**Jetzt passend** schlägt vor, was gerade dran ist. Der Ring lernt aus deinen eigenen Starts: Uhrzeit und Wochentag, das Programm davor, Netzwerk und Monitore, der nächste Termin. Deine Anordnung im Dock bleibt, wie sie ist. Gelernt wird nur, solange das Symbol im Dock liegt, und nur auf diesem PC; Netzwerk, Programm und Termin stehen dort nur als Prüfsumme. Per Rechtsklick löschst du alles.

## Fensterlayouts

Ordne deine Fenster an, dann Rechtsklick auf die Mitte: **Fensterlayouts > Jetzige Anordnung speichern**. Aufrufen kannst du ein Layout im selben Menü, als Symbol im Dock, mit eigener Tastenkombination oder über die Suche. GirAncora startet fehlende Programme und lässt andere Fenster in Ruhe.

Unter **Automatisch anwenden** gilt ein Layout, sobald genau diese Monitore angeschlossen sind oder ein Monitorprofil aktiv wird; von selbst werden dabei nur offene Fenster geordnet, außer du schaltest das Starten ein. Layouts gelten für diesen PC, Fenstertitel werden nicht gespeichert.

**Inhalte:** Zu jedem Fenster kannst du unter **Layouts verwalten** einen Ordner, Webseiten, eine Datei oder ein Terminal-Profil eintragen. Explorer-Ordner übernimmt GirAncora beim Speichern selbst. In der Vorschau verschiebst du Fenster mit der Maus. Neben Monitoren lösen auf Wunsch auch ein Dock oder ein Zeitplan ein Layout aus.


## Server und Fernzugriff

Rechtsklick auf die Mitte: Unter **Hinzufügen > Server** trägst du Remotedesktop-Verbindungen und Weboberflächen ein oder übernimmst .rdp-Dateien; hineinziehen geht auch. Ein Haken oder Kreuz am Symbol zeigt, ob der Server antwortet. Dafür öffnet GirAncora alle 30 Sekunden kurz eine Verbindung zum Port, solange das Dock sichtbar ist und jemand am PC arbeitet. Je Eintrag lässt sich das im Rechtsklick-Menü abschalten. Ist eine Sitzung schon offen, kommt sie nach vorn. Kennwörter speichert GirAncora nicht.

Die **Server-Ansicht** (Rechtsklick auf die Mitte > Hinzufügen > Mini-Helfer) zeigt alle Server in einem Fenster: Antwortzeit, letzter Ausfall samt Dauer und Verlauf der letzten 24 Stunden, nach Standort oder Kunde geordnet und mit Notiz. Zeiten ohne Prüfung bleiben als Lücke erkennbar; mit **Durchgehend prüfen** gibt es keine, solange der PC läuft. Eine Gruppe lässt sich auf einmal verbinden, der Verlauf als CSV speichern. Notizen liegen unverschlüsselt in den Einstellungen, also keine Kennwörter hineinschreiben.

## Docks teilen und aktualisieren

**Teilen:** Rechtsklick auf die Mitte, **Docks > Dieses Dock teilen**. Die `.girdock`-Datei enthält Einträge und Symbole, aber keine Tasten, Bedingungen und Benutzernamen in den Pfaden der Einträge; mitgegebene Verknüpfungsdateien bleiben unverändert. Einfügen: **Dock aus Datei einfügen** oder die Datei auf das Dock ziehen. Vorher zeigt GirAncora, was jeder Eintrag startet.

**Update per Klick:** Ist eine neue Version da, zeigt das Menü des Docks sie ganz oben an. Nach deinem Klick lädt GirAncora sie von GitHub, vergleicht die SHA-256-Prüfsumme mit der des Releases und startet neu.


## Fensterplätze

Jedes Programm kann an einem festen Platz öffnen: Hälfte, Viertel, Drittel oder eigene Maße auf einem Monitor deiner Wahl. Einstellen unter **Rechtsklick > Eigenschaften**, oder das Fenster zurechtschieben und **Aktuellen Fensterplatz merken** wählen. Ein **Ablauf** stellt so mit einem Klick den ganzen Arbeitsplatz her.

**Beiseitelegen:** `Strg+Alt+Umschalt+B` nimmt das aktive Fenster von Bildschirm und Taskleiste. Im Ring **Beiseitegelegt** (unter **Mini-Helfer**) holst du es mit einem Klick zurück, ebenso mit einem Klick auf das Programm im Dock. Beendest du GirAncora, kommen alle Fenster von selbst wieder.

**Bild im Bild:** `Strg+Alt+Umschalt+P` zeigt das aktive Fenster als kleines, lebendes Bild, das vorn bleibt; mehrere gleichzeitig gehen auch. Ein Klick holt das echte Fenster. Ziehen verschiebt, an der Ecke unten rechts oder mit dem Mausrad änderst du die Größe, mit `Strg` und Mausrad die Deckkraft. Per Rechtsklick wählst du einen Ausschnitt; die mittlere Maustaste schließt. Ein minimiertes Fenster liefert kein neues Bild, es darf aber verdeckt sein.

## Mini-Helfer

Unter **Hinzufügen > Mini-Helfer** findest du Timer und Wecker, Notizzettel, eine Farbpipette (Klick kopiert `#RRGGBB`, mit Umschalt `rgb()`) und ein Bildschirmlineal (Leertaste dreht). Timer bleiben auf diesem PC. Spielt Musik oder ein Video, zeigt die Mitte Titel und Tasten.

Fürs Arbeiten gibt es dort außerdem:

- **Auslastung**: Prozessor, Speicher, Netzwerk und Grafik als vier Bögen; ein Klick zeigt die fünf größten Verbraucher.
- **Akkustände** von Bluetooth-Geräten, Xbox-Controllern und dem PC, soweit Windows sie kennt.
- **Weltuhr** mit Tag und Nacht.
- **Nicht stören**: Hinweise von GirAncora warten und kommen danach gesammelt; auf Wunsch nach Zeitplan, während Terminen oder zusammen mit Windows.
- **Pomodoro** und ein Pausenhinweis.

Zeiten und Regeln stellst du unter **Einstellungen > Ruhe und Pausen** ein.

Mit Dateien helfen das **Ablagefach** (Dateien und Ordner darauf ziehen, später anderswohin ziehen; sie bleiben, wo sie sind), **Downloads** (das Neueste zuerst) und **Drucker** (Dateien zum Drucken darauf ziehen). Rechtsklick auf ein Laufwerk oder einen Ordner > **Was belegt den Platz?** zeigt die größten Ordner und Dateien, ohne etwas zu löschen.

**Ton, Text und Fenster:** **Lautstärke je Programm** hat für jedes Programm einen Regler und wechselt das Ausgabegerät. **Text vom Bildschirm lesen** erkennt Schrift in einem Rechteck und kopiert sie; das macht Windows auf deinem PC. **Fenster durchsichtig machen** stellt jedes offene Fenster ein und beim Beenden wieder zurück. **Virtuelle Desktops** zeigt deine Desktops als Ring; ein eigenes Dock je Desktop richtest du mit der Bedingung **Virtueller Desktop** ein.

**Technik:** Ringe für alles, was sonst ein Fenster braucht. **GitHub** zeigt Build, letzte Version und offene Meldungen deiner Projekte; für private hinterlegst du ein eigenes Token, das nur lesen darf. **Windows-Dienste** startet und beendet Dienste, die du auswählst. **Netzwerk-Info** kopiert Adresse, Router oder DNS per Klick, **Belegte Ports** zeigt, welches Programm wartet. Dazu kommen **WSL**, **Docker** und **Git-Status** deiner Projektordner.

**Werkzeuge:** **Kennwort-Erzeuger** (kopiert und räumt die Zwischenablage nach 30 Sekunden), **QR-Code** für Links und das Gäste-WLAN, **Stoppuhr** mit Runden, **Tee und Küche** mit fertigen Zeiten, **Ausschalten nach Zeit**, **Schnell-Terminal** neben dem Dock, **Bildschirmlupe** (`+` und `-` ändern die Stufe, `Esc` beendet), **Farbpalette** mit Kontrast und CSS, **Umrechner** für Einheiten, Datum und Vorwahlen, **Wörter und Zeichen zählen**, **Netzwerk-Rechner** und **Spickzettel** mit deinen Tastenkürzeln je Programm. Alles arbeitet ohne Internet.

**Tag und Alltag:** Die **Tagesübersicht** zeigt Wetter, Termine und Aufgaben, auf Wunsch von selbst beim ersten Anmelden. **Tagesring** und **Wochenrückblick** zeigen, was war und was kommt. **Gewohnheiten** zählt Tage in Folge, **Feierabend** und **Trinken** erinnern dich. **Fristen und Belege** merkt sich Verträge und Garantien samt Beleg, **Pakete** öffnet die Sendungsverfolgung. Dazu **Karteikarten**, **Haushaltsplan**, **Lernzeit**, **Einkaufsliste**, **Adventskalender** und **Akku-Pflege**. Diese Angaben bleiben auf deinem PC, nur die Einkaufsliste wandert mit deinen Aufgaben.

**Vorführen und Bedienen:** Der **Vorführmodus** verbirgt Termine, Aufgaben, Zettel und Hinweise. Dazu passen **Tasten zeigen** (nur Tastenkombinationen, nie getippter Text), **Auf dem Bildschirm zeichnen**, **Scheinwerfer**, **Mauszeiger hervorheben** und **Großer Countdown**. Der Ring **Schalter** legt Dunkelmodus, Wachhalten und mehr um, **Sonderzeichen** kopiert mit einem Klick, der **Notfall-Knopf** räumt alles weg und sperrt den PC.

**Gästemodus und gesperrte Gruppen:** Rechtsklick auf ein Symbol, **Im Gästemodus zeigen**; im Gästemodus ist nur das zu sehen. Eine Gruppe mit **Gruppe sperren** öffnet sich erst nach Windows Hello oder deinem Windows-Kennwort. Beides hält neugierige Klicks ab, verschlüsselt aber nichts.

**Bequemer bedienen:** Unter **Einstellungen > Bedienung** bei **Erweitert** startest du Symbole durch Ziehen mit der rechten Maustaste aus der Mitte oder durch bloßes Verweilen und sperrst das Dock gegen versehentliches Verschieben.

**Weitere Ringe:** **Laufende Programme**, **Browser und Profile**, **Zuletzt geschlossen**, **Letzte Office-Dateien**, **Dateivorlagen**, **Mail-Entwurf** und **Tastenkürzel senden**. Alles davon liest nur auf deinem PC.

**Mehr je Symbol:** Rechtsklick, **Weitere Eigenschaften**: ein zweites Ziel für Strg+Klick und Mittelklick, ein kleines Zeichen am Symbol, für Links der Browser samt Profil, für Programme ein anderer Benutzer, für Gruppen eine Farbe. **Als Liste öffnen** zeigt Gruppen und Ordner als Menü. **Trennlinie** teilt das Dock in Abschnitte.

**Fertige Docks und Formen:** Unter **Hinzufügen** legt **Neues Dock aus Vorlage** ein Dock für Büro, Administration, Entwicklung, Schule oder Vorträge an. Neben Kreis und Oval gibt es **Wabe**, **Quadrat**, **Viertelkreis** und **Leiste**. Die Mitte zeigt auf Wunsch dein eigenes Bild oder die nächste Aufgabe, und du bestimmst, was Klick und Mausrad dort tun.

**Weitere Anzeigen:** **Internet-Tempo** misst deinen Anschluss, **Bildschirmzeit** zählt nach dem Einschalten, womit du arbeitest, **Sonne und Mond** zeigt Mondphase und Tageslänge. **Pollenflug (Deutschland)** und **Regenradar (Deutschland)** kommen vom Deutschen Wetterdienst, **Wechselkurse** von der Europäischen Zentralbank, **Wetter anderer Orte** von MET Norway. Ins Internet geht jede Anzeige nur, wenn du sie öffnest.

**Medien:** **Spiele** listet installierte Spiele aus Steam, Epic und GOG. **Internetradio** spielt Sender, deren Adresse du einträgst, **Einschlaf-Timer** hält die Musik nach einiger Zeit an, **Sprachmemo** nimmt auf Klick auf. **OBS Studio** wechselt Szenen und startet Aufnahme und Stream. Als bewegten Hintergrund gibt es **Musik im Takt** und **Albumbild**.

**Mehr mit Zetteln:** Das Häkchen im Kopf macht aus dem Zettel eine **Checkliste**; ein Klick auf ein Kästchen hakt ab. Im Menü **⋯** fügst du ein Bild ein (auch mit `Strg+V`) oder bindest den Zettel an ein Programm. Die Suche im Dock findet auch Zettel.

**Sicherheit und Überblick:** **Kamera und Mikrofon** zeigt, wer gerade zuhört oder zusieht, und schaltet das Mikrofon stumm. **Sicherheits-Check** fasst zusammen, was Windows über Virenschutz, Firewall, Updates und Verschlüsselung meldet. **Eigene Verbindungen** listet jeden Webserver, den GirAncora selbst angesprochen hat. **Nutzung** zeigt deine häufigsten Starts, **Dock als Bild kopieren** und **Dock drucken** geben das Dock weiter.

**Eigene Symbole und Bewegung:** Rechtsklick, **Symbol gestalten** macht aus Zeichen, Emoji, Farben und Form ein Symbol. Auf der Seite Animationen lässt du das Dock beim Verschieben pendeln oder die Symbole im Leerlauf wandern. Eigene Klänge legst du als WAV in einen Ordner. Stürzt GirAncora zweimal ab, bietet es an, nur das Aussehen zurückzusetzen; von Hand geht das mit dem Startparameter `--safe`.

**Zuhause, Firma, unterwegs:** **FRITZ!Box** zeigt Verbindung, Adresse und Tempo deines Anschlusses. **Selbsthilfe** kopiert einen PC-Steckbrief, verbindet Netzlaufwerke neu, aktualisiert Richtlinien und sagt, wann dein Domänen-Kennwort abläuft. **Meldungen** liest eine Textdatei der IT und meldet Neues. **Bekannte WLANs** wechselt das WLAN, **Wege mit Verkehr** öffnet deinen Weg mit Verkehrslage, **Auflösung und Hertz** schaltet um und springt ohne Bestätigung nach 15 Sekunden zurück.

Im Ring **Schalter** gibt es dafür **Reisemodus (spart Strom)**, **Unter 20 % Akku sparen**, **Wohnzimmer-Ansicht (groß)** und **Offline melden**. Bei Servern legst du per Rechtsklick eine Wartungspause ein und wählst die **Anzeige der Verbindung**.

**Hinweise, Besprechungen, Fenster:** **Hinweis-Verlauf** sammelt, was GirAncora gemeldet hat; auf Wunsch erscheinen Hinweise im Stil des Docks. **Besprechung** zeigt den nächsten Termin, legt eine Notiz dazu an, ordnet fünf Minuten vorher deine Fenster und verbirgt Privates in Online-Terminen. **Fenster anordnen** schiebt Fenster auf Hälften und Drittel, ordnet alle und holt die vorherige Anordnung zurück.

**Dateien aufs Symbol ziehen:** **Pfad kopieren**, **Prüfsumme** (SHA-256 mit Vergleich), **Per Mail senden** und **PDF zusammenfügen und teilen**. PDF-Dateien bleiben dabei auf deinem PC.

**Befehle und Links:** `GirAncora.exe --show`, `--hide`, `--timer 5 Text`, `--search Text`, `--settings`, `--open Name`, `--layout Name` steuern das laufende Dock. Mit **girancora://-Links annehmen** unter Einstellungen > Bedienung (Erweitert) geht das auch als Link, etwa `girancora://timer?minutes=5&text=Tee`, `girancora://open?name=Editor`; bevor ein Link etwas startet, wirst du gefragt.

**Aufgaben** haben Unterpunkte, Notiz und Priorität (auch über CalDAV), Listen eine Farbe.

**Erweiterungen**: Andere Programme legen kleine JSON-Dateien in den Ordner `Extensions` deines Datenordners, der Ring zeigt sie an: `{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀","open":"https://…"}]}`. Es läuft kein fremder Code; Programme und Dateien öffnen sich erst nach Rückfrage.

**Selbsttest** (Hilfe) prüft Datenordner, Sicherungen, Ziele und Tasten und schreibt auf Wunsch 24 Stunden lang ein Protokoll. **Programme übernehmen** (Hinzufügen) kopiert Verknüpfungen aus Taskleiste, Startmenü, Desktop oder einem Ordner.

**Ablagefach auf allen PCs:** Schaltest du **Ablagefach auf allen PCs** in den Einstellungen unter **Funktionen** ein, werden abgelegte Dateien in einen Ordner kopiert, den Nextcloud, OneDrive oder ein Netzlaufwerk abgleicht. Wähle auf jedem PC denselben Ordner; mit eigenem Datenordner nimmt GirAncora dort den Unterordner `Ablage`. Kopien verschwinden nach der eingestellten Zahl von Tagen, ab Werk sieben. Zusammen dürfen sie je Ablegen 500 MB groß sein. Löschen trifft die Kopie auf allen PCs, nie das Original.

**Bildschirmaufnahme** (Element **Medien**): nimmt einen aufgezogenen Bereich, einen Monitor oder ein Fenster auf, als Video (MP4) oder als GIF bis 60 Sekunden. Mit **Ton des PCs mit aufnehmen** kommt dazu, was gerade aus den Lautsprechern klingt; das Mikrofon wird nie aufgenommen. Einem Fenster folgt die Aufnahme, wenn du es verschiebst. Ein Klick auf **Fertig** oder noch einmal auf das Symbol beendet sie. Balken und Rahmen sind ab Windows 10 Version 2004 im Video nicht zu sehen. Verarbeitet wird alles auf diesem PC, mit den Werkzeugen von Windows; auf Windows Server und den N-Ausgaben muss dafür das Media Feature Pack beziehungsweise **Media Foundation** installiert sein, GIF geht auch ohne.

**Was kann GirAncora?** steht im Menü unter **Hilfe** und in der Suche: alle Funktionen nach Themen, jede mit Bild, **Ausprobieren** und **Ins Dock**.

**Eigene Rechtsklick-Menüs**: Unter **Einstellungen** > **Bedienung** oder per Rechtsklick auf einen Eintrag im Menü legst du fest, was oben steht und was unter **Mehr** wandert.

**Bildschirmfoto** (Strg+Alt+Umschalt+S) nimmt einen Bereich, ein Fenster, einen Monitor oder mit **Langes Fenster mit Bildlauf** auch lange Inhalte auf, auf Wunsch mit Verzögerung. Das Bild liegt sofort in der Zwischenablage. Die kleine Vorschau führt zum Bearbeiten: **Pfeil**, **Rahmen**, **Marker**, **Text**, **Nummer**, **Verpixeln**, **Schwärzen** und **Zuschneiden**. **Anheften** hält das Bild als kleines Fenster vorn. Alles bleibt auf deinem PC.

**QR-Code vom Bildschirm**: Bereich aufziehen, und der Inhalt steht da. Links öffnen sich erst nach deinem Klick.

**Zeiterfassung**: Ein Klick auf das Symbol zeigt deine Projekte im Ring, ein Klick auf ein Projekt startet die Zeit, noch einer stoppt sie. Die laufende Zeit steht in der Mitte, ohne den Namen des Kunden. Nach einer Pause fragt GirAncora, ob sie zählt. Unter **Übersicht** trägst du nach, siehst Tag, Woche und Monat und machst daraus einen Stundenzettel als PDF, auf Wunsch mit Logo, Beträgen und Feldern für Unterschriften. Gebucht wird nie etwas von selbst. Alles liegt auf diesem PC; für mehrere PCs wählst du einen gemeinsamen Ordner.

**Scannen** holt Seiten vom Scanner, auch mehrere aus dem Einzug, richtet sie gerade, schneidet dunkle Ränder ab und speichert ein PDF mit durchsuchbarem Text in deinen Ordner. **PDF ausfüllen** setzt Text, Haken, Kreuze und deine Unterschrift auf ein PDF und speichert es als neue Datei; es ist keine digitale Signatur. **Druckaufträge** zeigt die Warteschlangen aller Drucker und bricht hängende Aufträge ab. **Dock drucken** macht aus deinen Docks ein Poster mit Symbolen und Tastenkürzeln. Alles bleibt auf deinem PC.

**Festplatten-Zustand** zeigt mit einer Ampel, wie es deinen Festplatten geht: Temperatur, Betriebsstunden, Abnutzung, defekte Stellen und Verlauf; dazu gibt es Selbsttests. Platten antworten nur Administratoren, deshalb fragt Windows beim Prüfen nach. Auf Wunsch prüft eine Windows-Aufgabe jeden Tag, und GirAncora warnt, wenn eine Platte schlechter wird. Die Werte liest das mitgelieferte smartctl (smartmontools, GPLv2). **DNS und Ping** fragt DNS-Einträge bei einem Server deiner Wahl ab und zeigt, wie schnell ein Rechner antwortet.

**Nachrichten** zählt neue Meldungen aus deinen RSS-Feeds am Symbol; ein Klick zeigt die Liste. **Wasserstand** zeigt den Pegel deiner Wahl, etwa Köln am Rhein, direkt am Symbol. **Amtliche Warnungen** meldet Gefahren an deinem Ort, dieselben Meldungen wie in der App NINA; welche dich betrifft, rechnet dein PC selbst aus, dein Ort verlässt ihn nicht. Webseiten öffnest du auf Wunsch als eigenes Fenster: Rechtsklick auf den Link, „Weitere Eigenschaften“.

**Uhr für Vorträge** zeigt beim Vortragen klein die Restzeit und wird gelb und rot; beim Teilen des Bildschirms siehst nur du sie. **Große Uhr** füllt einen Monitor mit Uhrzeit, Datum und nächstem Termin. **Lautsprecher und Kamera testen** spielt links und rechts einen Ton und zeigt das Kamerabild. **Augen schonen** bringt ein Nachtlicht mit eigener Stärke und erinnert auf Wunsch alle 20 Minuten an eine Augenpause. **Tastatur und Maus putzen** macht den Bildschirm schwarz und sperrt die Eingabe für 30 Sekunden bis zwei Minuten.

Für die Pause: **Schlange im Kreis**, **Minenfeld**, **Paare finden** mit den Symbolen aus deinem Dock und **Solitär**. **Würfel** rollt bis zu sechs Würfel mit 4 bis 100 Seiten, **Glücksrad** entscheidet zwischen deinen Vorschlägen, jeder mit derselben Aussicht. Bestwerte bleiben auf deinem PC. In Firmen lässt sich der Bereich per Richtlinie abschalten.

## Wetter und Kalender

Beides fügst du unter **Hinzufügen > Mini-Helfer** hinzu und richtest es unter **Einstellungen > Wetter, Kalender** ein. Das Wetter kommt weltweit von [MET Norway](https://api.met.no). Termine liest GirAncora aus iCal-Links (Google, Outlook.com, Nextcloud und andere) und aus dem klassischen Outlook, solange es läuft. Es erinnert auf Wunsch vorher und bietet bei Teams, Zoom, Meet und Webex das Beitreten an. Titel erscheinen nur unter der Maus.

Unter **Einstellungen > Wetter, Kalender > Erinnerungen** kommen auf Wunsch dazu: amtliche **Unwetterwarnungen** des Deutschen Wetterdienstes (nur Deutschland, Stufe wählbar), **Feiertage** aller 16 Bundesländer, **Schulferien** und **Geburtstage**, auch aus einer .vcf-Datei. Ein **Countdown** aus den Mini-Helfern zählt die Tage bis zu einem Datum. GirAncora kann auch Bescheid sagen, wenn Windows für Updates neu starten möchte oder die Sicherungsplatte lange nicht angeschlossen war (Rechtsklick auf das Laufwerk).

**Monatskalender** zeigt den ganzen Monat mit Kalenderwochen, Feiertagen, Terminen und Urlaub; der Pfeil klappt ihn auf eine Woche ein. **Urlaub** zählt Resttage samt Übertrag und halben Tagen, schlägt Brückentage vor, druckt eine Jahresübersicht und schreibt dir den Abwesenheitstext in vierzehn Sprachen, zum Kopieren. **Gemeinsame Zeit** zeigt über mehrere Zeitzonen, wann es für alle passt. Einen Ablauf kannst du dir per Rechtsklick, **Zu einer Uhrzeit vorschlagen** zu einer festen Zeit vorschlagen lassen; gestartet wird er erst, wenn du klickst.

## Notizzettel

Der Knopf rechts oben am Zettel legt fest, wo er liegt:

- **Nur auf diesem PC**
- **Auf allen PCs:** im Datenordner. Der Zettel erscheint auf jedem PC, der denselben Datenordner nutzt.
- **In Nextcloud:** in der App Notizen, Kategorie „GirAncora“. Zettel dieser Kategorie erscheinen auf dem PC und auf dem Handy, andere Notizen bleiben unberührt. Verwende ein App-Passwort, es liegt verschlüsselt auf dem PC.

Ohne Netz kannst du weiterschreiben. Wurde ein Zettel gleichzeitig woanders geändert, bleibt deine Fassung als eigener Zettel.


## Aufgaben

Das Symbol **Aufgaben** fügst du unter **Hinzufügen > Mini-Helfer** hinzu. Es zeigt, wie viel heute fällig ist, und öffnet die offenen Aufgaben als Ring: Ein Klick hakt ab.

- **Eintragen:** in der Dock-Suche mit `+ Zahnarzt morgen 14:00`, im Aufgabenfenster oder überall mit `Strg+Alt+Umschalt+T`.
- **Fälliges:** mit oder ohne Uhrzeit, auf Wunsch wiederkehrend. GirAncora erinnert zur Uhrzeit, ohne Uhrzeit um 9 Uhr.
- **Listen:** jede liegt entweder nur auf diesem PC, im Datenordner für alle deine PCs oder auf einem CalDAV-Server wie Nextcloud oder Synology.

**CalDAV verbinden:** Kalender unter **Einstellungen > Wetter, Kalender**, Aufgabenlisten im Aufgabenfenster unter **Listen**. Verwende ein App-Kennwort, es liegt verschlüsselt auf dem PC. Termine werden nur gelesen. Bei iCloud funktionieren die Kalender; Erinnerungen gibt Apple auf diesem Weg nicht frei.


## Finger und Stift

- **Griff am Rand:** Unter **Einstellungen > Bedienung** blendest du einen schmalen Griff am Bildschirmrand ein. Tippen oder Hereinziehen öffnet das Dock an dieser Stelle, entlang des Rands verschiebst du ihn. Er gilt nur für diesen PC und verschwindet bei Vollbildprogrammen.
- **Größer für Finger:** Auf Wunsch wird das Dock größer, sobald du es mit dem Finger bedienst, und mit der Maus wieder normal. Menüs bekommen dann höhere Zeilen.
- **Zeichnen:** Der Stift oben auf einem Notizzettel öffnet eine Zeichenfläche. Der Stift eines Tablets zeichnet mit Druck, sein Radierer löscht Striche. Zeichnungen bleiben auf diesem PC, auch wenn der Text abgeglichen wird.
- **Stifttaste:** Windows kann die Taste am Stiftende ein Programm öffnen lassen (**Windows-Einstellungen > Bluetooth und Geräte > Stift und Windows Ink**). Wähle dort GirAncora, dann öffnet sie das Dock.
- **Wischen vom Rand und Gesten mit drei Fingern** behält Windows für sich. Auf einem Touchpad kannst du einer Drei-Finger-Geste in den Windows-Einstellungen die Tastenkombination des Docks geben.

## Extras

Punkte zeigen, welche Programme laufen. Unter **Einstellungen > Funktionen > Extras** schaltest du bei Bedarf Uhr, Datum, Akku, Netzwerk, Lautstärke, Fenstervorschau und Gamepad ein, unter **Bedienung** die Geste mit gehaltener mittlerer Maustaste. Zahlen am Symbol zeigen offene Fenster und Ungelesenes, wenn das Programm es in den Fenstertitel schreibt. Touch, Stift und Screenreader funktionieren ohne Einstellung.

**Funktionen abschalten:** Unter **Einstellungen > Funktionen** schaltest du ganze Bereiche ab, zum Beispiel Wetter oder Fensterlayouts. Sie verschwinden dann aus Dock, Menüs und Einstellungen, gelöscht wird nichts.

**Formen:** Unter **Einstellungen > Anordnung** wählst du Kreis, Oval, Spirale, Halbkreis oder Cover Flow. Der Halbkreis passt mit seiner geraden Seite an den Bildschirmrand. Im Cover Flow blätterst du mit Mausrad, Pfeiltasten oder durch Ziehen, ein Klick startet sofort; mit gedrückter Umschalttaste verschiebst du ein Symbol.

**Symbolpakete und bewegter Hintergrund:** Unter **Einstellungen > Aussehen** bekommen alle Programme auf Wunsch einheitliche Symbole: Linien, farbig flach, Glas oder Pixel. Symbole, die du selbst gewählt hast, bleiben, wie sie sind. Der Hintergrund kann sich als Farbverlauf, Sterne, Wellen oder Neon-Gitter bewegen. Er steht still im Akkubetrieb, bei Vollbildprogrammen, wenn das Dock verdeckt ist und nach einer Minute ohne Eingabe.

**Symbole im Stil des Systems:** Papierkorb, Notizzettel und alle anderen gezeichneten Symbole passen sich dem Design an, von Windows 1.0 über Mac OS und BeOS bis Neon. Willst du auch die Programme so haben, wähle bei den Symbolen **Passend zum Design**. Dann zeigen Browser, Mail, Tabellen, Ordner und Dateien ein Zeichen für ihre Art, alles andere den Anfangsbuchstaben. Unter **Erweitert** stellst du einen festen Stil ein und speicherst die Symbole als PNG und ICO. Sie sind selbst gezeichnet und enthalten keine Bilder der Hersteller.

**Handbuch:** Rechtsklick auf die Mitte, **Hilfe > Handbuch…**, oder `F1` bei offenem Dock. Es funktioniert ohne Internet und lässt sich durchsuchen. In den Einstellungen öffnet `F1` das passende Kapitel.

## Farben und Erkennbarkeit

135 Designs, darunter Windows 11 Glas, Windows 7 Aero, Windows XP Luna und Royale, Longhorn, Klassiker von Windows 3.1 bis Amiga und eines wie macOS, wählst du unter **Einstellungen > Aussehen**. Hell/Dunkel, Akzentfarbe und Kontrastdesigns kommen aus Windows. Beim Öffnen prüft das Dock die Farben dahinter (nur im Arbeitsspeicher, nichts wird gespeichert) und gibt schlecht lesbaren Texten und Symbolen eine eigene Fläche. Die Transparenz ist von 0 bis 100 % einstellbar.

Dazu kommen Looks von Linux und Unix (GNOME, KDE, COSMIC, CDE, IRIX), weitere Klassiker und Materialien wie Holz, Leder, Papier, Messing, Schallplatte oder Röhrenmonitor. **Fenster und Menüs ziehen mit:** Titelleiste, Knöpfe, Kästchen und Felder sehen dann aus wie zur Zeit des Designs. Willst du sie lieber wie gewohnt, schalte **Fenster und Menüs modern lassen** ein. Alles ist selbst gezeichnet und enthält keine Bilder oder Logos der Hersteller.

Weitere Designs zeigen Orte (Köln, Hamburg, Berlin, München, Frankfurt, London, Paris, New York, Tokio und Sydney bei Nacht, Nordsee, Alpen, Nordlicht), Dinge (Wählscheibe, Kameraobjektiv, Tacho, Dartscheibe, Pizza), Kunst (Mosaik, Comic, Art déco, Bauplan) und Feste von Pride bis Silvester.

**Zeitreise** in der Galerie führt dich mit einem Regler von 1981 bis heute, das Dock zeigt jedes Design sofort. Unter **Einstellungen > Animationen** kommen auf Wunsch ein Startbild, ein weicher Übergang beim Designwechsel und Symbole dazu, die unter dem Mauszeiger wackeln, hüpfen oder sich drehen. Eine Melodie beim Start schaltest du unter **Einstellungen > Aussehen > Stimmung** ein. Ab Werk ist alles davon aus.

In den **Einstellungen** steht die Seite **Übersicht** ganz oben: deine Favoriten, die zuletzt geänderten Einstellungen und alles, was vom Standard abweicht. Ein Rechtsklick auf eine Einstellung merkt sie als Favorit oder setzt sie einzeln zurück. Mit **Am Dock ansehen** vergleichst du vorher und nachher, bevor du auf OK klickst.

In der Galerie gestaltest du mit **Neues Design** ein eigenes: ein vorhandenes als Vorlage nehmen, Farben, Rand, Glanz und die Form der Symbole (Kreis, abgerundet, Quadrat) ändern. Das Dock zeigt jede Änderung sofort. Eigene Designs lassen sich als `.girdesign`-Datei weitergeben; sie enthält nur Name, Zahlen und Farben. Mit **Einreichen** schlägst du ein eigenes Design für [girancora.itm.ovh](https://girancora.itm.ovh/designs) vor; dort erscheint es nach einer Freigabe, und andere können es herunterladen.

Unter **Einstellungen > Aussehen > Stimmung** wechselt das Dock nachts sein Design (nach Sonnenuntergang, zu festen Zeiten oder mit Windows), auf Wunsch samt Hintergrundbild je Monitor. Dort schaltest du auch leise Klänge und den Schmuck für Jahreszeiten und Anlässe wie Karneval, Ostern, Halloween oder Weihnachten ein. Ab Werk ist alles davon aus.

Auf der Seite **Animationen** wählst du, wie das Dock aufgeht (**Spirale**, **Kartenfächer**, **Kamerablende** oder **Passend zum Design**), wie es zugeht, was beim Klick passiert und wie ein Dock zum nächsten wechselt. Sind Animationen in Windows abgeschaltet, bleibt alles ruhig.

An Silvester zählt die Mitte in der letzten Stunde herunter, um Mitternacht gibt es ein kurzes Feuerwerk, nie über einem Film oder Spiel im Vollbild. Abschalten: **Stimmung** > **Jahreszeiten und Anlässe**.

## Sprachen

Deutsch, Englisch, Italienisch, Spanisch, Portugiesisch, Türkisch, Französisch, Niederländisch, Polnisch, Ukrainisch, Dänisch, Schwedisch, Norwegisch und Kölsch. Die letzten sieben sind neu und noch nicht von Muttersprachlern geprüft; Handbuch und Anleitung erscheinen dort auf Englisch, bei Kölsch auf Deutsch. GirAncora folgt der Sprache von Windows; umstellen lässt sie sich unter **Einstellungen > Aussehen**. Für alle anderen Sprachen erscheint Englisch.

## Daten

Einträge und Einstellungen liegen in `%APPDATA%\GirAncora`. Liegt neben der EXE ein Ordner `Data`, bleibt alles dort (portabel). Unter **Daten und Sicherung** legst du den Datenordner zum Beispiel nach OneDrive, damit mehrere PCs ein Dock teilen, exportierst alles in eine Datei und stellst eine der letzten 5 automatischen Sicherungen wieder her.

**Verlauf** im Rechtsklick-Menü der Mitte zeigt die letzten 20 Änderungen mit Bild und Beschreibung. Ein Klick holt einen früheren Stand samt Symbolen zurück. Mehrere Änderungen kurz nacheinander zählen als eine. Der Verlauf bleibt auf diesem PC.

## Internet

Nur mit deiner Zustimmung fragt GirAncora einmal täglich bei GitHub nach einer neuen Version. Es installiert nichts von selbst und sendet keine Nutzungsdaten. Ebenfalls nur mit Zustimmung lädt es einmal täglich die Währungskurse der Europäischen Zentralbank. Für das Wetter geht, nur wenn du es einschaltest, dein auf etwa 1 km gerundeter Ort an MET Norway. Kalender fragt GirAncora nur unter den Adressen ab, die du einträgst.

CalDAV-Server und Nextcloud bekommen Aufgaben, Termine und Zettel nur, wenn du sie einrichtest. Die Server im Dock und Netzfreigaben fragt GirAncora kurz ab, um ihre Erreichbarkeit zu zeigen; das lässt sich je Eintrag und unter **Einstellungen > Funktionen** abschalten.

Schaltest du sie ein, gehen für Unwetterwarnungen dein auf etwa 1 km gerundeter Ort an den Deutschen Wetterdienst und für Schulferien das Bundesland an openholidaysapi.org.

Der Ring **GitHub** fragt nur die Projekte ab, die du einträgst, und nur, wenn du ihn öffnest.

Beim Öffnen fragen **Internet-Tempo** GitHub, **Pollenflug (Deutschland)** und **Regenradar (Deutschland)** den Deutschen Wetterdienst, **Wechselkurse** die Europäische Zentralbank und **Wetter anderer Orte** MET Norway.

Das **Internetradio** lädt den gewählten Sender direkt von dessen Server, die **FRITZ!Box**, **OBS Studio** und die **Meldungen** werden nur unter der Adresse angesprochen, die dort eingetragen ist. Pakete, Wege und Websuchen öffnen nur eine Seite im Browser. Unter **Eigene Verbindungen** siehst du jede Adresse, die GirAncora seit dem Start angesprochen hat.

**Einreichen** eines eigenen Designs schickt nach deinem Klick an girancora.itm.ovh: Name, Farben und Formen des Designs, ein kleines Bild davon und, wenn du ihn einträgst, deinen Namen. Sonst spricht GirAncora diese Webseite nie an.

## Für Firmen

Administratoren können Docks, Einstellungen und Sperren per Gruppenrichtlinie oder Datei vorgeben: [Anleitung für Administratoren](https://github.com/itmkoeln/GirAncora/blob/master/ADMIN.md).

## Fehler melden

Rechtsklick auf die Dockmitte, **Hilfe > Fehler melden…**. Du siehst den Bericht vorher und fügst ihn selbst in das [Formular](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml) ein.

## Bauen

- **Windows (WinForms):** `GirAncora.slnx` in Visual Studio 2026 öffnen (Workload **.NET-Desktopentwicklung**) und F5 drücken. Gebaut wird für .NET 10, ab Visual Studio 18.12 zusätzlich für .NET 11.
- **Linux & macOS (Avalonia UI):** Das Projekt `GirAncora.Desktop` bringt GirAncora mit gemeinsamem Kern (`GirAncora.Core`) auf Linux (X11/Wayland) und macOS (x64/ARM64):
  ```
  dotnet run --project GirAncora.Desktop/GirAncora.Desktop.csproj
  ```

## Neue Version veröffentlichen

Änderungen in `CHANGELOG.md` eintragen, dann ein Tag pushen. GitHub baut die EXE-Dateien, testet sie auf Windows in allen Sprachen und legt sie in [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases) ab. Dafür muss das Secret `RELEASES_TOKEN` gültig sein.

```
git tag v1.24.0
git push origin v1.24.0
```

## Übersetzen

Die Texte stehen in `GirAncora/Texte/Strings*.resx`. Der Bau schlägt fehl, wenn in einer Sprache ein Text fehlt.

## Lizenz

MIT, siehe [LICENSE.txt](LICENSE.txt). Die Hinweise zu enthaltenen Komponenten erzeugt der Bau aus den tatsächlich verwendeten .NET-Paketen; du findest sie im Programm unter **Info und Lizenzen** und bei jedem Release als `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
