# Chemin vers la sortie — Ultimate PC Optimizer

Document honnête et actionnable : ce qu'il reste précisément pour passer du
« cerveau testé » à une application que de vrais joueurs installent. À suivre
**sur une machine Windows 11** (ce dépôt est développé et compilé sous Linux
avec `-p:EnableWindowsTargeting=true` ; rien n'a encore été exécuté sous Windows).

Légende : ☐ à faire · ◐ commencé · ☑ fait et vérifié.

---

## Où on en est (résumé factuel)

- Moteur `Core` : **470 tests verts**, build **0 erreur / 0 avertissement**.
- ~64 fiches ✅, ~22 🟡 (logique faite + testée, couche Windows manquante), ~31 🔲.
- Toute la logique de décision est écrite et testée ; **aucune exécution réelle
  sous Windows** n'a encore eu lieu.

Le travail restant n'est donc pas surtout du code : c'est de l'**exécution,
du branchement et de la validation sur Windows**, plus l'empaquetage signé.

---

## Palier 1 — Code + logique démontrables ☑

Atteint. Rien à faire ici.

---

## Palier 2 — Alpha exécutable sur Windows (la vraie étape)

Prérequis : une machine **Windows 11**, le **SDK .NET 8**, et de préférence
Visual Studio 2022 ou `dotnet` en ligne de commande.

### 2.1 Premier lancement réel ☐
- ☐ `dotnet build UltimatePcOptimizer/UltimatePcOptimizer.sln` **sans**
  `EnableWindowsTargeting` (vrai build Windows).
- ☐ `dotnet run` sur le projet `App` : vérifier que la fenêtre WPF s'ouvre et
  que la navigation entre pages fonctionne.
- ☐ Vérifier que le premier lancement **ne modifie rien** (fiche 01, lecture seule).

### 2.2 Brancher les collecteurs réels (derrière les interfaces déjà en place) ☐
Chaque élément 🟡 ci-dessous a sa **logique testée** ; il manque la lecture réelle.
- ☐ Inventaire matériel complet (CPU/GPU/RAM/stockage/écrans) via WMI — vérifier
  sur du vrai matériel que les valeurs sont correctes et sourcées.
- ☐ `TuningCollector` : confirmer la lecture réelle des clés de registre
  (Game Mode, HAGS, effets visuels, confidentialité, Game DVR, plan d'alimentation, TRIM).
- ☐ Journal d'événements Windows → alimenter `EventLogAnalyzer` (fiche 27).
- ☐ Détection du média réseau (Ethernet/Wi-Fi) → `ConnectionMediumAdvisor` (82/83).
- ☐ Mesure réelle du débit montant → `UploadHeadroomAdvisor` / `SqmShaperAdvisor` (87/88/89).
- ☐ Prélèvement périodique de latence → `NetworkStabilityTracker` (90).
- ☐ Lecture du taux de scrutation souris → `MouseInputAdvisor`.
- ☐ Capteurs de température → `ThermalHeadroomAssessor`.
- ☐ Capacités de synchronisation adaptative (écran/pilote) → `AdaptiveSyncAdvisor`.
- ☐ Config du fichier d'échange → `PagefileAdvisor`.

### 2.3 Capture de performance (fiches 92–94) ☐
- ☐ Intégrer **PresentMon/ETW** pour capturer les frametimes réels et alimenter
  `FrametimeAnalyzer` + `FrametimeComparer` (l'analyse statistique est déjà testée).
- ☐ Vérifier la comparaison avant/après sur une vraie session de jeu.

### 2.4 Exécution des changements (déjà conçue et testée côté plan) ☐
- ☐ `SystemChangeExecutor` : appliquer réellement un changement de registre
  réversible + créer la sauvegarde, puis **restaurer** et vérifier le retour arrière.
- ☐ Point de restauration système avant chaque lot (fiche 100) sur une vraie machine.
- ☐ Processus assistant élevé séparé (fiche 10) pour les écritures HKLM/services,
  avec **une seule** invite UAC.
- ☐ Exécution de la suppression du nettoyage temp (fiche 29 — plan + garde-fou déjà testés).

### 2.5 Honnêteté de l'UI (fiche 00) ☐
- ☐ Vérifier que **toute** fonction non branchée est affichée « à venir » et
  jamais présentée comme opérationnelle.

**Fin du palier 2** : un·e joueur·se peut lancer l'app, voir un audit réel,
appliquer et annuler un réglage, sans surprise.

---

## Palier 3 — Prêt pour de vrais utilisateurs

### 3.1 Chaîne de confiance des mises à jour (fiche 16/17) ◐
- ☑ Décision de version (`UpdateChecker`), vérification d'intégrité SHA-256
  (`UpdateIntegrityVerifier`), validation du manifeste (`ReleaseManifestValidator`) — faits et testés.
- ☐ Téléchargement réel du paquet (côté Windows).
- ☐ **Signature Authenticode** du binaire + vérification de la signature.
- ☐ **Installeur** (MSIX recommandé) signé.

### 3.2 Validation et compatibilité ☐
- ☐ Validation en conditions réelles (fiche 70) sur plusieurs configs matérielles.
- ☐ Tests de compatibilité Windows 11 — éditions/builds (fiche 104).
- ☐ Tests de performance de l'outil lui-même (léger, non intrusif) (fiche 105).

### 3.3 Dépendances à toi (hors code)
- ☐ **Certificat de signature de code** (OV/EV) — achat/obtention.
- ☐ Machines ou VMs Windows de test.
- ☐ Décision de distribution (GitHub Releases, site, Microsoft Store…).

---

## Ce que la boucle automatique (sous Linux) peut / ne peut pas

**Peut** : enrichir la logique `Core` testable, les règles, les conseils, les
view-models, la documentation — tout ce qui ne dépend pas de l'exécution Windows.

**Ne peut pas** (depuis ce conteneur Linux) : lancer l'app WPF, exécuter WMI /
registre / P-Invoke, capturer des frames, mesurer le réseau réel, produire ou
signer un installeur, valider sur du vrai matériel. Ces points **exigent une
machine Windows**.

---

## Estimation honnête

- **Palier 2** : surtout du temps sur une machine Windows (quelques sessions de
  branchement + vérification ; le gros du code est déjà écrit et testé).
- **Palier 3** : dépend de l'obtention du certificat de signature et de l'accès
  à des machines de test — donc en partie de toi.

Pas de date inventée : elle dépend de l'accès Windows et du certificat, que je
n'ai pas ici.
