# Capture Studio

Outil Windows de capture et d'annotation pour préparer des tutoriels : capture de zone, de fenêtre ou de l'écran, retardateur, flèches, numéros, texte, loupes circulaires, surlignage, masques et flou local.

## Module OCR webcam

Dans **Extraire le texte ▾ → Depuis la webcam…**, choisir une caméra puis cliquer sur **Activer la caméra**. Cadrer le document, cliquer sur **Figer l’image**, puis sélectionner une zone ou toute l’image pour l’OCR local. La caméra est arrêtée avant cette sélection et à l’annulation ; aucun microphone ni lecture continue n’est utilisé. La capture déjà ouverte est conservée. Windows doit autoriser l’accès à la caméra aux applications de bureau. Les tests utilisent une caméra simulée ; la compatibilité avec une vraie webcam reste à valider.

## Installer

Télécharger **CaptureStudio-Setup-0.24.0.exe** depuis [la dernière version](https://github.com/nferon/capture-studio/releases/latest). L’installateur demande à l’application de sauvegarder ses projets puis de quitter proprement. Annuler une sauvegarde annule l’installation. Les versions antérieures à 0.15.1 doivent être quittées manuellement via l’icône près de l’horloge une dernière fois.

L'installation se fait pour l'utilisateur courant dans `%LOCALAPPDATA%\Programs\CaptureStudio`, sans droits administrateur. Un raccourci est créé dans le menu Démarrer. Les réglages et brouillons sont conservés séparément dans `%LOCALAPPDATA%\CaptureStudio`. Les fichiers `.capture` enregistrés par l'utilisateur ne sont pas déplacés.

Windows 10/11 et .NET Framework 4.8 sont requis. L'OCR nécessite les composants OCR Windows et une langue prise en charge installée. Le paquet et l'installateur ne sont pas signés Authenticode à ce stade.

## Notes de version

Consulter [les nouveautés et les téléchargements](https://github.com/nferon/capture-studio/releases) ou [l’historique complet](RELEASE_NOTES.md). Dans l’application : **Paramètres → Apparence → Notes de version**.

## Mises à jour

- Paramètres (roue dentée en bas à gauche) > Apparence > Rechercher les mises à jour.
- Vérification discrète à chaque démarrage ; désactivable dans Paramètres.
- L'application vérifie les versions stables du dépôt `nferon/capture-studio`.
- Après accord, l'installateur est téléchargé en HTTPS et son SHA-256 est comparé à l'empreinte fournie par l'API GitHub.
- Les captures ouvertes non enregistrées doivent être sauvegardées en projets avant le redémarrage. Annuler une sauvegarde annule la procédure de mise à jour.
- L'installateur attend la sortie de l'application, refuse d'écraser une instance encore active et redémarre Capture Studio après la mise à jour.

La vérification de téléchargement ne remplace pas une signature Authenticode. Aucun identifiant GitHub n'est nécessaire pour rechercher ou télécharger les versions publiques. La vérification contacte GitHub et lui transmet les informations réseau habituelles d'une requête HTTPS.

## Utiliser

- **Extraire le texte ▾** : OCR local, avec sélection dans l’image ou sur l’écran, ou extraction de toute l’image. La sélection sur l’écran fonctionne aussi sans image ouverte.
- **Édition** : sélectionner, aligner, rétablir le cadrage ou vider l’image. Les Paramètres restent accessibles en bas à gauche dans l’éditeur, Série et Vidéo.
- **Ouvrir / Ctrl+O** : PNG, JPEG, BMP et projets `.capture`.
- **Ctrl+S** : enregistrer le projet modifiable.
- **Alt+Maj+S** ou **Ctrl+Maj+S** : exporter un PNG. Un autre logiciel peut réserver l'une de ces combinaisons.
- **Ctrl+A / Ctrl+C / Ctrl+V** : sélectionner l'image, copier le rendu, importer depuis le presse-papiers.
- **+ / Ctrl+N** : nouvel onglet. Un nouveau lancement ouvre aussi un onglet. **Ctrl+W** ferme le document ; le menu contextuel permet de le détacher dans une fenêtre séparée.
- **Molette** : zoom ; **Espace + glisser** ou **clic molette maintenu** : déplacer la vue.
- **Édition > Vider l’image** : remettre uniquement cet éditeur à vide.

En mode Fenêtre, sélectionner d'abord la fenêtre : le retardateur démarre ensuite. Il est possible de capturer Capture Studio lui-même et d'ouvrir son menu pendant le décompte.

L'OCR propose une sélection dans l'image ouverte ou sur l'écran, ainsi que l'extraction de toute l'image. Les traitements OCR utilisent le moteur Windows local. Le partage propose des tuiles Discord/WhatsApp qui copient le rendu puis ouvrent l'application ; sélectionner ensuite une conversation et coller avec Ctrl+V. Aucun accès aux contacts n'est intégré.

Impr. écran nécessite que Capture Studio reste actif près de l'horloge et que la touche ne soit pas déjà réservée à un autre outil. Son activation dans Windows reste un choix de l'utilisateur.

## Compiler et tester

Sous Windows, avec PowerShell, .NET Framework 4.8 et les métadonnées WinRT du système :

```powershell
.\build.ps1 -OutputDirectory .\dist
.\scripts\test.ps1
# Facultatif : test OCR réel si les composants et langues OCR sont installés
.\scripts\test.ps1 -IncludeOcr
# Installateur avec Inno Setup 6
.\scripts\package.ps1
```

Le workflow manuel **Build and release** compile, teste, construit et vérifie l'installateur, puis publie les fichiers de la version déclarée dans `VersionInfo.cs`. Augmenter cette version avant une nouvelle publication. Les archives ne contiennent pas les données personnelles, captures ou brouillons de développement.

## Logos et droits

Les logos Discord, WhatsApp et OpenAI / ChatGPT proviennent de [Simple Icons](https://github.com/simple-icons/simple-icons). Leurs sources et la licence associée sont conservées dans `assets/`. Ils identifient les applications de destination ; Capture Studio n'est pas affilié à ces services.

La licence des sources de Capture Studio reste à définir par l'auteur. Leur publication ne constitue pas, à elle seule, l'octroi d'une licence de réutilisation.

Les projets enregistrés lors d'une mise à jour sont rouverts après le redémarrage automatique. Les tests couvrent cette reprise ainsi que l'installation, la réinstallation et la désinstallation en préservant les données utilisateur.

Le test facultatif -IncludeNetwork télécharge l'installateur de la dernière version publique et vérifie son SHA-256 sans l'exécuter. Il nécessite un accès réseau et une version déjà publiée.

À partir de la version 0.15.1, l’installateur inclut un processus de demande de fermeture. Il ne termine jamais une application de force, respecte l’annulation, attend la fin réelle du processus et vérifie à nouveau qu’aucune instance ne reste active avant de modifier les fichiers. Les échanges temporaires ne contiennent qu’un identifiant aléatoire et un statut de fermeture, jamais une image ou du texte OCR.

## Redresser et améliorer une photo

Le bouton **Redresser** sur la seconde ligne ouvre un aperçu avant/après. La détection locale propose un contour rectangulaire : ajuster ses quatre coins autour du téléphone, d’un écran ou d’un document. La correction de perspective remet ce contour de face. Les proportions sont estimées par défaut ; des formats portrait et paysage peuvent être choisis. Cette première détection analyse des bords, pas l’identité sémantique d’un objet : un fond chargé ou un contour peu contrasté peut nécessiter une sélection manuelle.

Luminosité, contraste et saturation sont réglables. Le bouton d’amélioration automatique propose des réglages de lumière. Rotation fine et quarts de tour sont disponibles. Un fond de couleur automatique ou personnalisée, une marge et une ombre légère peuvent être ajoutés ; aucun fond peut aussi être choisi.

La validation crée une **nouvelle image dans un autre onglet**, en conservant l’original et son projet. Les annotations déjà présentes font partie du rendu de la copie corrigée et y sont donc intégrées aux pixels ; elles restent modifiables dans la fenêtre d’origine. Annuler ne remplace pas l’image.

Après un recadrage, une proposition peut s’ouvrir lorsqu’un contour incliné est détecté avec une qualité suffisante. Cette proposition est désactivable dans Paramètres. Les images et aperçus restent en mémoire pendant ces traitements locaux ; ils ne sont envoyés à aucun service d’analyse. Les tests publics utilisent uniquement des images synthétiques.

## Version de test 0.17

- Navigation : Espace + glisser ou bouton central, zoom sous le pointeur. Aperçu de déplacement limité à 2048 pixels ; export conservé en pleine résolution.
- Redressement : zoom sur les coins, déplacement, bouton Ajuster et comparaison avec l’original.
- Réglages contextuels et aide de navigation plus explicites.
- Restauration proposée pour les brouillons de toutes les fenêtres, avec lecture de la copie de secours si nécessaire. Les fichiers restent locaux.
- `scripts/package-test.ps1` fabrique une archive portable avec une liste fermée de fichiers. Le marqueur `test-build.txt` sépare la session, les réglages et les brouillons de la version installée, sans mise à jour automatique ni activation automatique d’Impr. écran.

## Essai vidéo 0.18.2

Ouvrir **Vidéo tuto…**, choisir une source, les effets de souris et un emplacement MP4, puis cliquer sur **Enregistrer (3 s)**. Garder la fenêtre à filmer au premier plan. **Ctrl+Maj+F9** met en pause ou reprend ; **Ctrl+Maj+F10** arrête et enregistre. La fenêtre principale se réduit pendant la prise. Une petite commande Pause/Arrêter apparaît hors de la zone filmée si la place le permet ; sinon elle reste réduite dans la barre des tâches. Les raccourcis restent disponibles.

L’essai est sans son, limité à dix minutes, vingt images/s maximum et 1920 pixels sur le grand côté. Choisir **Une partie d’une fenêtre**, sélectionner Chrome puis **Choisir le cadrage…** : tracer la partie de la page à garder, sous les barres à exclure, et confirmer. Un aperçu permet de vérifier le résultat avant de démarrer. Pour modifier le cadre : glisser à l’intérieur pour le déplacer, utiliser les huit poignées pour le redimensionner, ou les flèches du clavier pour le décaler au pixel près (Maj : 10 pixels). Le dernier cadrage confirmé par fenêtre est repris pendant la session ; Annuler le préserve. « Retracer » ou un glissement à l’extérieur permet de recommencer. Le cadre suit les déplacements de la fenêtre ; en cas de redimensionnement, la vidéo se met en attente : retrouver la taille initiale ou arrêter puis refaire le cadrage. Les modes **Fenêtre entière** et **Zone fixe de l’écran** restent disponibles. Les onglets **Capture** et **Pointeur** séparent les réglages, les commandes d’enregistrement restant visibles. La capture repose sur la zone visible à l’écran : vérifier la vidéo avant partage. Le repère violet est généré à partir du pointeur système, sans récupérer l’indicateur interne de Codex. Les actions d’automatisation sans déplacement du pointeur système ne créent pas de déplacement du repère.

## Partages rapides personnalisés

Dans **Partager → Choisir les favoris / Ajouter une application**, cocher ChatGPT ou choisir **Ajouter une application…**. Rechercher une application installée ou utiliser **Parcourir le PC…** pour un programme .exe ou un raccourci .lnk. Enregistrer pour retrouver ces destinations dans le menu. « Retirer ce raccourci » enlève uniquement le favori de Capture Studio, sans désinstaller l’application.

L’image est copiée dans le presse-papiers, puis l’application est ouverte : coller avec Ctrl+V et choisir soi-même la conversation et l’envoi. ChatGPT utilise l’application installée portant ce nom ; si elle n’est pas trouvée, le site chatgpt.com est ouvert. Aucun contenu n’est inséré dans le lien ni envoyé automatiquement. Les noms et chemins des applications choisies sont conservés uniquement dans les préférences locales.

## Série de captures

Cliquer sur **Série** en haut pour ouvrir son onglet. Choisir **Fenêtre** ou **Zone libre**, régler le délai si besoin, puis **Ajouter une capture** autant de fois que nécessaire. Chaque prise est ajoutée à la liste sans remplacer l’image déjà ouverte. **Pause** masque le panneau et suspend la collecte ; cliquer sur **Série** pour reprendre.

Les flèches changent l’ordre, **Retirer** supprime une capture de la série. Choisir un assemblage vertical ou côte à côte et l’espacement, puis **Assembler**. Le résultat s’ouvre dans un nouvel éditeur pour l’annoter, le copier, l’exporter ou enregistrer un projet. Les captures sont fusionnées dans cette image ; l’ordre n’est plus modifiable après assemblage.

La série est sauvegardée automatiquement dans le dossier local `%LOCALAPPDATA%\CaptureStudio\series`, avec son ordre et ses réglages. Après interruption, la reprise est proposée au démarrage ; cliquer sur Série permet aussi de la retrouver. Pause et annulation conservent cette sauvegarde. Assembler conserve d’abord le résultat dans un brouillon local puis efface le journal brut ; fermer sans assembler demande confirmation et efface les PNG de récupération. Les prises retirées peuvent subsister dans ce journal jusqu’à sa fermeture. Le nombre de prises n’est pas fixé ; les limites de mémoire et de dimensions restent applicables. Aucun envoi de ces prises n’est ajouté.

**Ctrl+Tab / Ctrl+Maj+Tab** passe au document suivant/précédent sans sélectionner le bouton « + ». **Ctrl+W** ferme le document actif. Les projets sont enregistrés par remplacement après écriture complète, avec la version précédente dans un fichier `.capture.bak`.

## Vérifications du rendu et des mises à jour

Les loupes respectent les **flous locaux et les masques**, dans l’éditeur et le rendu PNG utilisé pour les copies et partages. Le flou d’arrière-plan est un effet de présentation distinct. Un projet .capture garde l’original pour permettre les modifications : utiliser un PNG pour partager une image aplatie.

Les tests VerifyLoupePrivacy et VerifyLoupeCenter utilisent uniquement des mires synthétiques. Ils vérifient les pixels du rendu, le PNG, les formats Bitmap et PNG préparés pour le presse-papiers, le déplacement de la loupe, ses grossissements et le recadrage. Ils ne remplacent pas le presse-papiers système et ne collent pas d’image dans une application externe.

Le test distingue **zoom de la vue** et **DPI Windows réel**. Le paramètre scripts/test.ps1 -RequireDpiMatrix exige des fenêtres effectivement exercées à 96 et 144 dpi, sans modifier les réglages Windows ; en leur absence, il échoue au lieu d’annoncer une validation complète. Les essais locaux de cette version ont exercé Windows à 120 dpi et les vues à 100 % / 150 %.

La recherche automatique de mises à jour se fait à chaque démarrage si l’option correspondante est cochée. Une version disponible affiche une proposition non bloquante ou une notification près de l’horloge. Installer reste une action à confirmer. Sans nouveauté ou hors connexion, le démarrage reste silencieux.

Méthode retenue, sans installation de skill : [TDD de Matt Pocock](https://github.com/mattpocock/skills/blob/main/skills/engineering/tdd/SKILL.md) pour reproduire l’échec avant correction et contrôler les sorties ; [Ponytail](https://github.com/DietrichGebert/ponytail) pour corriger la lecture de la loupe sans réécrire la capture ; [Impeccable](https://github.com/pbakaus/impeccable) pour clarifier la différence entre zoom de vue et grossissement, en conservant les conventions WinForms existantes.

## Interface 0.22.0

Les documents, séries et préparations vidéo s’ouvrent dans des onglets. Changer d’onglet conserve les images, annotations et historiques. Le menu contextuel d’un onglet d’image permet de le détacher pour un second écran. La fermeture d’un document modifié demande confirmation ; quitter ferme toutes les fenêtres après ces confirmations.

Fichier regroupe l’ouverture, la sauvegarde, l’export et la fermeture. Modifier regroupe les sélections, l’alignement, l’OCR et la remise à zéro. Les outils restent à gauche et les réglages de la sélection en priorité à droite. Les paramètres sont accessibles en bas à gauche ou avec Ctrl+virgule, en quatre sections : Apparence, Captures, Windows et Fichiers. Le choix du thème est immédiatement visible ; Annuler rétablit le thème précédent.

Les onglets d’images importées portent leur nom de fichier, avec une infobulle pour les noms longs. Les séries disposent d’une récupération locale à partir de la version 0.23.0 ; l’image finale utilise les brouillons locaux de l’éditeur. Les tests de l’interface utilisent uniquement des documents synthétiques.

La revue des emplacements de stockage et des transmissions est détaillée dans [PRIVACY.md](PRIVACY.md). Aucun envoi automatique de capture n’a été identifié dans les chemins examinés. Les copies d’images demandent à Windows de ne pas les synchroniser par le presse-papiers cloud. Un dossier d’export synchronisé ou réseau peut néanmoins transmettre les fichiers via un service externe ; choisir un dossier local non synchronisé pour les garder sur ce seul PC.
