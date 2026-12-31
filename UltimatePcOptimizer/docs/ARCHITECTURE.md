# Architecture

Le cahier des charges (fiche 09) impose de séparer **UI, logique métier, collecte
système, moteur de recommandations, exécution des changements, journalisation et
stockage local**, et d'isoler les sources de données derrière des interfaces pour
pouvoir tester **sans machine physique**. C'est exactement ce découpage.

```
┌─────────────────────────────────────────────────────────────┐
│  UltimatePcOptimizer.App  (WPF, Windows)                      │
│  Fenêtre + navigation, profils, pages, thème sombre           │
│  MVVM : ViewModels ⇄ Vues (DataTemplates)                     │
│  Racine de composition : câble les implémentations concrètes  │
└───────────────┬───────────────────────────────┬──────────────┘
                │ dépend de (interfaces)         │ dépend de (interfaces)
                ▼                                ▼
┌───────────────────────────────┐   ┌──────────────────────────────────────┐
│  UltimatePcOptimizer.Core      │   │  UltimatePcOptimizer.SystemInsight.   │
│  (multiplateforme, testable)   │   │  Windows  (Windows uniquement)         │
│                                │   │                                        │
│  Models/      modèles sourcés  │   │  WindowsInventoryProvider              │
│  Rules/       moteur + règles  │◄──┤    (WMI/CIM, registre, user32)         │
│  Diagnostics/ AuditService     │   │  RegistryChangeExecutor                │
│  Backup/      sauvegarde JSON  │   │    (changement typé + sauvegarde)      │
│  Reporting/   rapport HTML     │   │  Collectors/ (CPU, GPU, écrans, …)     │
│  Logging/     journal          │   └──────────────────────────────────────┘
│  Abstractions/ interfaces ─────┼── ISystemInventoryProvider, IChangeExecutor
└────────────────────────────────┘
```

## Pourquoi ce découpage

- **Testabilité (fiche 09/103).** Tout le moteur (règles, audit, conflits, rapport,
  sauvegarde) vit dans `Core`, sans dépendance Windows, et tourne en CI Linux.
  Les tests injectent un `FakeInventoryProvider` au lieu d'une vraie machine.
- **Moindre privilège (fiche 10).** L'UI tourne en `asInvoker` (voir `app.manifest`).
  Les écritures système passent par `IChangeExecutor`, qui reçoit des changements
  **typés** (`PlannedChange`) — jamais une commande shell construite à partir de
  texte (fiche 09). L'élévation n'est demandée qu'au besoin.
- **Vérité des données (fiche 11/18).** Chaque valeur est un `SourcedValue<T>` qui
  porte sa source, son horodatage et sa fiabilité. Une donnée absente est marquée
  `Unavailable` et ajoutée aux « notes de collecte » — jamais inventée.

## Flux d'un audit (fiches 18 → 28)

1. `AuditService.RunAsync(scenario)` appelle `ISystemInventoryProvider.CollectAsync`
   (lecture seule, asynchrone, annulable, rapporte sa progression — fiche 13).
2. Le `RuleEngine` évalue chaque `IOptimizationRule` sur l'inventaire + le scénario.
   Chaque règle est pure, versionnée, et dit pourquoi elle ne s'applique pas plutôt
   que de masquer le contrôle (fiche 12).
3. Les recommandations en conflit (même clé, valeurs différentes) deviennent des
   constats « à vérifier » (fiche 12).
4. Le résultat est un `AuditReport` : constats classés (confirmé / probable /
   à vérifier / normal) + plan à valider. **Rien n'est appliqué** (fiche 01/28).

## Flux d'un changement (fiches 99 → 101)

1. L'utilisateur coche des recommandations et confirme.
2. `RegistryChangeExecutor` lit la valeur actuelle, la **sauvegarde** (`IBackupStore`)
   avant toute écriture, puis applique le changement typé.
3. Chaque changement renvoie un `ChangeResult` (appliqué / déjà conforme / refusé /
   non supporté / échec — fiche 14) et un jeton de sauvegarde.
4. `RestoreAsync(token)` rétablit une modification précise (restauration sélective).

## Ajouter une règle

1. Implémenter `IOptimizationRule` dans `Core/Rules/Catalog/`.
2. L'ajouter à `RuleCatalog.Default()`.
3. Écrire un test dans `tests/` (le `FakeInventoryProvider` suffit).

Aucun autre point du code n'a besoin de changer : le moteur la découvre, l'ordonne
et l'exécute. C'est le point d'extension principal pour couvrir les fiches 29–97.
