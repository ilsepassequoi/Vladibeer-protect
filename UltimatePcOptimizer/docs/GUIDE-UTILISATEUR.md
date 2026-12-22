# Guide utilisateur — Ultimate PC Optimizer

Ce guide décrit **ce que le logiciel fait réellement aujourd'hui**. Les fonctions
encore en développement sont marquées « à venir » dans l'application et ne sont pas
décrites ici comme opérationnelles (règle de vérité, fiche 00).

## En deux phrases

Ultimate PC Optimizer analyse votre PC Windows 11 **sans rien modifier**, puis vous
propose des réglages **clairs, réversibles et à valider**. Il ne promet jamais un
nombre de FPS : il met en avant des améliorations mesurables et vous laisse décider.

## Sécurité : ce que le logiciel s'interdit

- **Lecture seule au départ.** Le diagnostic ne change aucun paramètre.
- **Rien sans votre accord.** Un changement n'est appliqué que si vous le cochez et
  confirmez.
- **Toujours réversible.** Avant chaque modification, la valeur précédente est
  sauvegardée ; vous pouvez la restaurer. Avant un lot de changements, un **point de
  restauration système** est créé quand c'est possible.
- **Moindre privilège.** L'application tourne en utilisateur standard ; elle ne
  demande les droits administrateur qu'au moment précis où une action l'exige.
- **Pas de télémétrie.** Les données restent sur votre machine.

## Les pages

### Accueil
Vue d'ensemble honnête : date du dernier audit, nombre de constats et de
recommandations. **Aucun « score global »** : un chiffre unique ne veut rien dire.

### Diagnostic
Le cœur de l'outil.
1. Choisissez un **profil** : Usage général, Compétition, Streaming, ou Mixte.
2. Cliquez **Lancer l'audit** (lecture seule).
3. Lisez les **Constats** (classés : Confirmé / Probable / À vérifier / Normal) et les
   **Recommandations**. Chaque recommandation indique l'effet attendu, le risque, si
   un redémarrage ou des droits admin sont nécessaires, et **comment l'annuler**.
4. Pour chaque recommandation vous pouvez :
   - **Appliquer** : la cocher, puis cliquer « Appliquer la sélection ».
   - **Exclure du plan** : la mettre de côté. Le constat reste visible ; votre choix
     est mémorisé pour les prochains audits.
5. **Exporter le rapport** produit un fichier HTML hors-ligne, chaque valeur citant sa
   source.
6. Après chaque audit, une ligne compare au précédent (constats résolus / nouveaux).
   C'est une comparaison des constats, **pas** une preuve de gain de FPS.

Certaines recommandations sont en **« procédure guidée »** : l'application ne peut pas
les appliquer elle-même (ex. régler la fréquence de l'écran, choisir un encodeur dans
OBS) et vous explique les étapes plutôt que de simuler une action.

### Réseau
Mesure **latence, gigue, pertes et DNS** vers des serveurs identifiés, avec une méthode
affichée. Le bouton **Test bufferbloat** compare la latence à vide et sous charge et
donne une note (A→F) : une mauvaise note explique des à-coups en jeu pendant un
téléchargement ou un stream. Rien n'est modifié ; l'aide au routeur reste guidée.

### Monitoring
Échantillonne **CPU et mémoire** en direct (moyenne et pic). Des **alertes**
apparaissent uniquement sur des conditions soutenues (pas sur un simple pic).

### Matériel
Liste les **processus** les plus gourmands (par mémoire, avec un échantillon CPU), les
**services**, et les **jeux détectés**. Strictement en lecture seule : aucun processus
n'est tué, aucun service désactivé.

### Sauvegardes
Historique des valeurs sauvegardées avant chaque changement, pour une **restauration
sélective** (annuler une seule modification).

## Questions fréquentes

**Pourquoi aucun gain de FPS garanti ?** Les performances dépendent du matériel, des
pilotes, du jeu, de la scène, du refroidissement et de la connexion. Le logiciel
améliore ce qui est mesurablement améliorable et reste honnête sur le reste.

**Pourquoi certaines pages disent « à venir » ?** Elles sont spécifiées mais pas encore
développées et testées. Conformément à la règle de vérité, elles ne sont pas présentées
comme opérationnelles tant qu'elles ne le sont pas.

**Un changement m'a dérangé, comment revenir en arrière ?** Page **Sauvegardes** pour
restaurer la valeur concernée, ou le **point de restauration système** créé avant le
lot. Les suppressions de fichiers temporaires sont, elles, précédées d'une
prévisualisation et d'une confirmation car elles ne sont pas réversibles.

**Où sont stockées mes données ?** Localement, dans votre dossier de données
d'application (`%LOCALAPPDATA%\UltimatePcOptimizer`) : journaux, sauvegardes, historique
d'audits et préférences. Rien n'est envoyé sur Internet.

## Installation et lancement

Voir [`BUILD.md`](BUILD.md). En résumé : ouvrez la solution dans Visual Studio 2022 et
lancez `UltimatePcOptimizer.App`, ou produisez l'EXE autonome avec `dotnet publish`.
