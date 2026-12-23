# Captures en série : stockage et transmissions

Depuis 0.24.0 — OCR webcam ponctuel : l’ouverture du module liste les caméras mais ne les active pas. Le bouton Activer ouvre uniquement le flux vidéo de la caméra choisie, sans microphone. Aperçu et image figée restent en mémoire ; la caméra est arrêtée avant la sélection OCR et lors de l’annulation/fermeture. L’image n’est pas ajoutée automatiquement à un projet ou à un brouillon. Seule la zone validée passe dans le moteur OCR Windows existant, avec son PNG et son texte temporaires sous `%TEMP%` supprimés dans un bloc finally (un arrêt brutal peut les laisser). Aucun upload, partage ou copie automatique n’est ajouté. Noms et identifiants des caméras ne sont ni enregistrés dans les préférences ni journalisés. Tests sur caméra simulée et texte synthétique ; aucun périphérique réel activé pendant les tests.

Depuis 0.24.0 — navigation : l’aperçu aplati de déplacement reste uniquement en mémoire, limité à 2048 pixels sur son plus grand côté, au plus un par éditeur. Il est invalidé après modification de l’image, du recadrage ou des annotations et libéré au remplacement de l’image ou à la fermeture de l’éditeur. Les protections de flou/masquage sont conservées dans cet aperçu ; le curseur n’est pas ajouté à l’export. La préférence booléenne `PanInertia` rejoint les réglages locaux existants, désactivée par défaut. Aucun stockage d’image supplémentaire ni transmission n’est ajouté.

Revue initiale du 11 décembre 2026, actualisée pour les sources et tests de la version 0.24.0. Le correctif DPI de 0.23.1 ne modifie aucun chemin de stockage, de copie ou de transmission ; ses tests n’ouvrent le menu OCR que sur une image synthétique, sans déclencher de capture d’écran ni de partage.

## Résultat et limites

Aucun envoi automatique de capture n’a été identifié dans les chemins examinés : prise, aperçu, série, assemblage, brouillons, OCR et recherche de mises à jour. À partir de 0.23.0, les prises intermédiaires disposent aussi d’une sauvegarde locale de récupération ; le résultat assemblé rejoint l’éditeur et son système de brouillons locaux.

Ce constat ne garantit pas qu’un fichier restera sur ce seul PC si l’utilisateur choisit un dossier synchronisé ou réseau. Capture Studio ne contrôle pas les agents de synchronisation, sauvegarde, presse-papiers tiers ou accès à distance installés sur Windows. Aucun trafic exhaustif du système n’a été enregistré pendant cette revue.

## Emplacements et conservation

| Étape | Emplacement | Conservation / sortie |
|---|---|---|
| Prises intermédiaires et aperçu de série | Mémoire et `%LOCALAPPDATA%\CaptureStudio\series\frame-<identifiant>.png`, avec `series.json` et sa copie `.bak` | Sauvegarde locale à chaque ajout, retrait, réorganisation et changement de réglage. Après interruption, reprise proposée au démarrage ou depuis Série. Pause et annulation conservent la série. Les images retirées peuvent rester dans la récupération jusqu’à sa fermeture. Assembler sauvegarde d’abord le résultat localement puis efface les PNG du journal ; fermer sans assembler demande confirmation puis les efface. Une suppression refusée garde la série ouverte avec un message. Pas de purge automatique d’une série interrompue non reprise. |
| Image assemblée | Mémoire d’un nouvel éditeur | L’image finale contient les pixels assemblés ; l’original ouvert dans l’autre éditeur est conservé. |
| Brouillons de l’image finale et des autres éditeurs | `%LOCALAPPDATA%\CaptureStudio\brouillon.capture` et `%LOCALAPPDATA%\CaptureStudio\fenetres\<identifiant>\brouillon.capture` | Sauvegarde toutes les cinq secondes lorsque l’éditeur est disponible et lors de la fermeture. Copie précédente `.bak` et fichier de travail `.tmp` pour écriture atomique. Brouillons conservés pour récupération, sans échéance automatique ; vider volontairement l’image écrit un état vide. |
| Projet enregistré | Chemin `.capture` choisi par l’utilisateur, copie précédente `.capture.bak` | Écriture dans un fichier temporaire au même endroit, synchronisation des données puis remplacement ; en cas d’échec avant remplacement, l’ancien projet reste intact. Contient l’image originale et les annotations modifiables. Conservé jusqu’à suppression par l’utilisateur. Un projet n’est pas un export anonymisé. |
| PNG exporté | Dossier choisi dans la boîte d’export ; dossier initial par défaut : `Images Windows\Capture Studio`, personnalisable | Fichier aplati conservé jusqu’à suppression. Le dossier Images peut être redirigé ou synchronisé par Windows. Aucun export PNG automatique des prises intermédiaires. |
| OCR | `%TEMP%\CaptureStudio-OCR-<identifiant>.png` et fichier `.txt` associé | Exécution locale du moteur OCR Windows ; nettoyage dans un bloc finally, y compris en cas d’erreur. Un arrêt brutal ou un refus de suppression peut laisser ces fichiers temporaires. Pas d’envoi à un service OCR. |
| Partage Windows explicite | `%TEMP%\CaptureStudio\Partages\Capture-<identifiant>.png` | Copie préparée seulement après demande de partage Windows. À chaque nouveau partage, suppression tentée des copies de plus d’un jour ; sans nouveau partage, pas de minuterie de purge. La destination choisie dans Windows reçoit le fichier. |

La version portable de test utilise le dossier séparé `CaptureStudio-Test` pour ses préférences et brouillons. Une mise à jour est refusée tant qu’une série reste ouverte ; elle demande la sauvegarde des documents avant redémarrage. L’installation et la désinstallation préservent les données utilisateur.

## Actions réseau et presse-papiers

- La recherche de mises à jour contacte l’API publique GitHub par HTTPS et télécharge, après confirmation, un installateur vérifié. Le code de requête ne joint ni capture, ni OCR, ni projet, ni préférences. GitHub reçoit les métadonnées réseau habituelles et la version de Capture Studio dans le User-Agent.
- Copier / Ctrl+C prépare les formats Bitmap et PNG localement. Depuis 0.22.0, les copies d’images portent également `CanUploadToCloudClipboard = 0`, le marqueur Windows demandant de ne pas synchroniser le contenu entre appareils. L’historique local du presse-papiers n’est pas désactivé. Les copies d’image des favoris de partage utilisent la même préparation.
- Discord, WhatsApp, ChatGPT et les favoris personnalisés : action explicite qui copie l’image puis ouvre la destination. L’utilisateur choisit la conversation et colle/envoie lui-même ; l’image n’est pas jointe à l’URL ou à la commande de lancement. L’application de destination et les outils tiers restent hors du contrôle de Capture Studio.
- Le partage Windows ouvre, sur demande, le panneau système et lui remet le fichier préparé. Son acheminement dépend ensuite de la destination choisie.
- Sauvegarder/exporter dans OneDrive, un autre dossier synchronisé ou un partage réseau peut transmettre le fichier via Windows ou un autre service, même sans bouton Partager. Cette limite empêche une garantie absolue « aucun fichier ne quitte ce PC avant Partager ».

Référence du marqueur de presse-papiers : [Microsoft — Cloud Clipboard and Clipboard History Formats](https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats#cloud-clipboard-and-clipboard-history-formats). Sa présence est vérifiée dans les données préparées ; aucune synchronisation réelle vers un compte cloud n’a été déclenchée pour les tests. Le texte copié depuis la fenêtre OCR suit les réglages Windows de copie de texte et n’est pas couvert par le marqueur ajouté aux images.

## Preuves et périmètre

Lecture de CaptureSeries.cs, MultiCapture.cs, Productivity.cs, ClearCapture.cs, OcrSelection.cs, NextVersion.cs, Sharing.cs, ShareApplications.cs, Updates.cs et des chemins d’installation/mise à jour. Recherche des appels HTTP dans les sources : requêtes GET du module de mise à jour, pas de chemin d’upload de capture trouvé.

VerifySeriesPrivacy injecte des images synthétiques, vérifie que les écritures des prises restent dans le sous-dossier local `series`, que l’original est inchangé, puis contrôle le brouillon final et l’effacement des PNG du journal après assemblage. VerifyDurableRecovery exerce une interruption de remplacement avec fichier verrouillé, la récupération après interruption/corruption avec ordre et réglages, et le nettoyage explicite. VerifyUiRefinements vérifie les formats de copie et le DWORD de refus de synchronisation cloud. VerifyLoupePrivacy contrôle que les protections restent dans le rendu Bitmap/PNG destiné au presse-papiers, sans écraser le presse-papiers personnel. VerifyOcrSelection exerce le moteur OCR local sur une mire synthétique.

Ces tests n’utilisent ni capture personnelle ni partage réel. Les chemins réseau, tous les fournisseurs de synchronisation et l’exécution sur une autre machine ne sont pas déclarés validés. Pour garder les fichiers sur ce seul PC, choisir un dossier local non synchronisé et tenir compte des autres logiciels qui ont accès aux fichiers ou au presse-papiers.
