# GirAncora

[Deutsch](README.md) · [English](README.en.md) · **Italiano** · [Español](README.es.md) · [Português](README.pt.md) · [Türkçe](README.tr.md) · [Français](README.fr.md)

Avvio rapido circolare dei programmi per Windows 10, 11 e Windows Server dal 2016 al 2025.

**Accesso rapido invece di un menu Start sovraccarico:** i programmi, le cartelle e i link più importanti stanno in un cerchio, a un tasto di distanza. Niente pubblicità, niente suggerimenti, nessun account.

**[Scarica l'ultima versione](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

Il nome unisce *giro* e *ancora*: l'ancora a cui si aggancia un dock, ma anche «gira ancora», cioè continua a girare. L'idea viene da Circle Dock, il codice è completamente nuovo.

## Utilizzo

| Azione | Effetto |
|---|---|
| Ctrl+Alt+Spazio | Apre o chiude il dock |
| Rotellina sul centro, Ctrl+Pag giù/su | Cambia dock, se ce n'è più di uno |
| Rotellina, tasti freccia | Ruota |
| Ctrl+rotellina | Cambia la trasparenza |
| Clic | Avvia un elemento, apre un gruppo o una cartella |
| Clic su un programma in esecuzione | Passa alla sua finestra; più finestre appaiono ad anello |
| Clic centrale | Gruppo: avvia tutto. Programma: nuova finestra |
| Clic al centro di un gruppo, Esc | Torna indietro; Esc chiude il dock al livello principale |
| Ctrl+Maiusc+F o clic al centro, poi digitare | Cerca e avvia qualsiasi app installata; la freccia destra completa |
| Tenere premuto un programma | File recenti ad anello |
| Trascinare un file su un programma | Lo apre lì; su una cartella il dock chiede se copiare o spostare |
| Ctrl+Maiusc+Invio | Avvia come amministratore |
| Tab | Seleziona un'icona con la tastiera |
| Trascinare file, cartelle o link | Aggiunge |
| Trascinare un'icona | Riordina, sposta in un gruppo, sul centro = un livello su |
| Trascinare il centro o un'area libera | Sposta il dock |
| Clic destro | Menu con tutte le funzioni |
| Ctrl+Maiusc+E, Ctrl+Maiusc+Canc | Modifica, rimuove |

Tutti i tasti si possono cambiare in **Impostazioni > Controlli > Scorciatoie**. Il dock si avvia con Windows, appare nell'ultima posizione e resta a scelta in primo piano oppure sullo sfondo, dietro le finestre e davanti al desktop. Si cambia con un clic destro o in **Controlli**.

**Mini dock:** In **Impostazioni** > **Controlli** attivi un piccolo cerchio sul bordo dello schermo. Mostra fino a cinque icone e resta sempre visibile. Un clic al centro apre accanto il dock grande. Trascinalo per spostarlo, anche su un altro bordo o monitor. Con il clic destro scegli le icone.

**Trascinare fuori e rimuovere:** Trascina un file, una cartella o un programma fuori dal cerchio per rilasciarlo altrove, per esempio in un’e-mail o in una cartella. I programmi vengono rilasciati come collegamento, tutto il resto come copia; l’originale resta dov’è. All’interno del cerchio riordini. Durante il trascinamento il centro diventa un cestino: ciò che rilasci lì viene tolto dal dock dopo una domanda.

**Ventaglio:** Con **Mostra finestre, file e attività al passaggio su un programma** nelle impostazioni, accanto a un programma si apre un elenco quando il puntatore vi si ferma: finestre aperte, file usati di recente e attività come “Nuova finestra privata”.

## Cercare, calcolare, convertire

La ricerca trova app e pagine delle impostazioni di Windows. Calcola (`12*7`, `200+10%`) e converte (`5 km in mi`, `20 usd in eur`).

In **Impostazioni > Controlli** puoi attivare altro; di fabbrica è spento:

- **Comandi:** «timer 10 pasta», «sveglia 14:30», «attività latte domani», «non disturbare 1h» o «nota …». Così trovi anche le pagine delle impostazioni.
- **Ricerca web:** «g Colonia» cerca su Google, «d» su DuckDuckGo, «k» sulla mappa OpenStreetMap. Aggiungi le tue sigle in **Avanzate**. Il testo va al browser solo quando apri.
- **Emoji:** «:ridere» mostra i segni adatti, un clic copia.
- **Contatti:** da un file vCard sul PC. Un clic apre posta o telefono.

**Cercare nei file:** Se il testo inizia con `?`, per esempio `?contratto`, dopo app e comandi seguono anche i file che contengono la parola. GirAncora interroga l’indice che Windows tiene già per la propria ricerca; non legge alcun file e non invia nulla a Internet. Si trova solo ciò che Windows indicizza.

## Dock, sequenze e azioni di sistema

Clic destro sul centro: in **Dock** ne crei altri, ad esempio per lavoro e casa. Ognuno può avere una scorciatoia propria o apparire da solo: per ora e giorno, programma attivo, rete, numero di monitor, Desktop remoto, batteria o file presente, anche combinati. In **Aggiungi** trovi anche **Sequenza** (più programmi in ordine, con pause) e **Azioni di sistema** come blocco, volume o schermata.

Un'icona non deve esserci sempre: **clic destro > Mostra solo quando…** la lega a orario, rete, programma, monitor e altro. Ritrovi quelle nascoste con un clic destro sul centro. Una sequenza può partire da sola quando colleghi una certa unità USB (clic destro sull'unità).

**Registrare:** **Aggiungi** > **Registra sequenza** ricorda quali programmi avvii uno dopo l’altro e dove sono le finestre. Alla fine decidi se le pause fanno parte della sequenza. Tasti, file e siti web non vengono registrati.

**Combinare le condizioni:** Per dock, icone e regole scegli “**combinare a mano (e/o)**” e stabilisci per ogni condizione se si unisce con “e” oppure “o”. “E” ha la precedenza: rete Ufficio e da lunedì a venerdì, o tre monitor.

**Regole:** In **Dock** > **Regole** una regola attiva “Non disturbare” finché è soddisfatta, oppure propone una sequenza o un layout. Nulla parte finché non fai clic sull’avviso.

**Profili:** In **Dock > Gestisci profili** crei altri profili, per lavoro e tempo libero o per più persone. Ognuno ha dock, impostazioni, calendari, attività, note, layout e sequenze propri. Uno nuovo parte vuoto o copia tutto. Con le condizioni GirAncora cambia da solo, per esempio nel Wi-Fi dell’ufficio o dopo il lavoro; un clic sull’avviso ti riporta indietro. Al cambio GirAncora si riavvia brevemente e i timer in corso vengono trasferiti.

**Password:** Ogni altro profilo può avere una password. I suoi dati vengono cifrati appena cambi profilo, chiudi GirAncora, blocchi Windows o passano 15 minuti senza attività; poi GirAncora chiede la password o Windows Hello. Finché il profilo è aperto, i file sono sul PC non cifrati. Una password dimenticata non si può reimpostare e i dati sono persi. Il primo profilo resta senza password.

**Tempo di blocco e backup di un profilo protetto:** In **Gestisci profili** scegli dopo quanti minuti di inattività il profilo si blocca. **Backup** lo salva cifrato in un file, **Automaticamente in una cartella** lo fa a ogni blocco. Su un altro PC lo apri con **Apri backup**; nasce sempre un profilo in più, nulla viene sovrascritto. Un backup si apre solo con la password valida quando è stato creato. Gli accessi a calendari e server sono legati all’account Windows e vanno reinseriti sull’altro PC.

**Mini dock:** Puoi rilasciare file direttamente su un’icona del mini dock. Sul centro, dopo un momento si apre il dock grande. I messaggi non letti compaiono anche qui come numero sull’icona.

## Più monitor

In **Impostazioni > Disposizione > Monitor** scegli tra un dock spostabile liberamente, uno su ogni monitor o solo sui monitor scelti. Per ogni monitor scegli il dock: lo stesso ovunque o diversi. Altri dock si creano con un clic destro al centro, in **Dock**.

- Se scolleghi un monitor, il suo dock passa sul monitor principale e torna quando lo ricolleghi.
- **Combinazione:** scrivila o sceglila da sinistra a destra, ad esempio `1/2` per due, `1/2/1` per tre o `1/2/3/4` per quattro monitor. `0` significa nessun dock, `a` automatico secondo le condizioni. GirAncora crea i dock mancanti.
- **Profili:** la distribuzione vale proprio per i monitor collegati. Configurala una volta in ufficio e una a casa, poi GirAncora cambia da solo. Più profili per gli stessi monitor si cambiano nel menu del dock.
- A scelta i programmi si aprono sul monitor del dock e i punti mostrano solo le finestre di quel monitor.
- **Spostare finestre:** clic destro sull'icona oppure ovunque `Ctrl+Alt+Maiusc+M` per il monitor successivo.

Tre mini strumenti sono pensati per più monitor: **Scambia finestre tra i monitor**, **Oscura gli altri monitor** (a mano, a schermo intero o durante Pomodoro) e **Luminosità dei monitor**. La luminosità dei monitor esterni usa DDC/CI, che su alcuni va prima attivato nel menu del monitor.

## Unità

Tre modi, attivabili singolarmente in **Impostazioni > Unità**; di fabbrica sono tutti spenti:

- **Icona “Unità”:** apre un anello con tutte le unità.
- **USB al collegamento:** l’unità compare da sola nel dock scelto e scompare quando la scolleghi.
- **Fissare:** una singola unità nel dock con clic destro.

Un arco attorno all’icona mostra lo spazio occupato e diventa rosso quando ne resta poco. Con il clic destro espelli le unità USB in sicurezza; se un programma lo impedisce, GirAncora lo nomina, per quanto Windows lo riveli. Da lì riconnetti anche le unità di rete disconnesse. Le condivisioni senza lettera come `\\nas\dati` le inserisci tu. Dischi interni, lettori di schede e DVD vuoti, floppy e unità di rete disconnesse sono inizialmente nascosti; puoi cambiarlo per ogni unità. GirAncora controlla solo mentre un dock mostra unità.

## Anelli che si riempiono da soli

Aggiungi queste icone con **Aggiungi > Mini strumenti**.

- **Più usati** mostra ciò che avvii più spesso con GirAncora. Si conta solo finché l’icona è nel dock e solo su questo PC. Gli avvii più vecchi contano sempre meno; con il tasto destro elimini singole voci o tutto.
- **Progetti** mostra le sottocartelle delle tue cartelle dei progetti, prima quelle modificate di recente. Apri un progetto in Esplora file, nel terminale, in VS Code ed editor simili, come soluzione o sulla pagina del suo repository.
- **Segnalibri** mostra i segnalibri di Edge, Chrome, Vivaldi, Brave e Firefox. Si aprono nel browser predefinito. GirAncora li legge soltanto; con il tasto destro scegli quali browser e profili appaiono. I segnalibri appena creati in Firefox a volte appaiono un po’ più tardi.

**Adatto adesso** propone ciò che serve in questo momento. L’anello impara dai tuoi avvii: ora e giorno della settimana, il programma precedente, rete e monitor, il prossimo appuntamento. La disposizione del dock resta com’è. Impara solo finché l’icona è nel dock e solo su questo PC; rete, programma e appuntamento sono salvati soltanto come somma di controllo. Con il clic destro cancelli tutto.

## Layout delle finestre

Disponi le finestre, poi clic destro al centro: **Layout delle finestre > Salva la disposizione attuale**. Apri un layout dallo stesso menu, come icona nel dock, con una scorciatoia propria o dalla ricerca. GirAncora avvia i programmi mancanti e lascia stare le altre finestre.

Con **Applica automaticamente** il layout vale appena sono collegati esattamente questi monitor o si attiva un profilo monitor; in quel caso vengono disposte solo le finestre aperte, a meno che tu non attivi l'avvio. I layout valgono per questo PC e i titoli delle finestre non vengono salvati.

**Contenuti:** in **Gestisci layout** puoi assegnare a ogni finestra una cartella, pagine web, un file o un profilo del terminale. Le cartelle di Esplora file vengono acquisite da sole al salvataggio. Nell'anteprima sposti le finestre con il mouse. Oltre ai monitor, anche un dock o una pianificazione può attivare un layout.


## Server e accesso remoto

Clic destro sul centro: in **Aggiungi > Server** inserisci connessioni Desktop remoto e interfacce web o importi file .rdp; puoi anche trascinarli. Un segno di spunta o una croce sull’icona mostra se il server risponde. Per questo GirAncora apre per un attimo una connessione alla porta ogni 30 secondi, finché il dock è visibile e qualcuno usa il PC. Si disattiva per ogni voce nel menu contestuale. Una sessione già aperta passa in primo piano. GirAncora non salva password.

La **vista server** (clic destro sul centro > Aggiungi > Mini strumenti) mostra tutti i server in una finestra: tempo di risposta, ultima interruzione con durata e cronologia delle ultime 24 ore, ordinati per sede o cliente e con nota. I periodi non controllati restano visibili come vuoti; con **Controlla di continuo** non ce ne sono finché il PC è acceso. Un gruppo si può connettere in una volta e la cronologia si salva come CSV. Le note sono salvate senza cifratura nelle impostazioni: niente password.

## Condividere i dock e aggiornare

**Condividere:** clic destro al centro, **Dock > Condividi questo dock**. Il file `.girdock` contiene voci e icone, ma non tasti, condizioni e nomi utente nei percorsi delle voci; i file di collegamento inclusi restano invariati. Per aggiungerlo: **Aggiungi dock da file** oppure trascina il file sul dock. Prima GirAncora mostra cosa avvia ogni voce.

**Aggiornamento con un clic:** se c'è una nuova versione, il menu del dock la mostra in alto. Dopo il tuo clic GirAncora la scarica da GitHub, confronta il checksum SHA-256 con quello della release e si riavvia.


## Posizione delle finestre

Ogni programma può aprirsi in una posizione fissa: metà, quarto, terzo o misure personalizzate sul monitor scelto. Si imposta nelle proprietà della voce (clic destro), oppure disponi la finestra e scegli **Ricorda la posizione attuale della finestra**. Una **sequenza** ripristina così tutto il tuo spazio di lavoro con un clic.

**Mettere da parte:** `Ctrl+Alt+Maiusc+B` toglie la finestra attiva dallo schermo e dalla barra delle applicazioni. Nell’anello **Messe da parte** (in **Mini strumenti**) la riprendi con un clic, come anche con un clic sul programma nel dock. Quando chiudi GirAncora, tutte le finestre tornano da sole.

**Immagine nell’immagine:** `Ctrl+Alt+Maiusc+P` mostra la finestra attiva come piccola immagine dal vivo che resta in primo piano; anche più di una insieme. Un clic porta la finestra vera. Trascinando la sposti, con l’angolo in basso a destra o la rotella cambi la dimensione, con `Ctrl` e la rotella l’opacità. Con il clic destro scegli un ritaglio; il tasto centrale la chiude. Una finestra ridotta a icona non dà immagini nuove, ma può essere coperta.

## Mini strumenti

In **Aggiungi > Mini strumenti** trovi timer e sveglia, note adesive, un contagocce (clic copia `#RRGGBB`, con Maiusc `rgb()`) e un righello per lo schermo (Spazio lo ruota). I timer restano su questo PC. Durante la riproduzione di musica o video, il centro mostra titolo e pulsanti.

Per lavorare ci sono inoltre:

- **Carico del sistema**: processore, memoria, rete e grafica come quattro archi; un clic mostra i cinque programmi che consumano di più.
- **Livelli batteria** di dispositivi Bluetooth, controller Xbox e PC, se Windows li conosce.
- **Orologio mondiale** con giorno e notte.
- **Non disturbare**: gli avvisi di GirAncora aspettano e arrivano insieme dopo; se vuoi secondo orario, durante gli appuntamenti o insieme a Windows.
- **Pomodoro** e un promemoria pausa.

Tempi e regole si impostano in **Impostazioni > Calma e pause**.

Per i file ci sono il **Vassoio** (trascinaci file e cartelle e poi spostali altrove; restano dove sono), **Download** (prima i più recenti) e **Stampante** (trascinaci i file da stampare). Clic destro su un'unità o cartella > **Cosa occupa spazio?** mostra le cartelle e i file più grandi senza eliminare nulla.

**Audio, testo e finestre:** **Volume per programma** ha un cursore per ogni programma e cambia il dispositivo di uscita. **Leggi testo dallo schermo** riconosce il testo in un rettangolo e lo copia; lo fa Windows sul tuo PC. **Rendi trasparenti le finestre** regola ogni finestra aperta e la ripristina all’uscita. **Desktop virtuali** mostra i desktop come anello; con la condizione **Desktop virtuale** ognuno ha il suo dock.

**Tecnica:** Anelli per ciò che di solito richiede una finestra. **GitHub** mostra build, ultima versione e segnalazioni aperte dei tuoi progetti; per quelli privati salvi un tuo token di sola lettura. **Servizi di Windows** avvia e arresta i servizi scelti. **Info di rete** copia indirizzo, router o DNS con un clic, **Porte occupate** mostra quale programma è in ascolto. In più **WSL**, **Docker** e lo **Stato Git** delle cartelle dei progetti.

**Strumenti:** **Generatore di password** (copia e svuota gli appunti dopo 30 secondi), **Codice QR** per link e Wi-Fi ospiti, **Cronometro** con giri, **Tè e cucina** con tempi pronti, **Spegni dopo un tempo**, **Terminale rapido** accanto al dock, **Lente** (`+` e `-` cambiano il livello, `Esc` chiude), **Tavolozza** con contrasto e CSS, **Convertitore** per unità, date e prefissi, **Conta parole e caratteri**, **Calcolatore di rete** e **Foglietto** con le scorciatoie per programma. Tutto funziona senza Internet.

**Giornata e quotidiano:** Il **riepilogo del giorno** mostra meteo, impegni e attività, se vuoi al primo accesso. **Anello del giorno** e **riepilogo della settimana** mostrano cosa è stato e cosa arriva. **Abitudini** conta i giorni di fila; **fine lavoro** e **bere** ti avvisano. **Scadenze e ricevute** conserva contratti e garanzie con la ricevuta, **pacchi** apre il tracciamento. In più **schede di studio**, **bilancio di casa**, **tempo di studio**, **lista della spesa**, **calendario dell’Avvento** e **cura della batteria**. I dati restano sul tuo PC; solo la lista della spesa segue le tue attività.

**Presentare e comandi:** La **modalità presentazione** nasconde impegni, attività, note e avvisi. Con essa vanno **Mostra tasti** (solo combinazioni, mai testo digitato), **Disegna sullo schermo**, **Riflettore**, **Evidenzia il puntatore** e **Grande conto alla rovescia**. L’anello **Interruttori** cambia modalità scura, tieni sveglio e altro, **Caratteri speciali** copia con un clic e il **Pulsante di emergenza** toglie tutto e blocca il PC.

**Modalità ospite e gruppi bloccati:** Clic destro su un’icona, **Mostra in modalità ospite**; in quella modalità si vedono solo queste. Un gruppo con **Blocca gruppo** si apre solo dopo Windows Hello o la password di Windows. Entrambi tengono lontani i curiosi, ma non cifrano nulla.

**Comandi più comodi:** In **Impostazioni > Controlli**, **Avanzate**, avvii le icone trascinando con il tasto destro dal centro o sostando sopra, e blocchi il dock contro spostamenti accidentali.

**Altri anelli:** **Programmi aperti**, **Browser e profili**, **Chiusi di recente**, **File Office recenti**, **Modelli di file**, **Bozza e-mail** e **Invia scorciatoie**. Tutti leggono solo sul tuo PC.

**Di più per icona:** Clic destro, **Altre proprietà**: una seconda destinazione per Ctrl+clic e clic centrale, un piccolo segno, browser e profilo per i link, un altro utente per i programmi, un colore per i gruppi. **Apri come elenco** mostra gruppi e cartelle come menu. **Separatore** divide il dock in sezioni.

**Dock e forme pronti:** In **Aggiungi**, **Nuovo dock da modello** crea un dock per ufficio, amministrazione, sviluppo, scuola o presentazioni. Oltre a cerchio e ovale ci sono **Alveare**, **Quadrato**, **Quarto di cerchio** e **Barra**. Il centro può mostrare la tua immagine o la prossima attività, e decidi tu cosa fanno lì clic e rotellina.

**Altri indicatori:** **Velocità Internet** misura la tua connessione, **Tempo di utilizzo** conta con cosa lavori una volta attivato, **Sole e luna** mostra fase lunare e durata del giorno. **Pollini (Germania)** e **Radar pioggia (Germania)** vengono dal servizio meteo tedesco, **Tassi di cambio** dalla Banca centrale europea, **Meteo di altri luoghi** da MET Norway. Ognuno va in rete solo quando lo apri.

**Media:** **Giochi** elenca i giochi installati di Steam, Epic e GOG. **Radio Internet** riproduce le stazioni di cui inserisci l’indirizzo, **Timer sonno** ferma la musica dopo un po’, **Memo vocale** registra con un clic. **OBS Studio** cambia scena e avvia registrazione e diretta. Come sfondo animato ci sono **Musica a tempo** e **Copertina**.

**Di più con le note:** Il segno di spunta in alto trasforma la nota in **Lista di controllo**; un clic su una casella la spunta. Nel menu **⋯** inserisci un’immagine (anche con `Ctrl+V`) o leghi la nota a un programma. Anche la ricerca del dock trova le note.

**Sicurezza e panoramica:** **Fotocamera e microfono** mostra chi ascolta o guarda in questo momento e disattiva il microfono. **Controllo di sicurezza** riassume ciò che Windows riferisce su antivirus, firewall, aggiornamenti e cifratura. **Connessioni proprie** elenca ogni server web contattato da GirAncora. **Utilizzo** mostra gli avvii più frequenti; **Copia il dock come immagine** e **Stampa il dock** condividono il dock.

**Icone proprie e movimento:** Clic destro, **Crea icona** trasforma segno, emoji, colori e forma in un’icona. Nella pagina animazioni fai oscillare il dock quando lo sposti o girare le icone a riposo. I tuoi suoni vanno come WAV in una cartella. Se GirAncora si arresta due volte, propone di ripristinare solo l’aspetto; a mano con il parametro `--safe`.

**Casa, lavoro, in viaggio:** **FRITZ!Box** mostra connessione, indirizzo e velocità della linea. **Assistenza** copia una scheda del PC, riconnette le unità di rete, aggiorna i criteri e dice quando scade la password di dominio. **Avvisi** legge un file di testo dell’IT e segnala le novità. **Reti Wi-Fi note** cambia Wi-Fi, **Percorsi con traffico** apre il percorso con il traffico, **Risoluzione e frequenza** cambia modalità e torna indietro dopo 15 secondi senza conferma.

Nell’anello **Interruttori** ci sono **Modalità viaggio (risparmia energia)**, **Risparmia sotto il 20 %**, **Vista salotto (grande)** e **Segnala offline**. Per i server il clic destro offre una pausa di manutenzione e la **Visualizzazione**.

**Avvisi, riunioni, finestre:** **Cronologia avvisi** raccoglie ciò che GirAncora ha segnalato; se vuoi, gli avvisi appaiono nello stile del dock. **Riunione** mostra il prossimo impegno, crea una nota, dispone le finestre cinque minuti prima e nasconde le cose private nelle riunioni online. **Disponi finestre** sposta le finestre su metà e terzi, le dispone tutte e ripristina la disposizione precedente.

**Trascina file sull’icona:** **Copia percorso**, **Checksum** (SHA-256 con confronto), **Invia per e-mail** e **Unisci e dividi PDF**. I PDF restano sul tuo PC.

**Comandi e collegamenti:** `GirAncora.exe --show`, `--hide`, `--timer 5 Text`, `--search Text`, `--settings`, `--open Name`, `--layout Name` controllano il dock in esecuzione. Con **Accetta collegamenti girancora://** in Impostazioni > Controlli (Avanzate) funziona anche come collegamento, ad esempio `girancora://timer?minutes=5&text=Tee`, `girancora://open?name=Editor`; prima che un collegamento avvii qualcosa ti viene chiesto.

**Le attività** hanno passaggi, nota e priorità (anche via CalDAV), le liste un colore.

**Estensioni**: altri programmi mettono piccoli file JSON nella cartella `Extensions` della cartella dati e l’anello li mostra: `{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀","open":"https://…"}]}`. Non viene eseguito codice estraneo; programmi e file si aprono solo dopo conferma.

**Autotest** (Aiuto) controlla cartella dati, backup, destinazioni e scorciatoie e, se vuoi, scrive un registro per 24 ore. **Importa programmi** (Aggiungi) copia i collegamenti da barra applicazioni, menu Start, desktop o cartella.

**Vassoio su tutti i PC:** Se attivi **Vassoio su tutti i PC** nelle impostazioni in **Funzioni**, i file messi nel vassoio vengono copiati in una cartella sincronizzata da Nextcloud, OneDrive o un’unità di rete. Scegli la stessa cartella su ogni PC; con una cartella dati propria GirAncora usa la sottocartella `Ablage`. Le copie spariscono dopo i giorni impostati, sette all’inizio. Ogni volta possono essere al massimo 500 MB. L’eliminazione riguarda la copia su tutti i PC, mai l’originale.

**Registrazione schermo** (elemento **Multimedia**): registra un’area selezionata, un monitor o una finestra, come video (MP4) o come GIF fino a 60 secondi. **Registra l’audio del PC** aggiunge ciò che esce dagli altoparlanti; il microfono non viene mai registrato. Se sposti la finestra, la registrazione la segue. Un clic su **Fatto** o di nuovo sull’icona la termina. Da Windows 10 versione 2004 barra e cornice non si vedono nel video. Tutto viene elaborato su questo PC con gli strumenti di Windows; su Windows Server e nelle edizioni N serve **Media Foundation**, la GIF funziona anche senza.

**Cosa sa fare GirAncora?** si trova nel menu sotto **Aiuto** e nella ricerca: tutte le funzioni per tema, ognuna con immagine, **Prova** e **Nel dock**.

**Menu contestuali personali**: in **Impostazioni** > **Controlli**, o con un clic destro su una voce del menu, decidi cosa sta in alto e cosa finisce in **Altro**.

**Cattura schermo** (Ctrl+Alt+Maiusc+S) cattura un’area, una finestra, un monitor o, con **Finestra lunga con scorrimento**, anche contenuti lunghi, se vuoi con ritardo. L’immagine è subito negli appunti. La piccola anteprima porta alla modifica: **Freccia**, **Cornice**, **Evidenziatore**, **Testo**, **Numero**, **Pixel**, **Annerisci** e **Ritaglia**. **Fissa** tiene l’immagine in primo piano in una piccola finestra. Tutto resta sul tuo PC.

**Codice QR dallo schermo**: trascina un’area e compare il contenuto. I link si aprono solo dopo il tuo clic.

**Rilevamento ore**: un clic sull’icona mostra i tuoi progetti nell’anello, un clic su un progetto avvia il tempo, un altro lo ferma. Il tempo in corso è al centro, senza il nome del cliente. Dopo una pausa GirAncora chiede se conta. In **Riepilogo** aggiungi ore, vedi giorno, settimana e mese e ne fai un foglio ore in PDF, se vuoi con logo, importi e campi per le firme. Nulla viene mai registrato da solo. Tutto resta su questo PC; per più PC scegli una cartella comune.

**Scansiona** acquisisce pagine dallo scanner, anche più d’una dall’alimentatore, le raddrizza, taglia i bordi scuri e salva un PDF con testo ricercabile nella tua cartella. **Compila PDF** mette testo, spunte, croci e la tua firma su un PDF e lo salva come nuovo file; non è una firma digitale. **Processi di stampa** mostra le code di tutte le stampanti e annulla i processi bloccati. **Stampa il dock** trasforma i tuoi dock in un poster con icone e scorciatoie. Tutto resta sul tuo PC.

**Stato dei dischi** mostra con un semaforo come stanno i tuoi dischi: temperatura, ore di funzionamento, usura, punti difettosi e cronologia, più gli autotest. I dischi rispondono solo agli amministratori, quindi Windows chiede conferma. Se vuoi, un’attività di Windows controlla ogni giorno e GirAncora avvisa se un disco peggiora. I valori li legge lo smartctl incluso (smartmontools, GPLv2). **DNS e ping** interroga le voci DNS da un server a scelta e mostra quanto velocemente risponde un computer.

**Notizie** conta sull’icona le novità dei tuoi feed RSS; un clic mostra l’elenco. **Livello dell’acqua** mostra sull’icona l’idrometro che scegli sulle vie navigabili tedesche, per esempio Colonia sul Reno. **Allerte ufficiali (Germania)** segnala i pericoli nel tuo luogo in Germania, gli stessi avvisi dell’app NINA; il tuo PC calcola da solo quali ti riguardano, il luogo non lo lascia mai. Le pagine web possono aprirsi in una finestra propria: clic destro sul link, altre proprietà.

**Orologio per presentazioni** mostra in piccolo il tempo rimasto mentre presenti e diventa giallo e rosso; condividendo lo schermo lo vedi solo tu. **Orologio grande** riempie un monitor con ora, data e prossimo appuntamento. **Prova altoparlanti e fotocamera** suona a sinistra e a destra e mostra l’immagine della fotocamera. **Riposa gli occhi** offre una luce notturna regolabile e, se vuoi, ricorda una pausa per gli occhi ogni 20 minuti. **Pulisci tastiera e mouse** rende nero lo schermo e blocca l’input da 30 secondi a due minuti.

Per la pausa: **Serpente nel cerchio**, **Campo minato**, **Trova le coppie** con le icone del tuo dock e **Solitario**. **Dadi** lancia fino a sei dadi da 4 a 100 facce, **Ruota della fortuna** decide tra le tue proposte, tutte con la stessa probabilità. I record restano sul tuo PC. Le aziende possono disattivare l’area con un criterio.

## Meteo e calendario

Aggiungi entrambi in **Aggiungi > Mini strumenti** e configurali in **Impostazioni > Meteo, calendario**. Il meteo arriva da [MET Norway](https://api.met.no) per tutto il mondo. GirAncora legge gli eventi da link iCal (Google, Outlook.com, Nextcloud e altri) e da Outlook classico mentre è in esecuzione. Se vuoi, ti avvisa prima e propone di partecipare con Teams, Zoom, Meet e Webex. I titoli compaiono solo sotto il mouse.

In **Impostazioni > Meteo, calendario > Promemoria** puoi aggiungere: **avvisi ufficiali di maltempo** del servizio meteo tedesco (solo Germania, livello regolabile), **festività** dei 16 Länder, **vacanze scolastiche** e **compleanni**, anche da un file .vcf. Un **conto alla rovescia** dai mini strumenti conta i giorni fino a una data. GirAncora avvisa anche quando Windows vuole riavviarsi per gli aggiornamenti o l'unità di backup non è collegata da molto (clic destro sull'unità).

**Calendario mensile** mostra tutto il mese con numeri di settimana, festività, appuntamenti e ferie; la freccia lo riduce a una settimana. **Ferie** conta i giorni rimasti con residuo e mezze giornate, suggerisce i ponti, stampa una panoramica annuale e scrive il testo di assenza in quattordici lingue, da copiare. **Orario comune** mostra su più fusi orari quando va bene a tutti. Con un clic destro su una sequenza, **Suggerisci a un’ora** la propone a un’ora fissa; parte solo quando fai clic.

## Note adesive

Il pulsante in alto a destra della nota stabilisce dove si trova:

- **Solo su questo PC**
- **Su tutti i PC:** nella cartella dati. La nota appare su ogni PC che usa la stessa cartella dati.
- **In Nextcloud:** nell'app Note, categoria «GirAncora». Le note di questa categoria appaiono sul PC e sul telefono, le altre non vengono toccate. Usa una password per app: viene salvata cifrata sul PC.

Puoi continuare a scrivere senza rete. Se una nota è stata modificata contemporaneamente altrove, la tua versione resta come nota separata.


## Attività

Aggiungi il simbolo **Attività** in **Aggiungi > Mini strumenti**. Mostra quante scadono oggi e apre quelle aperte come anello: un clic le segna come fatte.

- **Inserire:** nella ricerca del dock con `+ Dentista domani 14:00`, nella finestra delle attività o ovunque con `Ctrl+Alt+Maiusc+T`.
- **Scadenze:** con o senza ora, anche ripetute. GirAncora avvisa all'ora indicata, altrimenti alle 9.
- **Elenchi:** ognuno sta solo su questo PC, nella cartella dati per tutti i tuoi PC oppure su un server CalDAV come Nextcloud o Synology.

**Collegare CalDAV:** i calendari nelle **Impostazioni > Meteo, calendario**, gli elenchi nella finestra delle attività in **Elenchi**. Usa una password per app: viene salvata cifrata sul PC. Gli eventi vengono solo letti. Con iCloud funzionano i calendari; Apple non rende disponibili i Promemoria in questo modo.


## Tocco e penna

- **Maniglia al bordo:** In **Impostazioni > Controlli** puoi mostrare una maniglia sottile al bordo dello schermo. Toccandola o tirandola verso l’interno, il dock si apre lì; lungo il bordo la sposti. Vale solo per questo PC e sparisce con i programmi a schermo intero.
- **Più grande per le dita:** Se vuoi, il dock si ingrandisce appena lo usi con il dito e torna normale con il mouse. I menu hanno allora righe più alte.
- **Disegnare:** La matita in alto su una nota apre un’area di disegno. La penna di un tablet disegna con la pressione e la sua gomma cancella i tratti. I disegni restano su questo PC, anche se il testo viene sincronizzato.
- **Pulsante della penna:** Windows può aprire un programma con il pulsante all’estremità della penna (**Impostazioni di Windows > Bluetooth e dispositivi > Penna e Windows Ink**). Scegli lì GirAncora e aprirà il dock.
- **Lo scorrimento dal bordo e i gesti con tre dita** sono riservati a Windows. Su un touchpad puoi assegnare la scorciatoia del dock a un gesto con tre dita nelle impostazioni di Windows.

## Extra

I punti mostrano quali programmi sono in esecuzione. In **Impostazioni > Funzioni > Extra** puoi attivare ora, data, batteria, rete, volume, anteprime delle finestre e gamepad, in **Controlli** il gesto con il tasto centrale premuto. I numeri sull'icona mostrano le finestre aperte e i messaggi non letti, se il programma li indica nel titolo della finestra. Tocco, penna e lettori di schermo funzionano senza configurazione.

**Disattivare funzioni:** in **Impostazioni > Funzioni** spegni intere aree, ad esempio il meteo o i layout delle finestre. Scompaiono da dock, menu e impostazioni; non viene eliminato nulla.

**Forme:** In **Impostazioni > Disposizione** scegli cerchio, ovale, spirale, semicerchio o Cover Flow. Il lato dritto del semicerchio si adatta al bordo dello schermo. In Cover Flow sfogli con la rotellina, le frecce o trascinando, e un clic avvia subito; tenendo premuto Maiusc sposti un’icona.

**Pacchetti di icone e sfondo animato:** In **Impostazioni > Aspetto** tutti i programmi possono avere icone uniformi: linee, colorate e piatte, vetro o pixel. Le icone che hai scelto tu restano come sono. Lo sfondo può muoversi come sfumatura, stelle, onde o griglia al neon. Si ferma con la batteria, con i programmi a schermo intero, quando il dock è coperto e dopo un minuto senza attività.

**Icone nello stile del sistema:** Il cestino, le note e tutte le altre icone disegnate seguono il design, da Windows 1.0 e Mac OS fino a BeOS e neon. Se vuoi lo stesso per i programmi, scegli **Come il design** per le icone. Browser, posta, fogli di calcolo, cartelle e file mostrano allora un segno del loro tipo, tutto il resto l’iniziale. In **Avanzate** puoi fissare uno stile e salvare le icone come PNG e ICO. Sono disegnate da zero e non contengono immagini dei produttori.

**Manuale:** Clic destro sul centro, **Aiuto > Manuale…**, oppure `F1` con il dock aperto. Funziona senza internet e si può cercare al suo interno. Nelle impostazioni, `F1` apre il capitolo giusto.

## Colori e leggibilità

In **Impostazioni > Aspetto** scegli uno dei 135 design, tra cui vetro Windows 11, Windows 7 Aero, Windows XP Luna e Royale, Longhorn, classici da Windows 3.1 ad Amiga e uno come macOS. Tema chiaro/scuro, colore principale e temi a contrasto provengono da Windows. All'apertura il dock controlla i colori sullo sfondo (solo in memoria, nulla viene salvato) e aggiunge una base ai testi e alle icone poco visibili. La trasparenza è regolabile da 0 a 100%.

Ci sono anche stili di Linux e Unix (GNOME, KDE, COSMIC, CDE, IRIX), altri classici e materiali come legno, pelle, carta, ottone, disco in vinile o monitor a tubo. **Finestre e menu si adeguano:** barra del titolo, pulsanti, caselle e campi appaiono come ai tempi del design. Per lasciarli come sempre, attiva **Lascia moderne finestre e menu**. Tutto è disegnato da zero, senza immagini o loghi dei produttori.

Altri design mostrano luoghi (Colonia, Amburgo, Berlino, Monaco, Francoforte, Londra, Parigi, New York, Tokyo e Sydney di notte, il Mare del Nord, le Alpi, l’aurora boreale), oggetti (disco combinatore, obiettivo, tachimetro, bersaglio, pizza), arte (mosaico, fumetto, art déco, progetto) e feste, dal Pride a Capodanno.

**Viaggio nel tempo**, nella galleria, ti porta dal 1981 a oggi con un cursore; il dock mostra subito ogni design. In **Impostazioni > Animazioni** puoi aggiungere un’immagine di avvio, una dissolvenza al cambio di design e icone che oscillano, saltellano o girano sotto il puntatore. La melodia di avvio è in **Impostazioni > Aspetto > Atmosfera**. Di fabbrica è tutto disattivato.

Nelle **Impostazioni** la pagina **Panoramica** sta in cima: i preferiti, le impostazioni cambiate per ultime e tutto ciò che è diverso dal predefinito. Con il clic destro aggiungi un’impostazione ai preferiti o ripristini solo quella. Con **Anteprima sul dock** confronti prima e dopo, prima di premere OK.

Nella galleria, con **Nuovo design** crei il tuo: prendi un design esistente come modello e cambia colori, bordo, riflesso e forma delle icone (cerchio, arrotondata, quadrata). Il dock mostra subito ogni modifica. I design personali si condividono come file `.girdesign`, che contiene solo nome, numeri e colori. Con **Proponi** proponi il tuo design per [girancora.itm.ovh](https://girancora.itm.ovh/en/designs); compare lì dopo l’approvazione e altri possono scaricarlo.

In **Impostazioni > Aspetto > Atmosfera** il dock cambia design di notte (dopo il tramonto, a orari fissi o insieme a Windows) e, se vuoi, anche lo sfondo di ogni monitor. Lì attivi anche suoni discreti e decorazioni per stagioni e ricorrenze come Carnevale, Pasqua, Halloween o Natale. Di norma è tutto disattivato.

Nella pagina **Animazioni** scegli come si apre il dock (**Spirale**, **Ventaglio di carte**, **Diaframma** o **In base al design**), come si chiude, cosa succede al clic e come si passa da un dock all’altro. Se le animazioni sono disattivate in Windows, tutto resta fermo.

A San Silvestro il centro conta alla rovescia nell’ultima ora e a mezzanotte c’è un breve fuoco d’artificio, mai sopra un film o un gioco a schermo intero. Per disattivarlo: **Atmosfera** > **Stagioni e ricorrenze**.

## Lingue

Tedesco, inglese, italiano, spagnolo, portoghese, turco, francese, olandese, polacco, ucraino, danese, svedese, norvegese e kölsch. Le ultime sette sono nuove e non ancora riviste da madrelingua; lì il manuale è in inglese, per il kölsch in tedesco. GirAncora segue la lingua di Windows; puoi cambiarla in **Impostazioni > Aspetto**. Per tutte le altre lingue viene usato l'inglese.

## Dati

Voci e impostazioni si trovano in `%APPDATA%\GirAncora`. Se accanto all'EXE c'è una cartella `Data`, tutto resta lì (versione portatile). In **Dati e backup** puoi spostare la cartella dei dati, ad esempio in OneDrive per condividere il dock tra più PC, esportare tutto in un file e ripristinare uno degli ultimi 5 backup automatici.

**Cronologia** nel menu contestuale del centro mostra le ultime 20 modifiche con immagine e descrizione. Un clic ripristina uno stato precedente con le sue icone. Più modifiche ravvicinate contano come una. La cronologia resta su questo PC.

## Internet

Solo con il tuo consenso GirAncora chiede a GitHub una volta al giorno se c'è una nuova versione. Non installa nulla da solo e non invia dati di utilizzo. Sempre solo con il tuo consenso, scarica una volta al giorno i cambi della Banca centrale europea. Per il meteo, solo se lo attivi, la tua località arrotondata a circa 1 km viene inviata a MET Norway. I calendari vengono richiesti solo agli indirizzi che inserisci.

I server CalDAV e Nextcloud ricevono attività, appuntamenti e note solo se li configuri. GirAncora contatta brevemente i server nel dock e le condivisioni di rete per mostrare se sono raggiungibili; si disattiva per ogni voce e in **Impostazioni > Funzioni**.

Se li attivi, gli avvisi di maltempo inviano la tua località arrotondata a circa 1 km al servizio meteo tedesco e le vacanze scolastiche inviano il Land a openholidaysapi.org.

L’anello **GitHub** interroga solo i progetti che indichi e solo quando lo apri.

All’apertura **Velocità Internet** contatta GitHub, **Pollini (Germania)** e **Radar pioggia (Germania)** il servizio meteo tedesco, **Tassi di cambio** la Banca centrale europea e **Meteo di altri luoghi** MET Norway.

La **radio Internet** carica la stazione scelta direttamente dal suo server; **FRITZ!Box**, **OBS Studio** e le **comunicazioni** vengono contattati solo all’indirizzo indicato. Pacchi, percorsi e ricerche web aprono solo una pagina nel browser. Le connessioni proprie mostrano ogni indirizzo contattato da GirAncora dall’avvio.

**Proporre** un design personale invia, dopo il tuo clic, a girancora.itm.ovh: nome, colori e forme del design, una piccola immagine e, se lo inserisci, il tuo nome. Altrimenti GirAncora non contatta mai questo sito.

## Per le aziende

Gli amministratori possono definire dock, impostazioni e blocchi tramite Criteri di gruppo o un file: [guida per amministratori, in inglese](https://github.com/itmkoeln/GirAncora/blob/master/ADMIN.en.md).

## Segnalare un problema

Clic destro sul centro del dock, **Aiuto > Segnala un problema…**. Vedi prima il contenuto e lo incolli tu nel [modulo](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml).

## Compilazione

Apri `GirAncora.slnx` in Visual Studio 2026 (carico di lavoro **Sviluppo per desktop .NET**) e premi F5. Il progetto viene compilato per .NET 10 e, da Visual Studio 18.12, anche per .NET 11.

## Pubblicare una nuova versione

Inserisci le modifiche in `CHANGELOG.md`, poi invia un tag. GitHub compila i file EXE, li prova su Windows in tutte le lingue e li pubblica in [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases). Serve un secret `RELEASES_TOKEN` valido.

```
git tag v1.24.0
git push origin v1.24.0
```

## Traduzioni

I testi si trovano in `GirAncora/Texte/Strings*.resx`. La compilazione su GitHub fallisce se in una lingua manca un testo.

## Licenza

MIT, vedi [LICENSE.txt](LICENSE.txt). Gli avvisi sui componenti inclusi vengono generati dai pacchetti .NET effettivamente usati; li trovi nel programma in **Informazioni e licenze** e in ogni release come `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
