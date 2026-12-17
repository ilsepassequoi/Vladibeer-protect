# Ultimate PC Optimizer

Optimiseur Windows 11 sérieux, honnête et réversible, pour le jeu compétitif et le
streaming. Application de bureau **C# / .NET 8 / WPF**, conforme au cahier des
charges (108 fiches) : un audit en lecture seule, un moteur de recommandations
explicable, et **aucune modification sans validation ni sauvegarde**.

> **Promesse honnête.** Le logiciel ne promet **jamais** un nombre de FPS. Il mesure
> l'état réel, propose des changements traçables, les applique seulement après votre
> accord, et sait les annuler. Pas de tweak placebo, pas de score global opaque.

---

## État de cette version (v0.1 — socle fonctionnel)

Cette première livraison est un **socle complet et compilable**, pas le produit
intégral des 108 fiches. Ce qui fonctionne de bout en bout :

| Domaine | État | Fiches |
|---|---|---|
| Architecture modulaire (UI / Core / collecte / règles / exécution / journal / sauvegarde) | ✅ | 09, 10, 11 |
| Audit matériel/logiciel **en lecture seule** (CPU, GPU, RAM, stockage, écrans, carte mère, logiciels, démarrage) | ✅ | 18–24, 31 |
| Moteur de règles versionné + détection de conflits | ✅ | 12 |
| Recommandations traçables (effet, risque, prérequis, retour arrière) | ✅ | 28 |
| Sauvegarde avant changement + restauration sélective | ✅ | 99, 101 |
| Exécuteur de changement **typé et réversible** (registre) | ✅ | 09, 10 |
| Journalisation sans secrets | ✅ | 14 |
| Rapport d'audit HTML exportable, chaque valeur sourcée | ✅ | 18, 98 |
| Interface sombre, accessible, navigation, profils (fiche 02) | ✅ | 05, 06, 07, 08 |
| Tests unitaires du moteur (12, verts) | ✅ | 103 |
| Modules NVIDIA / Réseau / Streaming / Monitoring / Benchmarks | 🔲 spécifiés, non implémentés (affichés honnêtement comme « à venir ») | 40–97 |
| Installateur signé, mises à jour | 🔲 à faire | 16, 17 |

Voir [`docs/STATUS.md`](docs/STATUS.md) pour le détail fiche par fiche.

---

## Démarrage rapide

```bash
# Compiler + tester le cœur (multiplateforme)
dotnet test

# Lancer l'application (sous Windows 11)
dotnet run --project src/UltimatePcOptimizer.App

# Produire l'EXE autonome Windows 64 bits
dotnet publish src/UltimatePcOptimizer.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Détails complets : [`docs/BUILD.md`](docs/BUILD.md) · Conception : [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md)

## Structure

```
src/
  UltimatePcOptimizer.Core/                 Modèles, moteur de règles, audit, rapport (testable partout)
  UltimatePcOptimizer.SystemInsight.Windows/ Collecte WMI/registre/API Windows (Windows uniquement)
  UltimatePcOptimizer.App/                  Application WPF (interface, profils, pages)
tests/
  UltimatePcOptimizer.Core.Tests/           Tests xUnit du cœur
```

## Principes de conception (non négociables)

- **Lecture seule par défaut** — le premier lancement ne modifie rien (fiche 01).
- **Moindre privilège** — l'UI tourne en utilisateur standard ; l'élévation est
  demandée uniquement au moment d'une opération qui l'exige (fiche 10).
- **Réversibilité** — chaque changement capture la valeur précédente avant d'être
  appliqué, et peut être restauré individuellement (fiches 99/101).
- **Vérité** — aucune fonctionnalité n'est présentée comme opérationnelle si elle
  n'est pas implémentée et testée (fiche 00).
