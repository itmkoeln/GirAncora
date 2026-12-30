# GirAncora

[Deutsch](README.md) · [English](README.en.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [Türkçe](README.tr.md) · **Français**

Lanceur d’applications circulaire pour Windows 10, 11 et Windows Server 2016 à 2025.

**Un accès rapide au lieu d’un menu Démarrer encombré :** vos programmes, dossiers et liens les plus importants forment un cercle, à une touche de distance. Sans publicité, sans suggestions, sans compte.

**[Télécharger la dernière version](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

Le nom associe les mots italiens *giro* (cercle) et *ancora* (ancre) ; « gira ancora » signifie « tourne encore ». L’idée vient de Circle Dock, le code est entièrement nouveau.

## Utilisation

| Action | Effet |
|---|---|
| Ctrl+Alt+Espace | Ouvrir ou fermer le dock |
| Molette au-dessus du centre, Ctrl+Page suivante/précédente | Changer de dock s’il y en a plusieurs |
| Molette, touches fléchées | Tourner |
| Ctrl+molette | Changer la transparence |
| Clic | Lancer un élément, ouvrir un groupe ou un dossier |
| Clic sur un programme ouvert | Basculer vers sa fenêtre ; plusieurs fenêtres apparaissent en anneau |
| Clic central | Groupe : lancer tout son contenu. Programme : nouvelle fenêtre |
| Clic au centre d’un groupe, Échap | Retour ; Échap ferme le dock au niveau supérieur |
| Ctrl+Maj+F ou clic au centre, puis taper | Rechercher et lancer toute application installée ; la flèche droite complète |
| Appui long sur un programme | Fichiers récents en anneau |
| Glisser un fichier sur un programme | L’y ouvrir ; sur un dossier, le dock demande s’il faut copier ou déplacer |
| Ctrl+Maj+Entrée | Lancer en tant qu’administrateur |
| Tab | Sélectionner une icône au clavier |
| Glisser des fichiers, dossiers ou liens | Ajouter |
| Glisser une icône | Réordonner, déposer dans un groupe, déposer au centre = un niveau plus haut |
| Glisser le centre ou une zone libre | Déplacer le dock |
| Clic droit | Menu avec toutes les fonctions |
| Ctrl+Maj+E, Ctrl+Maj+Suppr | Modifier, retirer |

Toutes les touches se modifient sous **Paramètres > Utilisation > Raccourcis**. Le dock démarre avec Windows, apparaît à sa dernière position et reste soit devant toutes les fenêtres, soit à l’arrière-plan, derrière les fenêtres et devant le bureau. Changez par clic droit ou sous **Utilisation**.

**Mini dock :** Sous **Paramètres** > **Utilisation**, activez un petit cercle au bord de l’écran. Il montre jusqu’à cinq icônes et reste toujours visible. Un clic en son centre ouvre le grand dock à côté. Faites-le glisser pour le déplacer, aussi vers un autre bord ou écran. Le clic droit permet de choisir les icônes.

**Glisser dehors et retirer :** Glissez un fichier, un dossier ou un programme hors du cercle pour le déposer ailleurs, par exemple dans un e-mail ou un dossier. Les programmes sont déposés sous forme de raccourci, tout le reste sous forme de copie ; l’original reste en place. À l’intérieur du cercle, vous réorganisez. Pendant le glissement, le centre devient une corbeille : ce que vous y lâchez est retiré du dock après confirmation.

**Éventail :** Avec **Afficher fenêtres, fichiers et tâches au survol d’un programme** dans les réglages, une liste s’ouvre à côté d’un programme dès que le pointeur s’y arrête : fenêtres ouvertes, fichiers récents et tâches comme « Nouvelle fenêtre privée ».

## Rechercher, calculer, convertir

La recherche trouve les applications et les pages des paramètres de Windows. Elle calcule (`12*7`, `200+10%`) et convertit (`5 km in mi`, `20 usd in eur`).

Sous **Paramètres > Utilisation**, vous pouvez activer davantage ; tout est désactivé d’origine :

- **Commandes :** « minuteur 10 pâtes », « réveil 14:30 », « tâche lait demain », « ne pas déranger 1h » ou « note … ». Les pages des paramètres se trouvent aussi ainsi.
- **Recherche web :** « g Cologne » cherche sur Google, « d » sur DuckDuckGo, « k » sur la carte OpenStreetMap. Ajoutez vos abréviations sous **Avancé**. Le texte ne part vers le navigateur qu’à l’ouverture.
- **Émojis :** « :rire » affiche les signes, un clic les copie.
- **Contacts :** depuis un fichier vCard de votre PC. Un clic ouvre la messagerie ou le téléphone.

**Chercher dans les fichiers :** Si la saisie commence par `?`, par exemple `?contrat`, des fichiers contenant le mot suivent après les applications et commandes. GirAncora interroge l’index que Windows tient déjà pour sa propre recherche ; il ne lit aucun fichier et n’envoie rien sur Internet. Seul ce que Windows indexe est trouvé.

## Docks, séquences et actions système

Clic droit au centre : sous **Docks**, vous en créez d’autres, par exemple pour le travail et la maison. Chacun peut avoir son propre raccourci ou apparaître de lui-même : selon l’heure et le jour, le programme actif, le réseau, le nombre d’écrans, le Bureau à distance, la batterie ou un fichier existant, aussi combinés. Sous **Ajouter**, vous trouvez aussi **Séquence** (plusieurs programmes dans l’ordre, avec pauses) et **Actions système** comme verrouiller, volume ou capture d’écran.

Une icône n’a pas besoin d’être toujours là : **clic droit > Afficher seulement si…** la lie à l’heure, au réseau, à un programme, aux écrans, etc. Retrouvez les icônes masquées par un clic droit sur le centre. Une séquence peut démarrer d’elle-même quand vous branchez un certain lecteur USB (clic droit sur le lecteur).

**Enregistrer :** **Ajouter** > **Enregistrer une séquence** retient les programmes que vous lancez l’un après l’autre et la place de leurs fenêtres. À la fin, vous décidez si les pauses font partie de la séquence. Les touches, fichiers et sites web ne sont pas enregistrés.

**Combiner les conditions :** Pour les docks, icônes et règles, choisissez « **combiner soi-même (et/ou)** » et indiquez pour chaque condition si elle s’ajoute avec « et » ou « ou ». « Et » passe d’abord : réseau Bureau et du lundi au vendredi, ou trois écrans.

**Règles :** Sous **Docks** > **Règles**, une règle active « Ne pas déranger » tant qu’elle s’applique, ou propose une séquence ou une disposition de fenêtres. Rien ne démarre avant que vous cliquiez sur la notification.

**Profils :** Sous **Docks > Gérer les profils**, créez d’autres profils, pour le travail et la vie privée ou pour plusieurs personnes. Chacun a ses propres docks, réglages, calendriers, tâches, notes, dispositions et séquences. Un nouveau profil commence vide ou reprend tout. Avec des conditions, GirAncora change tout seul, par exemple sur le Wi-Fi de l’entreprise ou après le travail ; un clic sur la notification vous ramène au précédent. Lors du changement, GirAncora redémarre brièvement et les minuteurs en cours suivent.

**Mot de passe :** Chaque profil supplémentaire peut recevoir un mot de passe. Ses données sont chiffrées dès que vous changez de profil, quittez GirAncora, verrouillez Windows ou restez 15 minutes sans activité ; GirAncora demande ensuite le mot de passe ou Windows Hello. Tant que le profil est ouvert, ses fichiers sont non chiffrés sur le PC. Un mot de passe oublié ne peut pas être réinitialisé, les données sont alors perdues. Le premier profil reste sans mot de passe.

**Délai de verrouillage et sauvegarde d’un profil protégé :** Sous **Gérer les profils**, choisissez après combien de minutes d’inactivité le profil est verrouillé. **Sauvegarder** l’enregistre chiffré dans un fichier ; **Automatiquement dans un dossier** le fait à chaque verrouillage. Sur un autre PC, ouvrez-la avec **Ouvrir une sauvegarde** ; un profil supplémentaire est toujours créé, rien n’est écrasé. Une sauvegarde ne s’ouvre qu’avec le mot de passe valable au moment de sa création. Les connexions aux agendas et serveurs sont liées au compte Windows et doivent être ressaisies sur l’autre PC.

**Mini-dock :** Vous pouvez déposer des fichiers directement sur une icône du mini-dock. Au centre, le grand dock s’ouvre après un instant. Les messages non lus y figurent aussi, sous forme de nombre sur l’icône.

## Plusieurs écrans

Sous **Paramètres > Disposition > Écrans**, vous choisissez entre un dock librement déplaçable, un par écran ou des docks seulement sur certains écrans. Pour chaque écran, vous choisissez le dock : partout le même ou des docks différents.

- Si vous débranchez un écran, son dock passe sur l’écran principal et revient quand vous le rebranchez.
- **Combinaison :** saisissez-la de gauche à droite, par exemple `1/2` pour deux, `1/2/1` pour trois ou `1/2/3/4` pour quatre écrans. `0` signifie pas de dock, `a` automatique selon les conditions. GirAncora crée les docks manquants.
- **Profils :** la répartition vaut pour exactement les écrans branchés. Configurez-la une fois au bureau et une fois à la maison, et GirAncora bascule tout seul.
- Sur demande, les programmes s’ouvrent sur l’écran du dock et les points ne concernent que les fenêtres de cet écran.
- **Déplacer des fenêtres :** clic droit sur l’icône, ou partout `Ctrl+Alt+Maj+M` pour l’écran suivant.

Trois mini-outils sont prévus pour plusieurs écrans : **Échanger les fenêtres entre écrans**, **Assombrir les autres écrans** (à la main, en plein écran ou pendant Pomodoro) et **Luminosité des écrans**. La luminosité des écrans externes passe par DDC/CI, qu’il faut parfois d’abord activer dans le menu de l’écran.

## Lecteurs

Trois possibilités, activables séparément sous **Paramètres > Lecteurs** ; aucune n’est active au départ :

- **Icône « Lecteurs » :** ouvre un anneau avec tous les lecteurs.
- **USB dès le branchement :** le lecteur apparaît de lui-même dans le dock choisi et disparaît quand vous le retirez.
- **Épingler :** un seul lecteur dans le dock, par clic droit.

Un arc autour de l’icône montre l’espace occupé et devient rouge quand il en reste peu. Par clic droit, vous éjectez les lecteurs USB en toute sécurité ; si un programme l’empêche, GirAncora le nomme, dans la mesure où Windows le révèle. Vous y reconnectez aussi les lecteurs réseau déconnectés. Vous saisissez vous-même les partages sans lettre comme `\\nas\donnees`. Les disques internes, les lecteurs de cartes et de DVD vides, les disquettes et les lecteurs réseau déconnectés sont d’abord masqués ; vous pouvez le changer pour chaque lecteur. GirAncora ne regarde que tant qu’un dock affiche des lecteurs.

## Anneaux qui se remplissent tout seuls

Vous ajoutez ces icônes via **Ajouter > Mini-outils**.

- **Les plus utilisés** montre ce que vous lancez le plus souvent avec GirAncora. Le décompte n’a lieu que tant que l’icône est dans le dock, et uniquement sur ce PC. Les lancements anciens comptent de moins en moins ; un clic droit permet d’effacer une entrée ou tout.
- **Projets** montre les sous-dossiers de vos dossiers de projets, les plus récemment modifiés d’abord. Vous ouvrez un projet dans l’Explorateur, dans le terminal, dans VS Code et les éditeurs similaires, comme solution ou sur la page de son dépôt.
- **Favoris** montre les favoris d’Edge, Chrome, Vivaldi, Brave et Firefox. Ils s’ouvrent dans le navigateur par défaut. GirAncora ne fait que les lire ; un clic droit permet de choisir les navigateurs et profils affichés. Les favoris tout juste créés dans Firefox apparaissent parfois un peu plus tard.

**Adapté au moment** propose ce qui convient maintenant. L’anneau apprend de vos propres lancements : heure et jour de la semaine, programme précédent, réseau et écrans, prochain rendez-vous. La disposition du dock ne change pas. Il n’apprend que tant que l’icône est dans le dock, et seulement sur ce PC ; réseau, programme et rendez-vous n’y figurent que sous forme de somme de contrôle. Un clic droit permet de tout effacer.

## Dispositions de fenêtres

Disposez vos fenêtres, puis clic droit au centre : **Dispositions de fenêtres > Enregistrer la disposition actuelle**. Rappelez une disposition depuis le même menu, comme icône dans le dock, avec son propre raccourci ou par la recherche. GirAncora lance les programmes manquants et ne touche pas aux autres fenêtres.

Avec **Appliquer automatiquement**, une disposition vaut dès que ces écrans précis sont branchés ou qu’un profil d’écrans devient actif ; seules les fenêtres ouvertes sont alors disposées, sauf si vous activez le lancement. Les dispositions valent pour ce PC et les titres des fenêtres ne sont pas enregistrés.

**Contenu :** sous **Gérer les dispositions**, vous pouvez attribuer à chaque fenêtre un dossier, des pages web, un fichier ou un profil de terminal. Outre les écrans, un dock ou un horaire peut aussi déclencher une disposition.

## Serveurs et accès à distance

Clic droit au centre : sous **Ajouter > Serveurs**, vous saisissez des connexions Bureau à distance et des interfaces web ou importez des fichiers .rdp ; vous pouvez aussi les glisser. Une coche ou une croix sur l’icône indique si le serveur répond. Pour cela, GirAncora ouvre brièvement une connexion au port toutes les 30 secondes, tant que le dock est visible et que quelqu’un utilise le PC. Cela se désactive pour chaque élément dans son menu contextuel. Une session déjà ouverte passe au premier plan. GirAncora n’enregistre aucun mot de passe.

La **vue des serveurs** (clic droit sur le centre > Ajouter > Mini-outils) montre tous les serveurs dans une fenêtre : temps de réponse, dernière panne avec sa durée et historique des dernières 24 heures, classés par site ou client et avec une note. Les périodes non vérifiées restent visibles comme des trous ; avec **Vérifier en continu**, il n’y en a pas tant que le PC fonctionne. Un groupe se connecte en une fois et l’historique s’enregistre en CSV. Les notes sont stockées sans chiffrement dans les paramètres : n’y mettez pas de mots de passe.

## Partager des docks et mettre à jour

**Partager :** clic droit au centre, **Docks > Partager ce dock**. Le fichier `.girdock` contient les éléments et les icônes, mais ni raccourcis, ni conditions, ni noms d’utilisateur dans les chemins des éléments ; les fichiers de raccourci inclus restent inchangés. Pour en ajouter un : **Ajouter un dock depuis un fichier**, ou glissez le fichier sur le dock. GirAncora montre d’abord ce que lance chaque élément.

**Mise à jour en un clic :** quand une nouvelle version est disponible, le menu du dock l’affiche tout en haut. Après votre clic, GirAncora la télécharge depuis GitHub, compare la somme SHA-256 avec celle de la version et redémarre.

## Position des fenêtres

Chaque programme peut s’ouvrir à un endroit fixe : moitié, quart, tiers ou taille personnalisée sur l’écran de votre choix. Réglez-le sous **Clic droit > Propriétés**, ou placez la fenêtre et choisissez **Mémoriser la position actuelle de la fenêtre**. Une **séquence** rétablit ensuite tout votre espace de travail en un clic.

**Mettre de côté :** `Ctrl+Alt+Maj+B` retire la fenêtre active de l’écran et de la barre des tâches. Dans l’anneau **Mises de côté** (sous **Mini-outils**), un clic la ramène, tout comme un clic sur le programme dans le dock. Quand vous quittez GirAncora, toutes les fenêtres reviennent d’elles-mêmes.

**Image dans l’image :** `Ctrl+Alt+Maj+P` affiche la fenêtre active en petite image vivante qui reste au premier plan ; plusieurs à la fois sont possibles. Un clic ramène la vraie fenêtre. Glisser la déplace, le coin inférieur droit ou la molette change la taille, `Ctrl` et la molette l’opacité. Un clic droit permet de choisir une zone ; le bouton central la ferme. Une fenêtre réduite ne fournit plus d’image, mais elle peut être recouverte.

## Mini-outils

Sous **Ajouter > Mini-outils**, vous trouvez un minuteur et un réveil, des pense-bêtes, une pipette à couleurs (un clic copie `#RRGGBB`, avec Maj `rgb()`) et une règle d’écran (Espace la tourne). Les minuteurs restent sur ce PC. Pendant la lecture de musique ou d’une vidéo, le centre affiche le titre et des boutons.

Pour travailler, vous y trouvez aussi :

- **Charge du système** : processeur, mémoire, réseau et graphique sous forme de quatre arcs ; un clic montre les cinq plus gros consommateurs.
- **Niveaux de batterie** des appareils Bluetooth, des manettes Xbox et du PC, dans la mesure où Windows les connaît.
- **Horloge mondiale** avec jour et nuit.
- **Ne pas déranger** : les notifications de GirAncora attendent et arrivent ensemble ensuite ; si vous voulez, selon un horaire, pendant les rendez-vous ou avec Windows.
- **Pomodoro** et un rappel de pause.

Réglez les durées et les règles sous **Paramètres > Calme et pauses**.

Pour les fichiers, il y a le **Bac** (faites-y glisser fichiers et dossiers, puis ailleurs plus tard ; ils restent où ils sont), **Téléchargements** (les plus récents d’abord) et **Imprimante** (faites-y glisser les fichiers à imprimer). Clic droit sur un lecteur ou un dossier > **Qu’est-ce qui occupe l’espace ?** montre les plus gros dossiers et fichiers sans rien effacer.

**Son, texte et fenêtres :** **Volume par programme** offre un curseur par programme et change le périphérique de sortie. **Lire le texte à l’écran** reconnaît l’écriture dans un rectangle et la copie ; c’est Windows qui s’en charge sur votre PC. **Rendre des fenêtres transparentes** règle toute fenêtre ouverte et la rétablit à la fermeture. **Bureaux virtuels** affiche vos bureaux en anneau ; la condition **Bureau virtuel** donne à chacun son dock.

**Technique :** Des anneaux pour ce qui demande d’habitude une fenêtre. **GitHub** affiche le build, la dernière version et les tickets ouverts de vos projets ; pour les projets privés, vous enregistrez votre propre jeton en lecture seule. **Services Windows** démarre et arrête les services choisis. **Infos réseau** copie adresse, routeur ou DNS d’un clic, **Ports occupés** montre quel programme écoute. S’y ajoutent **WSL**, **Docker** et l’**État Git** de vos dossiers de projets.

**Outils :** **Générateur de mots de passe** (copie et vide le presse-papiers après 30 secondes), **Code QR** pour liens et Wi-Fi invité, **Chronomètre** avec tours, **Thé et cuisine** avec durées prêtes, **Éteindre après un délai**, **Terminal rapide** à côté du dock, **Loupe** (`+` et `-` changent le niveau, `Échap` quitte), **Palette de couleurs** avec contraste et CSS, **Convertisseur** d’unités, de dates et d’indicatifs, **Compter mots et caractères**, **Calculateur réseau** et **Antisèche** avec vos raccourcis par programme. Tout fonctionne sans Internet.

**Journée et quotidien :** L’**aperçu du jour** montre météo, rendez-vous et tâches, si vous le souhaitez dès la première connexion. **Anneau du jour** et **bilan de la semaine** montrent ce qui fut et ce qui vient. **Habitudes** compte les jours d’affilée ; **fin de journée** et **boire** vous préviennent. **Échéances et reçus** garde contrats et garanties avec leur reçu, **colis** ouvre le suivi. S’y ajoutent **fiches**, **budget**, **temps d’étude**, **liste de courses**, **calendrier de l’Avent** et **entretien de la batterie**. Ces données restent sur votre PC ; seule la liste de courses suit vos tâches.

**Présenter et commander :** Le **mode présentation** masque rendez-vous, tâches, notes et avis. Il va de pair avec **Afficher les touches** (uniquement les combinaisons, jamais le texte saisi), **Dessiner à l’écran**, **Projecteur**, **Mettre le pointeur en valeur** et **Grand compte à rebours**. L’anneau **Interrupteurs** bascule le mode sombre, garder éveillé et plus, **Caractères spéciaux** copie d’un clic et le **Bouton d’urgence** range tout et verrouille le PC.

**Mode invité et groupes verrouillés :** Clic droit sur une icône, **Afficher en mode invité** ; ce mode ne montre qu’elles. Un groupe avec **Verrouiller le groupe** ne s’ouvre qu’après Windows Hello ou votre mot de passe Windows. Les deux écartent les curieux, mais ne chiffrent rien.

**Commandes plus simples :** Sous **Paramètres > Utilisation**, **Avancé**, lancez les icônes en glissant du centre avec le bouton droit ou en restant dessus, et verrouillez le dock contre les déplacements accidentels.

**D’autres anneaux :** **Programmes en cours**, **Navigateurs et profils**, **Fermés récemment**, **Fichiers Office récents**, **Modèles de fichiers**, **Brouillon de mail** et **Envoyer des raccourcis**. Tous ne lisent que sur votre PC.

**Plus par icône :** Clic droit, **Autres propriétés** : une seconde cible pour Ctrl+clic et le clic du milieu, un petit signe, navigateur et profil pour les liens, un autre utilisateur pour les programmes, une couleur pour les groupes. **Ouvrir en liste** affiche groupes et dossiers en menu. **Séparateur** divise le dock en sections.

**Docks et formes prêts à l’emploi :** Sous **Ajouter**, **Nouveau dock depuis un modèle** crée un dock pour le bureau, l’administration, le développement, l’école ou les présentations. Outre le cercle et l’ovale, il y a **Nid d’abeille**, **Carré**, **Quart de cercle** et **Barre**. Le centre peut montrer votre image ou la prochaine tâche, et vous choisissez ce qu’y font clic et molette.

**D’autres affichages :** **Débit Internet** mesure votre connexion, **Temps d’écran** compte ce que vous utilisez une fois activé, **Soleil et lune** montre la phase de la lune et la durée du jour. **Pollens (Allemagne)** et **Radar de pluie (Allemagne)** viennent du service météo allemand, **Taux de change** de la Banque centrale européenne, **Météo ailleurs** de MET Norway. Chacun ne se connecte qu’à l’ouverture.

**Médias :** **Jeux** liste les jeux installés de Steam, Epic et GOG. **Radio Internet** lit les stations dont vous saisissez l’adresse, **Minuterie de sommeil** arrête la musique après un moment, **Mémo vocal** enregistre d’un clic. **OBS Studio** change de scène et lance enregistrement et diffusion. Comme fond animé, il y a **Au rythme de la musique** et **Pochette**.

**Plus avec les notes :** La coche dans l’en-tête transforme la note en **Liste à cocher** ; un clic sur une case la coche. Dans le menu **⋯**, insérez une image (aussi avec `Ctrl+V`) ou liez la note à un programme. La recherche du dock trouve aussi les notes.

**Sécurité et aperçu :** **Caméra et micro** montre qui écoute ou regarde en ce moment et coupe le micro. **Contrôle de sécurité** résume ce que Windows signale sur l’antivirus, le pare-feu, les mises à jour et le chiffrement. **Connexions propres** liste chaque serveur web contacté par GirAncora. **Utilisation** montre vos lancements les plus fréquents ; **Copier le dock en image** et **Imprimer le dock** partagent le dock.

**Icônes personnelles et mouvement :** Clic droit, **Concevoir une icône** transforme signe, emoji, couleurs et forme en icône. À la page des animations, faites balancer le dock au déplacement ou tourner les icônes au repos. Vos sons vont en WAV dans un dossier. Si GirAncora plante deux fois, il propose de rétablir seulement l’apparence ; à la main avec le paramètre `--safe`.

**Maison, travail, en route :** **FRITZ!Box** montre connexion, adresse et débit de votre ligne. **Assistance** copie une fiche du PC, reconnecte les lecteurs réseau, actualise les stratégies et dit quand expire votre mot de passe de domaine. **Annonces** lit un fichier texte de l’informatique et signale les nouveautés. **Réseaux Wi-Fi connus** change de Wi-Fi, **Trajets avec trafic** ouvre votre trajet avec le trafic, **Résolution et fréquence** change le mode et revient après 15 secondes sans confirmation.

L’anneau **Interrupteurs** contient **Mode voyage (économise l’énergie)**, **Économiser sous 20 %**, **Vue salon (grande)** et **Signaler hors ligne**. Pour les serveurs, le clic droit propose une pause de maintenance et l’**Affichage de la connexion**.

**Avis, réunions, fenêtres :** **Historique des avis** rassemble ce que GirAncora a signalé ; si vous le souhaitez, les avis s’affichent dans le style du dock. **Réunion** montre le prochain rendez-vous, crée une note, dispose vos fenêtres cinq minutes avant et masque le privé pendant les réunions en ligne. **Disposer les fenêtres** place les fenêtres sur des moitiés et des tiers, les dispose toutes et rétablit la disposition précédente.

**Glissez des fichiers sur l’icône :** **Copier le chemin**, **Somme de contrôle** (SHA-256 avec comparaison), **Envoyer par mail** et **Fusionner et diviser des PDF**. Les PDF restent sur votre PC.

**Commandes et liens :** `GirAncora.exe --show`, `--hide`, `--timer 5 Text`, `--search Text`, `--settings`, `--open Name`, `--layout Name` pilotent le dock en cours. Avec **Accepter les liens girancora://** sous Paramètres > Utilisation (Avancé), cela marche aussi comme lien, par exemple `girancora://timer?minutes=5&text=Tee`, `girancora://open?name=Editor` ; avant qu’un lien ne lance quoi que ce soit, la question vous est posée.

**Les tâches** ont des étapes, une note et une priorité (aussi par CalDAV), les listes une couleur.

**Extensions** : d’autres programmes déposent de petits fichiers JSON dans le dossier `Extensions` de votre dossier de données et l’anneau les affiche : `{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀","open":"https://…"}]}`. Aucun code étranger ne s’exécute ; programmes et fichiers ne s’ouvrent qu’après confirmation.

**Autotest** (Aide) vérifie dossier de données, sauvegardes, cibles et raccourcis et écrit, si vous le voulez, un journal pendant 24 heures. **Reprendre des programmes** (Ajouter) copie les raccourcis de la barre des tâches, du menu Démarrer, du bureau ou d’un dossier.

**Bac sur tous les PC :** Si vous activez **Bac sur tous les PC** dans les réglages sous **Fonctions**, les fichiers déposés dans le bac sont copiés dans un dossier synchronisé par Nextcloud, OneDrive ou un lecteur réseau. Choisissez le même dossier sur chaque PC ; avec votre propre dossier de données, GirAncora utilise son sous-dossier `Ablage`. Les copies disparaissent après le nombre de jours réglé, sept par défaut. Chaque dépôt peut atteindre 500 Mo au total. La suppression touche la copie sur tous les PC, jamais l’original.

**Enregistrement d’écran** (élément **Médias**) : enregistre une zone tracée, un écran ou une fenêtre, en vidéo (MP4) ou en GIF de 60 secondes maximum. **Enregistrer le son du PC** ajoute ce qui sort des haut-parleurs ; le microphone n’est jamais enregistré. Si vous déplacez la fenêtre, l’enregistrement la suit. Un clic sur **Terminer** ou de nouveau sur l’icône l’arrête. À partir de Windows 10 version 2004, la barre et le cadre ne se voient pas dans la vidéo. Tout est traité sur ce PC avec les outils de Windows ; sous Windows Server et dans les éditions N, **Media Foundation** est nécessaire, le GIF fonctionne sans.

**Que sait faire GirAncora ?** se trouve dans le menu sous **Aide** et dans la recherche : toutes les fonctions par thème, chacune avec image, **Essayer** et **Au dock**.

**Vos menus contextuels** : sous **Paramètres** > **Utilisation**, ou par un clic droit sur une entrée du menu, vous décidez de ce qui reste en haut et de ce qui passe sous **Plus**.

**Capture d’écran** (Ctrl+Alt+Maj+S) capture une zone, une fenêtre, un écran ou, avec **Fenêtre longue avec défilement**, des contenus longs, avec un délai si vous le souhaitez. L’image est aussitôt dans le presse-papiers. Le petit aperçu mène à la retouche : **Flèche**, **Cadre**, **Surligneur**, **Texte**, **Numéro**, **Pixeliser**, **Noircir** et **Rogner**. **Épingler** garde l’image au premier plan dans une petite fenêtre. Tout reste sur votre PC.

**Code QR à l’écran** : tracez une zone et le contenu s’affiche. Les liens ne s’ouvrent qu’après votre clic.

**Suivi du temps** : un clic sur l’icône montre vos projets dans l’anneau, un clic sur un projet lance le temps, un autre l’arrête. Le temps en cours s’affiche au centre, sans le nom du client. Après une pause, GirAncora demande si elle compte. Sous **Aperçu**, vous ajoutez du temps, voyez jour, semaine et mois et en faites un relevé d’heures en PDF, avec logo, montants et champs de signature si vous le souhaitez. Rien n’est jamais enregistré tout seul. Tout reste sur ce PC ; pour plusieurs PC, vous choisissez un dossier commun.

**Numériser** récupère des pages du scanner, plusieurs depuis le chargeur aussi, les redresse, coupe les bords sombres et enregistre dans votre dossier un PDF au texte consultable. **Remplir un PDF** place du texte, des coches, des croix et votre signature sur un PDF et l’enregistre dans un nouveau fichier ; ce n’est pas une signature numérique. **Travaux d’impression** montre les files de toutes les imprimantes et annule les travaux bloqués. **Imprimer le dock** fait de vos docks une affiche avec icônes et raccourcis. Tout reste sur votre PC.

**État des disques** montre avec un feu tricolore l’état de vos disques : température, heures d’utilisation, usure, emplacements défectueux et historique, avec des autotests. Les disques ne répondent qu’aux administrateurs, c’est pourquoi Windows vous demande. Si vous voulez, une tâche Windows vérifie chaque jour et GirAncora avertit si un disque se dégrade. Les valeurs sont lues par le smartctl fourni (smartmontools, GPLv2). **DNS et ping** interroge les entrées DNS d’un serveur de votre choix et montre à quelle vitesse un ordinateur répond.

**Actualités** compte sur l’icône les nouveautés de vos flux RSS ; un clic montre la liste. **Niveau d’eau** montre sur l’icône la station de votre choix sur les voies navigables allemandes, par exemple Cologne sur le Rhin. **Alertes officielles (Allemagne)** signale les dangers dans votre localité en Allemagne, les mêmes alertes que l’application NINA ; votre PC détermine lui-même lesquelles vous concernent, votre lieu ne le quitte jamais. Les pages web peuvent s’ouvrir dans leur propre fenêtre : clic droit sur le lien, autres propriétés.

**Horloge de présentation** montre en petit le temps restant pendant votre exposé et devient jaune puis rouge ; en partage d’écran, vous seul la voyez. **Grande horloge** remplit un écran avec l’heure, la date et le prochain rendez-vous. **Tester haut-parleurs et caméra** joue un son à gauche et à droite et montre l’image de la caméra. **Ménager les yeux** apporte un éclairage nocturne réglable et rappelle, si vous le souhaitez, une pause pour les yeux toutes les 20 minutes. **Nettoyer clavier et souris** rend l’écran noir et bloque la saisie de 30 secondes à deux minutes.

Pour la pause : **Serpent dans le cercle**, **Démineur**, **Trouver les paires** avec les icônes de votre dock et **Solitaire**. **Dés** lance jusqu’à six dés de 4 à 100 faces, **Roue de la fortune** choisit entre vos propositions, toutes avec la même chance. Les records restent sur votre PC. Les entreprises peuvent désactiver cette partie par stratégie.

## Météo et calendrier

Ajoutez les deux sous **Ajouter > Mini-outils** et configurez-les sous **Paramètres > Météo, calendrier**. La météo vient de [MET Norway](https://api.met.no) pour des lieux du monde entier. GirAncora lit les événements depuis des liens iCal (Google, Outlook.com, Nextcloud et autres) et depuis l’Outlook classique quand il est ouvert. Sur demande, il vous les rappelle et propose de rejoindre Teams, Zoom, Meet et Webex. Les titres n’apparaissent que sous la souris.

Sous **Paramètres > Météo, calendrier > Rappels**, vous pouvez ajouter : les **alertes officielles d’intempéries** du service météo allemand (Allemagne uniquement, niveau réglable), les **jours fériés** des 16 Länder, les **vacances scolaires** et les **anniversaires**, aussi depuis un fichier .vcf. Un **compte à rebours** des mini-outils compte les jours jusqu’à une date. GirAncora peut aussi prévenir quand Windows veut redémarrer pour des mises à jour ou que le lecteur de sauvegarde n’a pas été branché depuis longtemps (clic droit sur le lecteur).

**Calendrier mensuel** montre tout le mois avec numéros de semaine, jours fériés, rendez-vous et congés ; la flèche le réduit à une semaine. **Congés** compte les jours restants, report et demi-journées compris, propose des ponts, imprime une vue annuelle et rédige votre message d’absence en quatorze langues, à copier. **Heure commune** montre, sur plusieurs fuseaux horaires, l’heure qui convient à tous. Par un clic droit sur une séquence, **Proposer à une heure** la propose à heure fixe ; elle ne démarre que si vous cliquez.

## Pense-bêtes

Le bouton en haut à droite d’une note détermine où elle est conservée :

- **Uniquement sur ce PC**
- **Sur tous les PC :** dans le dossier de données. La note apparaît sur chaque PC qui utilise ce même dossier.
- **Dans Nextcloud :** dans l’application Notes, catégorie « GirAncora ». Les notes de cette catégorie apparaissent sur le PC et sur le téléphone ; les autres ne sont pas touchées. Utilisez un mot de passe d’application ; il est enregistré chiffré sur le PC.

Vous pouvez continuer à écrire sans réseau. Si une note a été modifiée ailleurs en même temps, votre version reste comme note séparée.

## Tâches

Ajoutez l’icône **Tâches** sous **Ajouter > Mini-outils**. Elle indique combien de tâches sont dues aujourd’hui et ouvre celles qui restent en anneau : un clic coche une tâche.

- **Ajouter :** dans la recherche du dock avec `+ Dentiste demain 14:00`, dans la fenêtre des tâches ou partout avec `Ctrl+Alt+Maj+T`.
- **Échéances :** avec ou sans heure, répétées si vous le souhaitez. GirAncora vous les rappelle à l’heure dite, ou à 9 h s’il n’y en a pas.
- **Listes :** chacune reste uniquement sur ce PC, dans le dossier de données pour tous vos PC, ou sur un serveur CalDAV comme Nextcloud ou Synology.

**Connecter CalDAV :** les calendriers sous **Paramètres > Météo, calendrier**, les listes de tâches dans la fenêtre des tâches sous **Listes**. Utilisez un mot de passe d’application ; il est enregistré chiffré sur le PC. Les événements sont seulement lus. Avec iCloud, les calendriers fonctionnent ; Apple ne propose pas les Rappels de cette façon.

## Tactile et stylet

- **Poignée au bord :** Sous **Paramètres > Utilisation**, vous pouvez afficher une fine poignée au bord de l’écran. La toucher ou la tirer vers l’intérieur ouvre le dock à cet endroit ; le long du bord, vous la déplacez. Elle ne concerne que ce PC et disparaît avec les programmes en plein écran.
- **Plus grand au doigt :** Si vous le souhaitez, le dock s’agrandit dès que vous l’utilisez au doigt et redevient normal avec la souris. Les menus ont alors des lignes plus hautes.
- **Dessiner :** Le crayon en haut d’une note ouvre une zone de dessin. Le stylet d’une tablette dessine avec la pression et sa gomme efface les traits. Les dessins restent sur ce PC, même si le texte est synchronisé.
- **Bouton du stylet :** Windows peut ouvrir un programme avec le bouton au bout du stylet (**Paramètres Windows > Bluetooth et appareils > Stylet et Windows Ink**). Choisissez-y GirAncora et il ouvrira le dock.
- **Le balayage depuis le bord et les gestes à trois doigts** sont réservés par Windows. Sur un pavé tactile, vous pouvez attribuer le raccourci du dock à un geste à trois doigts dans les paramètres Windows.

## Extras

Des points indiquent quels programmes sont ouverts. Sous **Paramètres > Fonctions > Extras**, vous pouvez activer l’heure, la date, la batterie, le réseau, le volume, les aperçus de fenêtres et la manette, et sous **Utilisation** le geste avec le bouton central maintenu. Des nombres sur l’icône indiquent les fenêtres ouvertes et les messages non lus si le programme les écrit dans le titre de sa fenêtre. Le tactile, le stylet et les lecteurs d’écran fonctionnent sans configuration.

**Désactiver des fonctions :** sous **Paramètres > Fonctions**, vous désactivez des domaines entiers, par exemple la météo ou les dispositions de fenêtres. Ils disparaissent du dock, des menus et des paramètres ; rien n’est supprimé.

**Formes :** Sous **Paramètres > Disposition**, vous choisissez cercle, ovale, spirale, demi-cercle ou Cover Flow. Le côté droit du demi-cercle s’aligne sur le bord de l’écran. Dans Cover Flow, vous feuilletez avec la molette, les flèches ou en faisant glisser, et un clic lance aussitôt ; avec Maj enfoncée, vous déplacez une icône.

**Packs d’icônes et arrière-plan animé :** Sous **Paramètres > Apparence**, tous les programmes peuvent recevoir des icônes assorties : lignes, colorées et plates, verre ou pixels. Les icônes que vous avez choisies restent telles quelles. L’arrière-plan peut s’animer en dégradé, étoiles, vagues ou grille néon. Il s’arrête sur batterie, avec les programmes en plein écran, quand le dock est recouvert et après une minute sans activité.

**Icônes dans le style du système :** La corbeille, les notes et toutes les autres icônes dessinées suivent le design, de Windows 1.0 et Mac OS à BeOS et au néon. Pour obtenir la même chose avec vos programmes, choisissez **Assorties au design** pour les icônes. Navigateurs, messagerie, tableurs, dossiers et fichiers affichent alors un signe de leur type, le reste son initiale. Sous **Avancé**, vous pouvez fixer un style et enregistrer les icônes en PNG et ICO. Elles sont dessinées de zéro et ne contiennent aucune image des fabricants.

**Manuel :** Clic droit au centre, **Aide > Manuel…**, ou `F1` avec le dock ouvert. Il fonctionne sans internet et permet la recherche. Dans les paramètres, `F1` ouvre le chapitre correspondant.

## Couleurs et lisibilité

Choisissez l’un des 135 styles sous **Paramètres > Apparence**, dont Verre Windows 11, Windows 7 Aero, Windows XP Luna et Royale, Longhorn, des classiques de Windows 3.1 à Amiga et un style façon macOS. Le mode clair ou sombre, la couleur d’accentuation et les thèmes à contraste viennent de Windows. À l’ouverture, le dock vérifie les couleurs derrière lui (en mémoire seulement, rien n’est enregistré) et place un fond derrière les textes et icônes difficiles à voir. La transparence se règle de 0 à 100 %.

S’y ajoutent des styles de Linux et d’Unix (GNOME, KDE, COSMIC, CDE, IRIX), d’autres classiques et des matières comme le bois, le cuir, le papier, le laiton, le disque vinyle ou l’écran cathodique. **Les fenêtres et les menus suivent :** barre de titre, boutons, cases et champs ressemblent alors à ceux de l’époque du style. Pour les garder tels quels, activez **Garder les fenêtres et menus modernes**. Tout est dessiné de zéro, sans image ni logo des fabricants.

D’autres styles montrent des lieux (Cologne, Hambourg, Berlin, Munich, Francfort, Londres, Paris, New York, Tokyo et Sydney la nuit, la mer du Nord, les Alpes, l’aurore boréale), des objets (cadran, objectif, compteur, cible, pizza), de l’art (mosaïque, bande dessinée, art déco, plan bleu) et des fêtes, de la Fierté à la Saint-Sylvestre.

**Voyage dans le temps**, dans la galerie, vous mène de 1981 à aujourd’hui avec un curseur ; le dock affiche chaque style aussitôt. Sous **Paramètres > Animations**, vous pouvez ajouter une image de démarrage, un fondu au changement de style et des icônes qui remuent, rebondissent ou tournent sous le pointeur. La mélodie de démarrage se trouve sous **Paramètres > Apparence > Ambiance**. Tout est désactivé d’origine.

Dans les **Paramètres**, la page **Vue d’ensemble** se trouve tout en haut : vos favoris, les réglages modifiés en dernier et tout ce qui diffère de la valeur d’origine. Un clic droit ajoute un réglage aux favoris ou ne réinitialise que celui-ci. Avec **Voir sur le dock**, vous comparez avant et après, avant de cliquer sur OK.

Dans la galerie, **Nouveau style** vous permet de créer le vôtre : prenez un style existant comme modèle et modifiez couleurs, bordure, reflet et forme des icônes (cercle, arrondi, carré). Le dock montre aussitôt chaque changement. Vos styles se partagent sous forme de fichier `.girdesign`, qui ne contient qu’un nom, des nombres et des couleurs. Avec **Proposer**, vous proposez votre style pour [girancora.itm.ovh](https://girancora.itm.ovh/en/designs) ; il y apparaît après validation et d’autres peuvent le télécharger.

Sous **Paramètres > Apparence > Ambiance**, le dock change de style la nuit (après le coucher du soleil, à heures fixes ou avec Windows) et, si vous voulez, le papier peint de chaque écran aussi. Vous y activez également des sons discrets et des décorations pour les saisons et les occasions comme le carnaval, Pâques, Halloween ou Noël. Tout est désactivé par défaut.

Sur la page **Animations**, vous choisissez comment le dock s’ouvre (**Spirale**, **Éventail de cartes**, **Diaphragme** ou **Selon le style**), comment il se ferme, ce qui se passe au clic et comment on passe d’un dock à l’autre. Si les animations sont désactivées dans Windows, tout reste immobile.

À la Saint-Sylvestre, le centre égrène la dernière heure et, à minuit, un court feu d’artifice apparaît, jamais par-dessus un film ou un jeu en plein écran. Pour le désactiver : **Ambiance** > **Saisons et occasions**.

## Langues

L’allemand, l’anglais, l’espagnol, le français, l’italien, le portugais, le turc, le néerlandais, le polonais, l’ukrainien, le danois, le suédois, le norvégien et le kölsch. Les sept dernières sont nouvelles et n’ont pas encore été relues par des locuteurs natifs ; le manuel y est en anglais, en allemand pour le kölsch. GirAncora suit la langue de Windows ; vous pouvez la changer sous **Paramètres > Apparence**. Toutes les autres langues passent à l’anglais.

## Données

Les éléments et les paramètres se trouvent dans `%APPDATA%\GirAncora`. S’il existe un dossier `Data` à côté de l’EXE, tout y reste (portable). Sous **Données et sauvegarde**, vous pouvez déplacer le dossier de données, par exemple dans OneDrive pour que plusieurs PC partagent un dock, tout exporter dans un fichier et restaurer l’une des 5 dernières sauvegardes automatiques.

**Historique**, dans le menu contextuel du centre, montre les 20 dernières modifications avec image et description. Un clic restaure un état antérieur avec ses icônes. Plusieurs modifications rapprochées comptent pour une seule. L’historique reste sur ce PC.

## Internet

Avec votre accord seulement, GirAncora demande une fois par jour à GitHub s’il existe une nouvelle version. Il n’installe rien de lui-même et n’envoie aucune donnée d’utilisation. Également avec votre accord seulement, il charge une fois par jour les taux de change de la Banque centrale européenne. Pour la météo, et seulement si vous l’activez, votre lieu arrondi à environ 1 km est envoyé à MET Norway. Les calendriers ne sont demandés qu’aux adresses que vous saisissez.

Les serveurs CalDAV et Nextcloud ne reçoivent tâches, rendez-vous et notes que si vous les configurez. GirAncora contacte brièvement les serveurs du dock et les partages réseau pour indiquer s’ils sont joignables ; cela se désactive par élément et sous **Paramètres > Fonctions**.

Si vous les activez, les alertes d’intempéries envoient votre lieu arrondi à environ 1 km au service météo allemand, et les vacances scolaires envoient le Land à openholidaysapi.org.

L’anneau **GitHub** n’interroge que les projets indiqués, et seulement à l’ouverture.

À l’ouverture, **Débit Internet** contacte GitHub, **Pollens (Allemagne)** et **Radar de pluie (Allemagne)** le service météo allemand, **Taux de change** la Banque centrale européenne et **Météo ailleurs** MET Norway.

La **radio Internet** charge la station choisie directement depuis son serveur ; la **FRITZ!Box**, **OBS Studio** et les **annonces** ne sont contactés qu’à l’adresse indiquée. Colis, trajets et recherches web ouvrent seulement une page dans le navigateur. La liste des connexions propres montre chaque adresse contactée par GirAncora depuis son démarrage.

**Proposer** un style envoie, après votre clic, à girancora.itm.ovh : le nom, les couleurs et les formes du style, une petite image et, si vous l’indiquez, votre nom. Sinon, GirAncora ne contacte jamais ce site.

## Pour les organisations

Les administrateurs peuvent définir docks, paramètres et restrictions par stratégie de groupe ou par fichier : [guide pour administrateurs (en anglais)](https://github.com/itmkoeln/GirAncora/blob/master/ADMIN.en.md).

## Signaler un problème

Clic droit au centre du dock, **Aide > Signaler un problème…**. Vous voyez d’abord le rapport et le collez vous-même dans le [formulaire](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml).

## Compiler

Ouvrez `GirAncora.slnx` dans Visual Studio 2026 (charge de travail **Développement .NET Desktop**) et appuyez sur F5. La compilation vise .NET 10 et, à partir de Visual Studio 18.12, aussi .NET 11.

## Publier une nouvelle version

Notez les changements dans `CHANGELOG.md`, puis poussez une balise. GitHub compile les fichiers EXE, les teste sous Windows dans chaque langue et les dépose dans [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases). Un secret `RELEASES_TOKEN` valide est nécessaire.

```
git tag v1.24.0
git push origin v1.24.0
```

## Traduire

Les textes se trouvent dans `GirAncora/Texte/Strings*.resx`. La compilation échoue si un texte manque dans une langue.

## Licence

MIT, voir [LICENSE.txt](LICENSE.txt). Les mentions des composants inclus sont générées à partir des paquets .NET réellement utilisés ; vous les trouvez dans le programme sous **À propos et licences** et dans chaque version sous le nom `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
