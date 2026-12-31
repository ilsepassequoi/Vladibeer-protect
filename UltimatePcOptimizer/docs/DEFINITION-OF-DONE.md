# Critères de livraison & Definition of Done (fiche 108)

Ce document définit ce que « terminé » signifie pour l'Ultimate PC Optimizer, et sert
de grille d'acceptation. Il est honnête sur l'écart entre le socle livré et le produit
complet des 108 fiches (voir [`STATUS.md`](STATUS.md) pour le détail fiche par fiche).

## 1. Portes de qualité (valables pour CHAQUE incrément)

Un incrément n'est « terminé » que si **tout** ce qui suit est vrai :

- [x] La solution compile en Release x64 (`dotnet build -p:EnableWindowsTargeting=true`)
      **sans erreur ni avertissement**.
- [x] Les tests du moteur passent (`dotnet test`) — **102 tests verts** à ce jour.
- [x] Toute logique ajoutée dans `Core` est couverte par des tests xUnit.
- [x] Aucune fonction n'est présentée comme opérationnelle si elle n'est pas
      implémentée et testée (règle de vérité, fiche 00).
- [x] Toute modification système est **réversible** (sauvegarde avant changement) ou,
      si elle ne l'est pas (suppression de fichiers), précédée d'une prévisualisation
      et d'une confirmation.
- [x] Toute valeur affichée provient d'une **source identifiée** ; une donnée absente
      est signalée, jamais inventée.
- [x] Principe de **moindre privilège** respecté ; aucune télémétrie.
- [x] Aucun artefact de build (.exe, bin/, obj/) n'est committé.

## 2. Livrables obligatoires (cahier des charges)

| Livrable | État |
|---|---|
| Sources du projet, scripts, instructions de compilation | ✅ (`src/`, `docs/BUILD.md`) |
| EXE Windows 11 64 bits réellement compilé | ✅ (`dotnet publish -r win-x64`, autonome, testé en CI de build) |
| Interface graphique complète (tableau de bord, audit, profils, monitoring) | ✅ pour les pages livrées ; pages « à venir » clairement marquées |
| Système de sauvegarde / journalisation / restauration | ✅ (sauvegarde par changement, restauration sélective, point de restauration, journal sans secrets) |
| Rapport avant/après | ✅ (rapport HTML sourcé + comparaison des constats entre audits) |
| Documentation utilisateur et technique | ✅ (`GUIDE-UTILISATEUR.md`, `ARCHITECTURE.md`, `BUILD.md`, `STATUS.md`) |
| Installateur / désinstallation maîtrisée | 🔲 à faire (MSIX ou WiX recommandé) |
| Signature de l'EXE | 🔲 à faire (quand un certificat est disponible) |

## 3. Définition de « terminé » pour une règle d'optimisation

Une règle est terminée quand elle :

1. déclare son id, sa version, son titre ;
2. est **conditionnelle** à l'état réel (ne propose rien si c'est déjà bon) ;
3. énonce effet attendu, risque, prérequis, élévation/redémarrage éventuels ;
4. fournit un **plan de retour arrière** (ou reste en procédure guidée si l'action ne
   peut pas être automatisée de façon sûre) ;
5. est **pure et testée** (évaluée sans machine physique via un inventaire simulé).

## 4. Ce qui reste explicitement hors du socle actuel

Ces éléments sont spécifiés mais demandent la machine Windows cible (GPU, pilotes,
capteurs, jeu en charge) pour être développés **et vérifiés** sans deviner :

- NVIDIA via NVAPI (profils par application, Reflex, gestion d'alimentation GPU) — F.
- Benchmarks reproductibles, frametime / 1 % low, détection de goulot sous charge — J.
- Réglages d'encodeur/NVENC appliqués dans OBS, charge GPU OBS — H.
- Détails radio Wi-Fi, carte réseau avancée — I.
- Installateur signé + chaîne de mise à jour vérifiée — B.

Ils ne seront marqués « terminés » qu'après implémentation **et** vérification sur la
machine cible, conformément à la règle de vérité.

## 5. Acceptation finale (produit complet)

Le produit sera « livrable » au sens plein quand, en plus des portes de qualité :

- l'installation, la mise à jour, la réparation et la désinstallation sont testées sur
  un Windows 11 propre (fiche 16) ;
- une matrice de compatibilité est vérifiée sur les builds Windows ciblés (fiches 15/104) ;
- l'optimiseur lui-même ne dégrade pas les performances au repos (fiche 105) ;
- chaque gain annoncé est appuyé par une mesure avant/après reproductible (fiche 03).
