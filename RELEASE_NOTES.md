## 0.24.0 — nouvelle main, inertie et OCR webcam

### Une navigation plus agréable

- Une main ouverte apparaît avec **Espace**, puis se ferme pendant le glissement, comme dans les outils de retouche.
- Le déplacement réutilise un aperçu préparé en mémoire pour éviter de recalculer toute l’image à chaque prise en main. Repartir en sens inverse après avoir atteint un bord est également plus direct.
- Une **inertie légère, facultative** prolonge les gestes rapides puis ralentit progressivement. Elle est désactivée par défaut : activez-la dans **Paramètres → Apparence → Déplacement dans l’image**.
- Espace + glisser et le clic molette maintenu utilisent le même déplacement. Un clic arrête l’inertie sans ajouter d’annotation ; changer de zoom ou quitter l’application l’arrête aussi.

### Extraire du texte depuis une webcam

- Dans **Extraire le texte ▾ → Depuis la webcam…**, choisissez une caméra puis cliquez sur **Activer la caméra**.
- Cadrez le document et cliquez sur **Figer l’image**. La caméra s’arrête avant de sélectionner la zone à lire ou toute l’image.
- Le texte est reconnu sur le PC avec l’OCR Windows, puis présenté pour copie manuelle. La capture déjà ouverte est conservée.
- Ce module est utilisé uniquement à la demande : aucun microphone, partage automatique ou lecture continue. Annuler ferme le module et arrête la caméra.

### Notes de version et premiers essais

- Un bouton **Notes de version** est disponible dans **Paramètres → Apparence**, près de la recherche de mises à jour. La page de téléchargement présente désormais uniquement les nouveautés de la version concernée ; l’historique complet reste dans le dépôt.
- Les tests locaux sur images et caméra simulées passent, y compris les annulations, les erreurs, le flou dans l’aperçu et l’OCR Windows. **La compatibilité avec une vraie webcam reste à valider** ; Windows doit autoriser l’accès à la caméra aux applications de bureau et disposer d’une langue OCR.
- Le déplacement ne change ni les pixels exportés ni les protections de flou/masquage. L’OCR utilise des fichiers temporaires locaux nettoyés en fin de traitement ; aucun envoi de capture n’est ajouté. Voir [le détail du stockage et ses limites](https://github.com/nferon/capture-studio/blob/main/PRIVACY.md).
- Pour installer depuis Capture Studio : **Paramètres → Apparence → Rechercher les mises à jour**. Les projets et réglages sont conservés ; la mise à jour demande l’enregistrement des documents ouverts.

## 0.23.1 — OCR accessible après changement d’échelle

- La taille minimale de la fenêtre suit désormais le changement de DPI du moniteur. Rétrécir la fenêtre après ce changement ne coupe plus la commande « Extraire le texte » dans le scénario reproduit.
- Test renforcé : transitions 96/144 dpi simulées, largeur minimale, thèmes clair et sombre, bouton OCR et ouverture de ses trois choix, dimensions de l’export inchangées. Le test échouait avant le correctif.
- Ces simulations ne valident pas un changement d’échelle Windows réel : le moniteur local est à 125 %. L’essai réel 100 % / 150 %, notamment en fenêtre étroite, reste à compléter.
- Aucun changement de stockage ou de transmission des captures ; tests sur images synthétiques, sans modifier la mise à l’échelle Windows ni les projets ouverts.

## 0.23.0 — sauvegardes protégées et récupération des séries

- Enregistrement des projets par écriture complète dans un temporaire local, synchronisation des données puis remplacement, avec copie précédente `.capture.bak`. Un échec de remplacement ne vide plus le projet existant. Les brouillons et préférences bénéficient du même mécanisme.
- Récupération des séries non assemblées dans `%LOCALAPPDATA%\CaptureStudio\series` : prises, ordre, source, délai, sens et espacement. Reprise proposée au démarrage ou depuis Série. Une série interrompue reste sur le PC jusqu’à reprise ou fermeture explicite ; aucun upload n’est ajouté. Après assemblage, le résultat est sauvegardé localement avant effacement du journal brut. Fermer sans assembler demande confirmation puis efface les images de récupération. Voir PRIVACY.md pour la conservation et ses limites.
- Ctrl+Tab / Ctrl+Maj+Tab naviguent entre les documents, en sautant le bouton de création. Contrôles de Ctrl+W et des raccourcis d’export conservés, y compris depuis un champ texte.
- Cible .NET Framework 4.8 déclarée explicitement dans la compilation de l’application et des tests, afin d’activer les comportements DPI Windows Forms correspondants. Tests d’événements WM_DPICHANGED à 144/96 dpi avec réception effective de DpiChanged, export inchangé et commande OCR accessible.
- Les transitions DPI simulées ne remplacent pas un essai sur un écran réglé à 150 %. Les écrans locaux restent à 120 dpi (125 %) ; la matrice réelle 100 % / 150 % reste à compléter, sans changer les réglages utilisateur.
- Tests synthétiques : fichier projet verrouillé, copie précédente préservée, journal de série interrompu/corrompu, ordre/réglages récupérés, nettoyage et brouillon final, clavier, rendu et OCR. Données utilisateur et presse-papiers personnel exclus des fixtures.

## 0.22.0 — OCR visible et commandes harmonisées

- Bouton « Extraire le texte » sur la deuxième ligne, avec sélection dans l’image, sur l’écran ou toute l’image. L’OCR écran reste accessible sans image ouverte. Menu Édition à côté de Fichier pour les sélections, l’alignement et la remise à zéro.
- Accès aux Paramètres conservé en bas des onglets Série et Vidéo. Champs déroulants adaptés au thème et flèches de sous-menu lisibles en sombre, en conservant la sélection et la navigation natives.
- Les images importées affichent leur nom de fichier dans l’onglet, avec infobulle et indicateur de modification. Une nouvelle capture ou un collage ne conserve pas le nom de l’ancienne image.
- Petites corrections vidéo : aide adaptée à la source, textes à hauteur automatique avec défilement en fenêtre compacte, prochaine action expliquée avant l’enregistrement et bouton inactif moins accentué. Pas de nouvelle fonction ni de refonte de la vidéo.
- Contrôle documenté dans PRIVACY.md : prises intermédiaires de série en mémoire, brouillon local après assemblage, OCR local et aucun upload automatique identifié dans les chemins examinés. Les dossiers synchronisés/réseau et logiciels tiers limitent la garantie de stockage sur un seul PC.
- Copies d’images et favoris de partage : marqueur Windows CanUploadToCloudClipboard à zéro pour demander de ne pas synchroniser l’image via le presse-papiers cloud. Formats PNG/Bitmap conservés pour le collage. Aucun changement de réglage Windows ni test de synchronisation réelle sur un compte cloud.
- Tests synthétiques ajoutés pour la visibilité de l’OCR, les onglets et réglages, les aides vidéo et la copie locale, ainsi que l’absence d’écriture additionnelle des prises intermédiaires et la récupération du brouillon assemblé. Aucun partage réel ni remplacement du presse-papiers personnel pendant les tests.
- Mise à l’échelle Windows réelle à 150 % et lecteur d’écran : toujours à valider séparément.

## 0.21.1 — outils visibles dans la fenêtre compacte

- Inclut la nouvelle interface 0.21.0 décrite ci-dessous.
- Colonne d’annotation resserrée pour conserver les neuf outils visibles à 1050 × 720, avec les onglets et le bouton Paramètres. Le défaut de débordement de Flou local a été reproduit avant correction.
- Le test de disposition exerce maintenant la vraie interface avec ses onglets, en clair et sombre, et vérifie que les commandes restent dans la zone visible. Aucun changement de traitement des images ni des données conservées.
## 0.21.0 — documents par onglets et interface harmonisée

- Images, séries et préparation vidéo dans des onglets, avec conservation du travail au changement de document. Ctrl+N ouvre un onglet ; Ctrl+W le ferme. Un onglet d’image peut être détaché par son menu contextuel pour travailler sur un second écran.
- Fichier recentré sur ouvrir/enregistrer/exporter/fermer. Sélection, alignement, OCR et remise à zéro dans Modifier. Commandes de retouche sur la seconde ligne ; annotations à gauche et réglages sélectionnés prioritaires à droite.
- Gris neutres harmonisés en clair et sombre. Paramètres accessibles par la roue dentée en bas à gauche ou Ctrl+virgule : Apparence, Captures, Windows, Fichiers. Prévisualisation immédiate du thème sur les documents ouverts, avec retour au thème précédent en annulant.
- Préparation vidéo intégrée à un onglet ; fenêtre principale réduite pendant la prise et petit contrôleur Pause/Arrêter séparé, placé hors de la source si possible, sinon réduit pour ne pas apparaître dans la vidéo. Les raccourcis vidéo restent actifs. Format MP4 sans son et limites existantes conservés.
- Tests ajoutés : indépendance des documents et exports, annotations et historique conservés, série active/inactive, détachement du premier et des autres documents, fermeture du dernier onglet et de toute l’application, aperçu/annulation du thème, intégration et restauration du contrôleur vidéo. Suite existante et OCR vérifiés localement avec données synthétiques.
- Aucun nouveau destinataire de données : rendu, OCR, séries, préférences et brouillons restent locaux. Recherche de versions GitHub sans images ni projets. Les fichiers distribués excluent les données personnelles et les fixtures de test.
- DPI Windows local exercé : 120 dpi (125 %). La validation réelle à 144 dpi (150 %) reste à compléter.
## 0.20.0 — essai portable du rangement des commandes

- Fichier, Capturer, Série et Vidéo regroupés en haut ; Ouvrir, nouvelle fenêtre, Copier, Exporter et Partager à droite.
- Source et retardateur sur la seconde ligne, puis Recadrer, Redresser, Annuler, Rétablir et Vider l’image, sans défilement dans la colonne de gauche.
- Colonne de gauche réservée aux neuf outils d’annotation, avec libellés complets.
- Réglages de l’élément sélectionné prioritaires à droite : grossissement, diamètre et position de la loupe avant les couleurs. Palette générale et effets de fond restent repliés après les réglages.
- Correction des boutons qui conservaient un fond sombre après création d’une fenêtre claire ou changement d’outil.
- Vérifications sur rendus synthétiques clair/sombre et fenêtres de 1050/1280 px, commandes non coupées, recadrage fonctionnel, historique actualisé, suite de tests existants et OCR. DPI Windows local : 125 % ; validation réelle à 150 % toujours à compléter.
- Version de test indépendante, sans installateur ni publication automatique. Aucune modification du traitement des captures, des flous ou des exports.

﻿## 0.19.1 — protection du flou dans les loupes et mises à jour au démarrage

- Correction d’un défaut reproduit par une mire synthétique : la loupe pouvait relire des pixels nets de l’image originale malgré un flou local ou un masque. Elle utilise désormais une source avec ces protections appliquées. Elle ne repeint plus les zones protégées sous son cercle, quel que soit l’ordre des annotations. Le correctif passe par le rendu partagé entre éditeur, PNG, partage et presse-papiers.
- Le flou d’arrière-plan reste un effet de présentation, avec des détails nets dans les loupes ; les protections locales restent prioritaires. Les projets .capture restent modifiables et contiennent l’image originale : partager un PNG pour transmettre un rendu aplati.
- Recherche des mises à jour à chaque démarrage, même après un contrôle le même jour, et lors d’une nouvelle ouverture quand l’application reste près de l’horloge. Une notification visible propose Installer ou Plus tard ; aucun téléchargement ni installation automatique sans confirmation. Le réglage de désactivation et les versions de test indépendantes sont respectés.
- Notification différée pendant une capture, un OCR, un redressement ou une vidéo. Application masquée : notification près de l’horloge, puis proposition à l’ouverture. Pas de prise de focus par la proposition.
- Tests : damier flouté et masque dans les loupes, deux ordres de calques, recouvrement, flou local combiné au fond, PNG et payloads Bitmap/PNG de presse-papiers. Le presse-papiers personnel n’est pas écrasé par ces tests.
- Mire asymétrique : centrage après glissement du cercle et changement de grossissement, vues à 100 % / 150 %, recadrage, dimensions PNG inchangées. Ces facteurs de vue ne sont pas un test de mise à l’échelle Windows. DPI Windows réellement exercés localement : 120 dpi (125 %). La matrice réelle 96/144 dpi reste à compléter sur des environnements configurés à 100 % et 150 %. scripts/test.ps1 -RequireDpiMatrix exige les deux valeurs et échoue si elles manquent.
- Contrôles de démarrage testés sans réseau : relances le même jour, notification visible, attente pendant capture, désactivation et absence de requêtes concurrentes. Aucune capture ni préférence n’est transmise lors de la recherche GitHub.

﻿## 0.19.0 — série de captures à assembler

- « Série de captures » dans la colonne de gauche et le menu Fichier. Ajouter des captures successives avec les modes Fenêtre, Zone libre ou Tous les écrans et le retardateur existant, sans remplacer le projet courant.
- Chaque prise revient au panneau de série ; annuler une prise conserve les captures précédentes. Pause masque le panneau et suspend l’ajout automatique : cliquer sur Série de captures pour reprendre.
- Miniatures, déplacement haut/bas, retrait, aperçu de l’image finale, assemblage vertical ou côte à côte et espacement de 0 à 100 pixels. Images centrées sur fond blanc, sans agrandissement ni réduction des sources dans le résultat final.
- Assembler ouvre une nouvelle fenêtre d’édition normale : annotations, copie, export PNG et sauvegarde de projet .capture disponibles. Les captures y sont intégrées à une seule image ; elles ne restent pas réorganisables après assemblage.
- Pas de plafond fixe en nombre de captures. Protections mémoire et dimensions : sources limitées à 80 millions de pixels cumulés et résultat à 48 millions, avec 32760 pixels maximum par côté. En cas de dépassement, les captures restent dans la liste pour être réorganisées ou retirées.
- Les captures intermédiaires restent uniquement en mémoire pendant la session. Fermeture avec confirmation ; quitter et mettre à jour exigent de terminer ou fermer la série. L’image finale utilise les mécanismes de projet/brouillon existants. Aucun envoi ni sauvegarde intermédiaire supplémentaire.
- Tests avec images synthétiques : ordre, dimensions, marges et couleurs, retrait, limite sans perte, ajout sans remplacer l’image ouverte, retour après annulation, assemblage final et aperçu.

﻿## 0.18.3 — ChatGPT et applications de partage personnalisées

- ChatGPT ajouté aux favoris rapides, avec son logo. Ouverture de l’application installée ; repli sur chatgpt.com si elle est absente.
- « Ajouter une application… » : recherche dans les applications installées ou choix d’un programme .exe / raccourci .lnk avec Parcourir le PC. Jusqu’à vingt raccourcis personnalisés, masquables et supprimables sans désinstaller les applications.
- Menu adapté à plusieurs lignes avec défilement pour les nombreux favoris. Logos intégrés pour Discord, WhatsApp et ChatGPT ; icône Windows pour les autres destinations quand elle est disponible.
- L’image est copiée, puis l’application s’ouvre : collage et envoi restent des actions de l’utilisateur. Aucun accès aux conversations ou contacts. Les chemins et identifiants d’applications restent dans les préférences locales.
- Vérifications : détection locale de ChatGPT sans lancement, migration des anciens favoris, sauvegarde/relecture des applications personnalisées, masquage préservé, validation des destinations et aperçu avec données synthétiques.

﻿## 0.18.2 — cadre vidéo modifiable

- Déplacer le cadre par son intérieur ; ajuster sa taille avec huit poignées sur les coins et les bords.
- Un simple clic à l’extérieur conserve la sélection. Glisser à l’extérieur ou choisir « Retracer » permet de créer un autre cadre.
- Flèches du clavier : déplacement de 1 pixel ; Maj+flèches : 10 pixels.
- Le dernier cadrage confirmé de chaque fenêtre est repris à la réouverture pendant la session, y compris après fermeture du panneau vidéo. Les dimensions sont ajustées à l’image si la fenêtre a rétréci ; confirmation toujours nécessaire.
- Même édition pour la zone fixe de l’écran. Annuler préserve le dernier cadrage confirmé.
- Mémorisation uniquement en mémoire : coordonnées et identifiant de fenêtre, sans nouvelle capture conservée sur disque ni transmission.
- Tests synthétiques : huit poignées, déplacement borné, clic extérieur, nouveau cadre, clavier, rappel et adaptation aux dimensions, aperçu du dialogue et tests vidéo existants.

﻿## 0.18.1 — cadrage explicite et panneau vidéo simplifié

- Remplacement de la détection automatique du contenu de Chrome par un cadrage visuel : sélectionner une fenêtre, tracer la partie à conserver et vérifier son aperçu. Fonctionne aussi pour les autres applications.
- Le cadre suit la fenêtre lorsqu’elle se déplace. Si sa taille change, l’enregistrement se met en attente, sans élargir automatiquement le cadre : retrouver la taille initiale ou arrêter puis refaire le cadrage.
- Deux onglets « Capture » et « Pointeur », avec commandes d’enregistrement et raccourcis visibles en permanence. Le bouton Enregistrer s’active après confirmation du cadrage.
- Aperçu du cadrage conservé uniquement en mémoire ; aucun envoi ni nouvelle conservation d’image.
- Tests synthétiques : déplacement sur plusieurs écrans, rejet du redimensionnement et des cadres hors limites, encodage MP4, pause/reprise, préservation des fichiers, vues claire et sombre.

﻿Capture Studio 0.16.0 — redresser et améliorer vos photos.

- Détection locale d'un contour rectangulaire et quatre coins ajustables pour la correction de perspective.
- Aperçu avant/après, rotation fine et quarts de tour, choix des proportions.
- Luminosité, contraste et saturation, avec proposition d'amélioration automatique.
- Fond automatique ou personnalisé, marge et ombre légère, ou aucun fond ajouté.
- Proposition après recadrage lorsqu'un contour incliné est détecté ; désactivable dans Paramètres.
- Résultat créé dans une nouvelle fenêtre, sans remplacer l'original. Les annotations du rendu sont intégrées aux pixels de cette copie.

La détection de contours n'est pas une reconnaissance sémantique de téléphone. Une photo peu contrastée ou un fond chargé peut demander un ajustement manuel des coins. Aucun envoi de photo à un service d'analyse n'est effectué.

L'installateur et l'exécutable ne sont pas encore signés Authenticode.

## 0.17.0 — version de test portable

- Zoom et déplacement dans la sélection des quatre coins, avec retour à la vue complète.
- Comparaison avec l’original dans le redressement.
- Aperçu de navigation limité en taille pendant le déplacement ; export en pleine résolution.
- Aide de navigation et intitulés contextuels plus clairs.
- Proposition de restauration des brouillons des fenêtres secondaires, avec copie de secours.
- Archive de test indépendante : session, préférences et brouillons séparés ; aucune mise à jour officielle installée depuis cette version.

## 0.17.1 — duplication rapide

Maintenez Alt puis glissez un élément pour créer une copie indépendante : flou local, texte, flèche, loupe, numéro ou autre annotation. Les réglages sont conservés et les numéros suivent la séquence. Un simple Alt+clic ne duplique pas. Ctrl+Z annule la duplication et le déplacement ensemble. Alt pressé pendant un déplacement déjà commencé désactive seulement l’aimantation.

## 0.18.0 — essai vidéo et pointeur de tuto

- Bouton « Vidéo tuto… » dans la colonne de gauche ; export MP4/H.264 avec les composants Media Foundation de Windows, sans dépendance téléchargée.
- Version vidéo sans son : maximum 20 images/s et 1920 pixels sur le grand côté, durée enregistrée limitée à dix minutes.
- Source : contenu de Chrome détecté à partir des limites du document accessible, fenêtre visible ou zone manuelle. Aucun accès au texte de la page, à l’adresse ou aux favoris pour déterminer le cadre. Si les limites ne sont pas disponibles, sélection manuelle nécessaire.
- La capture est effectuée sur l’écran : garder la fenêtre visible au premier plan. Attente automatique en cas de perte du premier plan, fenêtre réduite/hors écran ou recouvrement détecté. Cette détection de recouvrement reste partielle : vérifier la vidéo avant partage. Le cadre est revérifié après chaque capture ; une image dont le cadre a changé est écartée. Les changements de taille sont ajustés dans le format vidéo initial avec marges.
- Pointeur de tuto violet généré, halo, impulsions des clics et taille réglable ; option de curseur Windows. Il suit le pointeur du système et les événements souris Windows, y compris injectés ; les actions d’automatisation qui ne déplacent pas ce pointeur ne génèrent pas de trajet fictif. L’indicateur interne de Codex n’est pas récupéré.
- Décompte de trois secondes. Ctrl+Maj+F9 : pause/reprise ; Ctrl+Maj+F10 : arrêt et finalisation. Le panneau se réduit pendant la vidéo ; on peut le rouvrir par la barre des tâches. Si les raccourcis sont occupés, l’enregistrement ne démarre pas.
- Données : images en mémoire, MP4 temporaire dans le dossier de destination uniquement pendant l’encodage, puis remplacement du fichier de destination après finalisation réussie. Le fichier existant reste intact si l’enregistrement échoue. Un arrêt brutal du processus peut laisser un MP4 partiel dans ce dossier. Les clics sont observés uniquement pendant la session ; aucune liste de coordonnées ni aucun contenu de capture n’est transmis.
- Vérifications locales sur images synthétiques : MP4 encodé puis décodé par Windows, durée sans pauses/attentes, changement de cadre rejeté, fichier existant conservé en cas d’erreur, nettoyage des fichiers temporaires et aperçu du panneau. Détection du contenu de Chrome et capture réelle à valider sur les configurations de test.
