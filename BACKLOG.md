# Améliorations à reprendre plus tard

## Version 0.23.0 — sauvegardes et récupération

Enregistrement atomique des projets avec copie précédente, récupération locale des séries interrompues (ordre et réglages) et navigation clavier Ctrl+Tab / Ctrl+Maj+Tab réalisés. Les tests exercent un véritable échec de remplacement avec fichier verrouillé, un journal corrompu et l’effacement explicite de la récupération.

La déclaration explicite de la cible .NET 4.8 permet de tester les événements de changement de DPI de Windows Forms. Les transitions 144/96 dpi simulées sont reçues et vérifiées, mais ne constituent pas une validation sur un écran réglé à 150 %. Les écrans locaux restent à 125 % ; ce dernier essai matériel reste ouvert.

La récupération des séries ajoute désormais des fichiers privés sous `%LOCALAPPDATA%\CaptureStudio\series`. Ils sont conservés après interruption et effacés après assemblage sauvegardé ou abandon confirmé. Les anciennes mentions « uniquement en mémoire » ci-dessous décrivent la version 0.22.0 ; PRIVACY.md et README.md portent le fonctionnement actuel.

## Passe autorisée le 11 décembre 2026 — version 0.22.0

OCR rendu visible, commandes déplacées dans Édition, accès commun aux Paramètres, champs et sous-menus harmonisés, noms des images dans les onglets et petites corrections d’aide vidéo réalisés. La réorganisation générale et les nouvelles fonctions vidéo restent différées jusqu’aux retours d’usage.

Contrôle des séries réalisé sur les sources et des images synthétiques, avec rapport dans PRIVACY.md. Prises intermédiaires en mémoire ; brouillon local après assemblage. Aucune transmission automatique de capture identifiée dans les chemins examinés. La garantie absolue de stockage sur un seul PC n’est pas déclarée acquise : exports vers dossiers synchronisés/réseau et logiciels tiers restent des limites. Le point correspondant ci-dessous reste donc ouvert. Un marqueur de refus de synchronisation cloud Windows est ajouté aux copies d’images ; pas de test réel de synchronisation sur un compte cloud.

## Confidentialité des captures en série — prochaine revue

Demande du 10 décembre 2026. Contrôle à effectuer lors de la prochaine revue ; aucune validation du comportement actuel n’est déduite de cette note.

**Critère attendu : les captures restent locales tant que l’utilisateur ne les partage pas explicitement lui-même.**

- [x] Relever où résident les prises intermédiaires et l’image assemblée : mémoire, fichiers temporaires, brouillons, projets et exports. Indiquer les chemins ou mécanismes réellement constatés, leur durée de conservation et leur devenir après annulation, fermeture, redémarrage ou mise à jour.
- [x] Examiner les actions susceptibles de transmettre du contenu hors du PC : capture, aperçu, assemblage, OCR, sauvegarde/export, copie dans le presse-papiers, partage et recherche de mises à jour. Distinguer une requête réseau sans image d’un transfert de capture.
- [x] Vérifier les destinations des fichiers et le presse-papiers : identifier les dossiers synchronisés ou emplacements réseau, ainsi que l’éventuelle synchronisation du presse-papiers par Windows. Distinguer les actions de Capture Studio de celles des services externes ; ne pas assimiler une sauvegarde dans un dossier synchronisé à une garantie de stockage uniquement local.
- [ ] Confirmer que toute transmission d’une capture exige une action explicite de partage, en précisant la destination et le contenu concerné. Signaler tout écart au critère attendu.
- [x] Appuyer le résultat sur le code et des essais avec des images synthétiques, sans transmettre de données personnelles. Rapporter la version, la date, les emplacements vérifiés, les actions testées et les limites de vérification ; ne pas déclarer conforme un scénario non vérifié.

## Interface — revue du 5 décembre 2026

Référence : version 0.21.1. L’utilisateur souhaite conserver ces propositions pour une prochaine passe, sans les implémenter maintenant et sans fabriquer de nouvelle version.

Conserver la direction actuelle, jugée claire : documents par onglets, outils nommés à gauche, réglages contextuels à droite, gris harmonisés et partage avec logos. Ne pas cacher davantage les outils ni alléger encore le menu Fichier sans retour d’usage justifiant ce changement.

### Prioritaires

- [x] Vidéo : adapter l’aide à la source choisie. En mode « zone fixe », ne pas indiquer que le cadre suit une fenêtre. Laisser au texte la hauteur nécessaire pour éviter les lignes coupées, notamment en fenêtre compacte.
- [x] Menus : améliorer le contraste des flèches de sous-menu en mode sombre, notamment dans Modifier (alignement et OCR).

### Ensuite

- [x] Harmoniser les champs et menus déroulants qui restent blancs en mode sombre, tout en conservant les interactions habituelles de Windows.
- [x] Maintenir un accès visible commun aux Paramètres dans les onglets Série et Vidéo, où le bouton de l’éditeur n’est plus présent.

### Finition

- [ ] Mieux répartir les réglages et l’aperçu de préparation vidéo : le contenu reste concentré à gauche dans une grande fenêtre. Préserver la lisibilité et l’accès aux commandes en fenêtre compacte.

### Validation de la prochaine passe

Recontrôler les états clair/sombre et les fenêtres de 1050 × 720 et 1280 × 860 avec des images fictives. Vérifier les aides pour chaque source vidéo, les sous-menus, l’accès aux paramètres et l’absence de texte tronqué.

La revue était manuelle, fondée sur la grille Impeccable adaptée à WinForms et sur des rendus synthétiques. Le détecteur Web n’a pas été exécuté. Navigation clavier, lecteur d’écran et mise à l’échelle Windows réelle à 150 % restent à vérifier séparément ; ils ne sont pas déclarés validés par cette revue.

Confidentialité : cette note ne contient ni capture personnelle, ni contenu OCR, ni préférence, ni chemin utilisateur. Aucun nouveau traitement ou envoi de données n’est prévu par son enregistrement.
