# État d'avancement vis-à-vis du cahier des charges (108 fiches)

Légende : ✅ implémenté et testé · 🟡 socle présent, à compléter · 🔲 spécifié, pas
encore implémenté (affiché honnêtement comme « à venir » dans l'UI, fiche 00).

Cette v0.1 vise **un socle vrai et compilable**, pas la couverture complète. Le but
était de livrer une base saine sur laquelle chaque module restant s'ajoute via un
seul point d'extension (une règle + une page), sans refondre l'architecture.

## A. Vision produit et expérience utilisateur (1–8)
| Fiche | Sujet | État |
|---|---|---|
| 01 | Vision / lecture seule au 1er lancement | ✅ |
| 02 | Public cible et scénarios (profils) | ✅ (sélecteur de profil) |
| 03 | Principes de performance mesurable | 🟡 (séparation mesuré/estimé + statistiques de variabilité « trop variable pour conclure » ; analyse frametime/1 % low implémentée et testée, capture des frames 🔲) |
| 04 | Parcours de première utilisation | 🟡 (audit lecture seule + plan ; **bilan de redémarrage après application** `RebootRequirementSummarizer` ✅ et testé : après une tentative, classe chaque changement en Effet immédiat / En attente de redémarrage / Non appliqué / Indéterminé — un changement appliqué qui exige un redémarrage (ex. HAGS) n'est JAMAIS présenté comme actif tant que la machine n'a pas redémarré, un « déjà à la valeur voulue » n'attend aucun redémarrage, un non-appliqué non plus, et une règle inconnue est « indéterminée » plutôt que supposée sans redémarrage ; onboarding à enrichir) |
| 05 | Design system / thème sombre accessible | ✅ |
| 06 | Navigation du panneau | ✅ (toutes les pages de navigation sont réelles) |
| 07 | Tableau de bord (sans score opaque) | ✅ |
| 08 | Accessibilité (clavier, focus, DPI, pas de couleur seule) | ✅ |

## B. Architecture, sécurité, distribution (9–17)
| Fiche | Sujet | État |
|---|---|---|
| 09 | Architecture modulaire et testable | ✅ (+ **garde-fou de cible registre** `RegistryWriteTargetPolicy` ✅ et testé : avant toute écriture, confine la cible — qui a pu transiter par un lot sérialisé — à une clé sanctionnée (égale ou descendante), normalisation registre pure (alias de ruche, séparateurs, casse, convention « clé\|nom_de_valeur » : seule la clé est confinée), refuse ruche inconnue / ruche seule / clé hors allowlist ; pendant côté registre de `CleanupPathSafety` ; **liste blanche curée** `SanctionedRegistryKeys` (clés précises et étroites, une par règle, jamais une ruche entière) + invariant de sécurité : CHAQUE cible de registre que le catalogue réel émet est vérifiée sanctionnée — une future règle hors périmètre casse le test ; écriture réelle côté Windows 🔲) |
| 10 | Architecture des privilèges (moindre privilège, UAC) | ✅ (manifest asInvoker, exécuteur typé, planificateur d'élévation `ElevationPlanner` : séparation changements utilisateur / élevés / guidés, une seule invite UAC au maximum ; **protocole d'élévation typé et versionné** `ElevationProtocol` + `ElevatedBatchRequestBuilder` : lot sérialisable (schéma `upo-elevation/1`) à transmettre à un assistant, ne retient que les changements élevés automatiques, validation avant application — clé de sauvegarde exigée pour garder la restauration possible ; **réconciliation du résultat** `ElevatedResultReconciler` : rapproche ce que l'assistant a rapporté de ce qui était demandé (appliqué / échoué / non rapporté), signale les règles inattendues et un schéma de réponse divergent, et convertit en `ChangeResult` sans jamais transformer un non-rapporté en faux succès ; **parsing défensif de la réponse** `ElevationProtocol.DeserializeResult`/`ValidateResult` : la sortie de l'assistant élevé étant une source séparée et privilégiée, un JSON malformé ou une issue inconnue renvoie `null` (traité comme échec) plutôt que de faire planter l'application, et un contrôle structurel refuse schéma inattendu / résultat vide / identifiant manquant ou en double / issue hors énumération avant toute réconciliation ; **filtrage de confinement à la frontière d'élévation** `ElevatedRegistryScreen` : juste avant application par l'assistant élevé, chaque écriture de registre du lot (qui a pu transiter/être altéré) est confrontée à `SanctionedRegistryKeys` via `RegistryWriteTargetPolicy` ; toute cible non sanctionnée est écartée du lot (`Confine` renvoie le lot sûr en conservant `SessionId`/`Schema`), les opérations non-registre passant sous le contrôle de leurs propres gardes — là où l'invariant de tests protège le catalogue, cette garde protège l'exécution ; **le processus assistant élevé** et les écritures HKLM/services restent 🔲, côté Windows — rien n'est appliqué dans le Core) |
| 11 | Modèle de données sourcé et versionné | ✅ (+ rétention des sauvegardes, données locales bornées) |
| 12 | Moteur de règles + conflits + exclusion de recommandation (sans masquer le constat) | ✅ (+ garde-fou d'exécution `RecommendationContractValidator` renforçant la règle de vérité fiche 00 : refuse/signale toute recommandation sans règle, sans effet attendu, un changement automatique sans plan de restauration ou clé de sauvegarde, ou dont l'effet cite un nombre de FPS ; testé, y compris que tout le catalogue réel le respecte dans chaque profil) |
| 00 | Détecteur partagé de promesse de FPS | ✅ (`FpsClaimDetector` : définition canonique et réutilisable de « promesse chiffrée de FPS » — un nombre collé à « fps » ; le validateur de recommandations et la couche d'affichage s'appuient dessus, plutôt qu'une expression régulière dispersée. Ne signale pas les formulations honnêtes (« ce n'est pas un gain de FPS », « FPS … autour de 60 ») ; expose le motif et la liste des fragments trouvés ; logique testée, dont la nuance autorisé/refusé) |
| 00 | Invariant d'honnêteté transversal (conseillers) | ✅ (un test balaie TOUS les conseillers guidés sur des entrées représentatives et vérifie via `FpsClaimDetector` qu'aucun ne promet un nombre de FPS — fichier d'échange, Nagle, synchro adaptative, souris, média réseau, espace disque, priorité processus, images clés, VRAM (marge), précision pointeur, lien réseau, alimentation (source), **capacité mémoire, adéquation cœurs CPU, capacité VRAM, bénéfice de nettoyage, synthèse de capacité matérielle, adéquation fréquence d'écran, plan d'alimentation, synthèse chaîne d'entrée (résumé + actions), fraîcheur du point de restauration** ; une régression de formulation dans n'importe lequel échoue en un seul endroit) |
| 13 | Tâches longues annulables, non bloquantes | ✅ (audit async + progression) |
| 14 | Journalisation sans secrets, erreurs classées | ✅ (classification des erreurs + `LogRedactor` : caviardage du nom d'utilisateur dans les chemins et des valeurs type identifiant/jeton, appliqué par le journal fichier) |
| 15 | Compatibilité Windows 11 | 🟡 (détection + matrice de compatibilité qui refuse proprement une fonction incompatible, ex. HAGS) |
| 16 | Compilation / signature / EXE autonome | 🟡 (EXE autonome produit ; signature + installateur 🔲) |
| 17 | Mises à jour et chaîne de confiance | 🟡 (décision de version implémentée et testée — `AppVersion` + `UpdateChecker` : à jour / disponible / requise sous le minimum supporté, jamais de rétrogradation ; **vérification d'intégrité SHA-256 implémentée et testée** — `UpdateIntegrityVerifier` : comparaison en temps constant, formes d'empreinte normalisées, échec = installation bloquée, honnête sur intégrité ≠ authenticité ; **validation du manifeste implémentée et testée** — `ReleaseManifestValidator` : refuse un manifeste incohérent avant tout téléchargement (min ≤ dernière version, URL absolue en HTTPS, empreinte SHA-256 bien formée) ; **orchestration implémentée et testée** — `UpdatePlanner` : applique « valider avant de faire confiance » (un manifeste invalide bloque la mise à jour même si une version plus récente existe), puis propose (optionnel) ou exige, jamais de mise à jour silencieuse ; **éligibilité du paquet implémentée et testée** — `UpdateEligibilityGate` + `CpuArchParser` : refuse de proposer un paquet que la machine ne peut pas exécuter (architecture incompatible ou build Windows trop ancienne), avec émulation x86/x64 reconnue (WOW64, Windows 11 on Arm) et refus prudent sur architecture inconnue ; **intégrée à l'orchestration** — `UpdatePlanner` a une surcharge qui bloque (`BlockedIncompatible`) un paquet inexécutable même si une version plus récente existe, et signale l'émulation dans le résumé quand le paquet reste éligible ; les faits machine (architecture, build) viennent de Windows 🔲 ; **acceptation de signature implémentée et testée** — `SignatureAcceptancePolicy` : au-delà du verdict de confiance du système, épingle l'éditeur attendu (sujet exact, insensible à la casse, jamais par sous-chaîne) et/ou l'empreinte du certificat (formes normalisées), refuse non signé / non fiable / mauvais éditeur / certificat inattendu, et exige une politique non vide — défense en profondeur qui complète le SHA-256 ; l'appel réel à WinVerifyTrust + l'extraction du signataire restent côté Windows 🔲 ; téléchargement du paquet + installateur 🔲) |

## C. Audit système et inventaire (18–28)
| Fiche | Sujet | État |
|---|---|---|
| 18 | Audit initial en lecture seule | ✅ |
| 19 | Identification CPU | ✅ (WMI Win32_Processor ; **conseil d'adéquation des cœurs `CpuCoreAdvisor`** ✅ et testé : d'après les cœurs physiques et le scénario, verdict Juste / Convenable / Confortable / Large / Inconnu — seuils dépendants du scénario (base 6 cœurs pour le jeu, 8 pour le streaming car jeu + OBS + navigateur), note SMT/Hyper-Threading ; honnête — cadré en « le CPU peut devenir le goulot », jamais en gain de FPS garanti (beaucoup de jeux sont limités par le GPU), informatif, cœurs inconnus → inconnu) |
| 20 | Identification GPU | ✅ (WMI ; VRAM/puissance via API constructeur 🔲 ; **conseil de capacité VRAM `VramCapacityAdvisor`** ✅ et testé : d'après la VRAM installée et le palier de résolution cible (1080p / 1440p / 4K, déduit de la largeur d'écran), verdict Juste / Convenable / Confortable / Large / Inconnu — seuils par palier (le besoin VRAM dépend surtout de la résolution et des textures : 6 Gio confortables en 1080p, 8 en 1440p, 12 en 4K) ; distinct du `VramHeadroomAdvisor` (% utilisé en temps réel) ; honnête — une VRAM juste = pop-in de textures / saccades, levier = baisser textures/résolution, jamais un gain de FPS ; VRAM ou résolution inconnue → inconnu) |
| 21 | Identification RAM | ✅ (capacité/modules/vitesse ; + constat simple canal `MemoryChannelRule` : un seul module → conseil guidé de passage en double canal ; + conseil anti-placebo sur le fichier d'échange `PagefileAdvisor` : « géré par le système » recommandé, désactivation déconseillée) |
| 22 | Carte mère / BIOS / Secure Boot / TPM | ✅ (lecture seule, aucun flash) |
| 23 | Écrans et fréquence réelle vs max | ✅ (EnumDisplaySettings) |
| 24 | Inventaire logiciels | ✅ (clés Uninstall) |
| 25 | Inventaire processus | ✅ (top par mémoire + échantillon CPU) |
| 26 | Services | ✅ (listing + classification ; **graphe de dépendances à la demande** `ServiceDependencyGraph` ✅ et testé : fermeture TRANSITIVE des dépendances (ce dont un service a besoin) et des dépendants (ce qui casserait s'il s'arrêtait) — complète les dépendants DIRECTS de `ServiceDemotionGate` ; insensible à la casse, sortie triée déterministe, robuste aux cycles ; une dépendance déclarée absente de l'inventaire est rapportée comme feuille ; pur, ne lit/modifie aucun service ; **rapport d'impact composé** `ServiceChangeImpactAnalyzer` ✅ et testé : réunit la décision de sûreté (`ServiceDemotionGate`) et le rayon d'effet (graphe), en isolant les dépendants transitifs actuellement ACTIFS — ceux réellement concernés, démarrables à la demande une fois en « Manuel ») |
| 27 | Journaux système / erreurs | 🟡 (`EventLogAnalyzer` : regroupe les erreurs récurrentes par source + id d'événement, compte par niveau, classe par gravité puis fréquence puis récence — implémenté et testé ; lecture réelle du journal d'événements Windows 🔲. Honnête : résume ce que Windows a signalé, ne diagnostique ni ne corrige ; **contexte en langage clair** `KnownEventInterpreter` ✅ et testé : catalogue PETIT d'identifiants Windows canoniques (disk 7/11/51/153, Ntfs 55, Kernel-Power 41, WHEA 1/17/18/19, Service Control Manager, Application Error/Hang, WER, DNS Client, DCOM 10016, Kernel-EventTracing) → note + pertinence À examiner / Informatif / Bruit connu / Non répertorié ; distingue un vrai drapeau rouge du bruit connu (ex. DCOM 10016 cosmétique) ; appariement source par ÉGALITÉ (jamais sous-chaîne, pas de faux positif « diskdiagnostic »), insensible à la casse ; honnête : contexte, pas diagnostic — « peut indiquer / à surveiller », aucune cause certaine, aucun FPS ; un événement inconnu reste « non répertorié » plutôt qu'interprété au doigt mouillé) |
| 28 | Rapport de santé hiérarchisé | ✅ (+ `RecommendationPrioritizer` : met le plan d'action en ordre explicable — actifs avant différés/exclus, sans redémarrage ni élévation d'abord, risque croissant, gain réversible automatique avant conseil guidé ; groupe « gains sûrs » ; aucun score opaque, ne réordonne que, ne modifie rien) |

## D. Windows : démarrage, services, maintenance (29–39)
| Fiche | Sujet | État |
|---|---|---|
| 29 | Nettoyage temporaire sécurisé | 🟡 (scan + prévisualisation + exclusions ✅ ; plan de suppression confirmée implémenté et testé — `CleanupConfirmation`, garde-fou : jamais d'élément exclu, confirmation explicite obligatoire ; **bilan honnête après suppression** `CleanupDeletionReconciler` : rapproche les issues réelles (supprimé / échec / ignoré) du plan — l'espace libéré ne compte QUE les éléments réellement supprimés, un échec n'est jamais présenté comme un gain, et une incohérence de rapport est signalée ; **garde-fou de confinement des chemins** `CleanupPathSafety` ✅ et testé : avant toute suppression, refuse tout chemin qui n'est pas STRICTEMENT à l'intérieur d'une racine de nettoyage autorisée (ex. %TEMP%) — normalisation purement lexicale (séparateurs, « . », « .. », casse insensible), refuse la racine elle-même, les remontées « .. » hors racine (OutsideAllowedRoots) ou au-dessus du disque, les chemins relatifs et UNC ; invariant dur complémentaire des exclusions et du filtre d'âge ; exécution de la suppression côté Windows 🔲) |
| 30 | Nettoyage composants Windows (DISM/Storage Sense) | 🟡 (`ComponentStoreAdvisor` : interprète les chiffres de `DISM /AnalyzeComponentStore` — taille réelle, espace récupérable, indicateur « nettoyage recommandé » — en verdict honnête Inutile / Gain modéré / Pertinent, seuils documentés (1 Gio / 5 Gio) ; énonce le vrai coût : opération lente et NON pleinement réversible — les mises à jour finalisées ne peuvent plus être désinstallées ; guidé, exécution sur confirmation seulement. Analyse DISM + `/StartComponentCleanup` côté Windows 🔲) |
| 31 | Applications au démarrage | ✅ (inventaire + constat + recommandation guidée) |
| 32 | Applications en arrière-plan | ✅ (règle réversible : désactive l'activité des apps du Store) |
| 33 | Politique de gestion des services | 🟡 (inventaire + conseil guidé sur services tiers auto/arrêtés ✅ ; **portail de sûreté de rétrogradation** `ServiceDemotionGate` ✅ et testé : valide une rétrogradation PRÉCISE Auto → Manuel avant toute écriture — autorise seulement les services TIERS, refuse Microsoft/pilote/sécurité, propriétaire inconnu (prudence) et démarrage Boot/System, jamais vers « Désactivé », et signale les services dépendants (démarrables à la demande) ; l'écriture réelle du type de démarrage reste côté Windows 🔲) |
| 34 | Paramètres gaming Windows (Game Mode, Game DVR) | ✅ (Game Mode : règle réversible conditionnelle ; Game DVR / capture en arrière-plan : `GameDvrRule` réversible — HKCU `GameConfigStore\GameDVR_Enabled`, sans élévation, lu par l'audit et restaurable, effet annoncé honnêtement sans promesse de FPS) |
| compl. | Priorité processus du jeu (anti-placebo, fiche 00) | ✅ (`ProcessPriorityAdvisor` : Normal recommandé ; Au-dessus de la normale optionnel ; Haute déconseillée ; Temps réel fortement déconseillée car elle prive audio/entrée/système — Windows priorise déjà le premier plan ; guidé, non persistant, aucune promesse de FPS ; logique testée) |
| 35 | HAGS / planification GPU | ✅ (règle réversible, élévation + redémarrage) |
| 36 | Plan d'alimentation | ✅ (exécuteur PowerPlan réversible ; **conseil `PowerPlanAdvisor`** ✅ et testé : juge le SCHÉMA actif — Économie d'énergie / Équilibré / Performances élevées / Performances ultimes / Inconnu — selon le scénario ET la source (secteur/batterie) → verdict Idéal / Convenable / Trop bridé / Trop gourmand / Inconnu ; complète `PowerSourceAdvisor` (secteur vs batterie) ; honnête — « Équilibré » est le bon défaut (Windows monte les fréquences sous charge), « Performances élevées » n'aide en compétition que sur SECTEUR (sur batterie il vide l'accu et peut déclencher un throttling), « Performances ultimes » = gain marginal, « Économie d'énergie » sur secteur bride inutilement mais sur batterie c'est un compromis assumé ; cadré en stabilité des fréquences/latence/autonomie/chaleur, jamais en FPS ; mixte rangé avec compétitif, plan inconnu → inconnu) |
| 37 | Animations / effets visuels | ✅ (règle réversible) |
| 38 | Confidentialité / tâches de fond | 🟡 (identifiant de publicité réversible ✅ ; suivi des lancements d'applications réversible ✅ — `AppLaunchTrackingRule` : HKCU `Start_TrackProgs`, sans élévation, lu par l'audit et restaurable ; autres réglages non essentiels 🔲) |
| 39 | Intégrité Windows (SFC/DISM en lecture) | 🟡 (`IntegrityCheckAdvisor` : à partir d'un état d'intégrité normalisé — Non vérifié / Sain / Réparable / Corrompu / Indéterminé — recommande l'étape SUIVANTE honnête de l'échelle CheckHealth → ScanHealth → RestoreHealth, avec gravité, et conseille de sauvegarder avant une réparation profonde ; **guidé** : n'exécute jamais SFC/DISM (opérations élevées), ne promet aucune réparation, prudent sur l'indéterminé ; calcul testé ; **traduction texte → état** `DismHealthOutputParser` ✅ et testée : reconnaît les phrases canoniques (anglaises) de DISM /CheckHealth et /ScanHealth (« component store is repairable » → Réparable, « no component store corruption detected » → Sain), un code de sortie non nul ou une sortie non reconnue (console non anglophone, bruit) → Indéterminé — jamais un faux « sain » ; raccourci `Advise` qui enchaîne parse + conseil ; **lecture de la sortie SFC** `SfcScanInterpreter` ✅ et testée : issue propre (Aucune violation / Réparé / Partiellement non réparé / Opération impossible / Non reconnu) + gravité et conseil guidé (le non-réparé oriente vers DISM /RestoreHealth puis nouvelle passe), non reconnu par défaut, jamais de réparation automatique ; **bilan combiné** `SystemIntegrityReport` ✅ et testé : fusionne SFC et/ou DISM (chacun optionnel) en UN verdict + UNE action guidée — priorité au signal le plus prudent (non réparable > réparable > réparé-à-confirmer > indéterminé), « sain » seulement sur signal positif, « indéterminé » si rien n'est vérifié (jamais un faux « sain »). Le LANCEMENT réel de SFC/DISM reste côté Windows 🔲) |

## E. CPU/GPU/mémoire/stockage/refroidissement (40–52)
Majoritairement 🔲. Socle présent : détection matérielle (fiches 19–22), règle de
pression mémoire (44, ✅), constat mémoire simple canal (21, ✅ constat + conseil guidé),
**conseil de capacité mémoire (21/44, ✅ `MemoryCapacityAdvisor` : d'après la RAM installée et le scénario,
verdict Juste / Suffisante / Confortable / Large / Inconnue — seuils dépendants du scénario (base 16 Gio
pour le jeu, 32 Gio pour le streaming car jeu + OBS + navigateur + chat) ; distinct de la pression mémoire
temps réel ; honnête — cadré en PAGINATION et à-coups quand la RAM est pleine, jamais en gain de FPS,
purement informatif (l'app n'ajoute pas de RAM), capacité inconnue → inconnue ; arrondi au Gio nominal,
calcul testé)**,
règle SMART (46, ✅ constat ; **interprétation du statut `SmartStatusInterpreter`** ✅ et testée : traduit la chaîne de statut SMART brute — « OK », « Pred Fail », « Degraded », booléen de prédiction — en état Sain / Avertissement / Échec / Inconnu + conseil ; normalise les orthographes courantes, priorité au plus grave ; honnête — un échec dit « SAUVEGARDER IMMÉDIATEMENT », l'app ne touche jamais au disque, un statut vide/non reconnu → inconnu, jamais un faux « sain », aucun FPS), **état TRIM (47, ✅ constat + réactivation guidée)** et
**conseil SSD pour les jeux (✅ `StorageMediaRule` : quand un HDD mécanique héberge des jeux,
recommandation guidée de les placer sur SSD/NVMe — formulation honnête : gain sur les temps de
chargement et le micro-saccadage de streaming d'assets, pas sur le FPS soutenu ; jamais imposé)**.
Complément en LECTURE : **`GameDriveMediaAdvisor`** ✅ et testé — classe le type de média (NVMe / SSD /
HDD / Inconnu, à partir des chaînes constructeur OU des codes numériques MSFT_PhysicalDisk 3/4/5) et rend
un VERDICT pour tout disque de jeu : Idéal (NVMe) / Bon (SSD) / Amélioration conseillée (HDD) / Inconnu —
là où `StorageMediaRule` ne déclenche une recommandation que pour le HDD, l'advisor donne aussi la lecture
positive « SSD très bon » / « NVMe idéal » et expose un `Classify` réutilisable ; honnête — passer sur SSD
améliore le CONFORT (chargements, saccades de streaming) pas le FPS soutenu, le gain NVMe vs SSD SATA est
marginal, déplacement guidé, média inconnu → inconnu.
Côté thermique, **évaluation de la marge (✅ `ThermalHeadroomAssessor` : à partir d'une
température mesurée et du point de throttling du composant, verdict Frais / Tiède / Chaud /
Throttling + marge en °C ; actions de refroidissement guidées, jamais automatisées ; calcul
testé — la mesure réelle du capteur reste côté Windows 🔲)** ; **tendance thermique dans le temps
(✅ `ThermalTrendAnalyzer` : là où l'évaluation de marge juge un instantané, celui-ci analyse une
FENÊTRE de mesures — pic passager vs chaleur SOUTENUE — verdict Données insuffisantes / Stable frais /
Pics occasionnels / Chaleur soutenue / Throttling ; compte les mesures chaudes et au throttling, repère
une tendance à la hausse (médiane 1ʳᵉ vs 2ᵉ moitié), rapporte pic et marge minimale ; seuils documentés
(soutenu ≥ 20 % de la fenêtre, hausse ≥ 5 °C) ; honnête : la fenêtre décrit la période mesurée, aucune
cause certaine, aucun FPS, refroidissement guidé ; calcul testé, mesure du capteur côté Windows 🔲)**.
Côté alimentation portable,
**conseil de source d'alimentation (✅ `PowerSourceAdvisor` : PC fixe → sans objet ; portable sur
secteur → idéal ; portable sur batterie → branchement conseillé car Windows/firmware brident la
puissance CPU/GPU sur batterie, d'où des fréquences soutenues plus basses — honnête : pas un gain
de FPS magique, la fin du bridage sur batterie ; guidé, calcul testé, détection portable/batterie
côté Windows 🔲)**. Côté mémoire, **conseil anti-placebo
sur le fichier d'échange (✅ `PagefileAdvisor`, fiches 21/00 : « géré par le système » = idéal,
taille fixe = acceptable, désactivé = à corriger — déconseille fermement de désactiver le fichier
d'échange « pour les FPS » (mythe, risque de plantage, surtout sous 16 Gio) ; guidé, jamais
automatisé ; calcul testé, lecture de la config réelle côté Windows 🔲)**. Également, **conseil
sur l'espace disque libre (✅ `DiskSpaceAdvisor` : verdict Confortable / Bas / Critique selon
pourcentage ET quantité absolue — honnête : un disque presque plein bloque les mises à jour, les
caches de shaders et le fichier d'échange, mais n'est pas un gain de FPS ; libération guidée,
calcul testé, lecture des octets libres côté Windows 🔲)** ; **projection du bénéfice d'un nettoyage
(✅ `CleanupBenefitProjector`, fiche 29 : compose `DiskSpaceAdvisor` pour projeter le verdict AVANT/APRÈS
un nettoyage d'un volume récupérable donné — répond à « ce nettoyage fait-il basculer le verdict ? » plutôt
que d'afficher un volume brut : Franchit vers confortable / Améliore le verdict / Marginal / Déjà confortable ;
honnête — si le gain ne change pas le verdict, le dit franchement et oriente vers la désinstallation ou le
déplacement de jeux, ne survend pas, jamais de FPS ; volume récupérable réel et suppression côté Windows 🔲,
calcul testé)**. Les analyses en charge, VRAM,
pilotes chipset/USB restent à implémenter. **Synthèse de capacité matérielle (✅ `HardwareCapacityReport`,
section E : compose PUREMENT les trois conseils de capacité — mémoire, cœurs CPU, VRAM — en un verdict global
par « maillon faible » : Prêt / Convenable / Juste / Indéterminé, avec l'axe le plus juste nommé ; honnête —
le verdict global est celui de l'axe le plus juste (pas de compensation), un axe non situé est signalé plutôt
que supposé bon, aucun axe connu → indéterminé, aucun gain de FPS ; calcul testé).**

## F. NVIDIA, affichage, pilotes (53–62)
🔲 sauf page NVIDIA honnête (53, ✅ GPU détecté + disponibilité expliquée), **détection d'un pilote ancien
(20/61, ✅ constat + mise à jour guidée, jamais imposée)** et **conseil Reflex / mode faible latence
(56, ✅ recommandation guidée `NvidiaReflexAdvisorRule` quand un GPU NVIDIA est présent en profil
compétition/mixte — réglée dans le jeu ou le panneau NVIDIA, jamais par l'app)** et **conseil de mode
d'alimentation GPU (53/55, ✅ recommandation guidée `NvidiaPowerModeRule` : « Préférer la performance
maximale » en compétition/mixte pour des fréquences stables et moins d'à-coups de latence — coût assumé
conso/chaleur/bruit, risque faible, aucune promesse de FPS, réglé dans le panneau NVIDIA, jamais par l'app)**.
L'intégration *appliquée*
requiert **NVAPI** (profils par application, bascule Reflex/Low-Latency, gestion d'alimentation GPU) ; le code
détecte la dépendance et n'affiche pas ces pages comme opérationnelles (fiche 00).
Côté affichage, **conseil de synchronisation adaptative (✅ `AdaptiveSyncAdvisor` : G-SYNC/FreeSync/VRR —
non pris en charge → rien à faire ; pris en charge mais désactivé → activation conseillée ; déjà actif →
idéal ; honnête : supprime le tearing et régularise l'affichage, n'augmente pas les FPS, à associer à une
limite de FPS sous la fréquence max ; guidé et réversible, calcul testé, détection des capacités côté
Windows/pilote 🔲)**. Également, **conseil de marge VRAM (✅ `VramHeadroomAdvisor` : verdict Confortable /
Faible / Saturée selon le pourcentage de VRAM utilisé (faible ≥ 85 %, saturée ≥ 95 %) — honnête : une
VRAM saturée force le streaming des textures par la RAM (pop-in, micro-saccades) et le levier est de
baisser la qualité des textures/résolution, pas un gain de FPS ; guidé, calcul testé. Le total vient de
l'inventaire (fiche 20), l'usage en temps réel côté Windows 🔲)**. Également, **conseil d'adéquation de la
fréquence d'écran (✅ `RefreshRateAdvisor`, fiches 23/67 : d'après la fréquence MAXIMALE de la dalle et le
scénario, verdict Basse / Convenable / Bonne / Très élevée / Inconnue — seuils dépendants du scénario (jeu
rapide : 144 Hz bons, 240+ très élevés ; usage général : 60 Hz convenables), le mixte rangé avec le
compétitif ; distinct de `DisplayRefreshRule` (dalle bloquée sous sa propre fréquence) et de
`FpsCapAdvisorRule` (limite de FPS) ; honnête — une fréquence plus élevée affiche davantage des images que
le GPU produit déjà et baisse la latence perçue mais seulement si le GPU suit, c'est une caractéristique
MATÉRIELLE de l'écran (non modifiable par l'app) et pas un gain de FPS en soi, fréquence ≤ 0 → inconnue ;
calcul testé)**.

## G. Profils compétitifs Fortnite / Valorant (63–70)
| Fiche | Sujet | État |
|---|---|---|
| 63 | Détection des jeux + page Jeux dédiée (actions par jeu regroupées) | ✅ (lecture seule) |
| 64/66 | Profil par jeu : désactivation des optimisations plein écran (réversible) | 🟡 (1ʳᵉ règle livrée) |
| 67 | Limitation FPS et régularité | ✅ (conseil guidé basé sur la fréquence écran) |
| compl. | Latence d'entrée souris (taux de scrutation) | 🟡 (`MouseInputAdvisor` : à partir du taux en Hz, verdict Bas / Correct / Bon / Rendements décroissants — conseille 500–1000 Hz, marginal au-delà ; guidé (logiciel de la souris), cadré en latence d'entrée jamais en FPS ; calcul testé, lecture du taux côté Windows 🔲) |
| compl. | Accélération souris (« Améliorer la précision du pointeur ») | 🟡 (`PointerPrecisionAdvisor` : déjà désactivée → rien à faire ; active en compétition/mixte → désactivation conseillée (déplacement 1:1, mémoire musculaire) ; active ailleurs → choix personnel. Guidé et réversible (paramètres de souris Windows), cadré en constance de visée jamais en FPS ; calcul testé, lecture de l'état côté Windows 🔲) |
| compl. | Synthèse de la chaîne d'entrée | ✅ (`InputLatencyReport` : compose le taux de scrutation (`MouseInputAdvisor`) et l'accélération (`PointerPrecisionAdvisor`) en UN état — Prête / Réglage optionnel / À régler — avec une liste d'actions ORDONNÉE par priorité (accélération 1:1 avant taux de scrutation) ; l'état suit le point le plus faible (pas de masquage) ; un « choix personnel » n'est jamais compté comme action ; cadré en latence/constance de visée, jamais en FPS ; ne change rien, chaque action reste guidée ; calcul testé) |
| 68/compl. | Conflits d'overlays en jeu | ✅ (`OverlayConflictAdvisor` : repère les applications connues pour POUVOIR injecter un overlay (RivaTuner/RTSS, MSI Afterburner, Discord, Xbox Game Bar, Overwolf, Medal, XSplit) parmi les processus → risque Aucun / Faible / Élevé ; reconnaissance par nom de processus EXACT (jamais sous-chaîne, pas de faux positif), catalogue petit et à haute confiance ; honnête — la présence d'un processus ne prouve pas qu'un overlay s'affiche (« peut injecter »), plusieurs injecteurs = risque documenté de conflits de hook (saccades/plantages) et mise en garde anti-triche (fiche 68) ; l'application ne désactive RIEN, conseil guidé, jamais de FPS ; liste reconnue triée/dédupliquée, calcul testé ; énumération réelle des processus côté Windows 🔲) |
| 69 | Restauration par jeu | 🟡 (sélection par jeu `GameProfileScope` — sauvegardes/recommandations filtrées par identifiant de jeu avec frontière sur le point, liste des jeux restaurables ✅ et testée ; **plan de restauration par jeu** via `RestorePlanner` (sélection `GameProfileScope` → plan vers l'état d'origine) ✅ et testé ; **prévisualisation avant restauration** `RestorePreview` ✅ et testée : confronte le plan à l'état actuel relevé et dit, AVANT confirmation, ce qui changerait vraiment — Réécriture / Déjà à l'origine (sans effet) / Suppression / État inconnu — avec compteurs cohérents (modifs + sans-effet + inconnus = nombre de lignes) ; honnête sur l'ambiguïté « déjà absent » vs « non lisible » (dans le doute : inconnu, jamais un faux « rien à faire ») ; bouton dédié par jeu dans l'UI 🔲) |
| 65 | Modes de rendu | 🟡 (conseil guidé `GameRenderModeRule` : plein écran exclusif + V-Sync désactivée en jeu, sourcé sur les jeux détectés, jamais automatisé ni touchant les fichiers de jeu/anti-triche — fiche 68) |
| 70 | Validation en conditions réelles | 🟡 (`CaptureComparabilityGate` : garde-fou pur qui décide si deux captures avant/après sont légitimement comparables — même application, images perdues sous seuil, taille suffisante et équilibrée — avant que `FrametimeComparer` ne conclue ; en cas de doute sérieux, bloque ; logique testée. Capture réelle + protocole d'essai en jeu 🔲) |

Contrainte respectée par conception : **ne jamais toucher à l'intégrité anti-cheat**
(fiche 68) — la détection est strictement en lecture seule.

## H. Streaming / OBS / NVENC (71–80)
| Fiche | Sujet | État |
|---|---|---|
| 71 | Détection OBS + page Streaming dédiée (conseils regroupés) | ✅ (lecture seule) |
| 73 | Choix de l'encodeur | 🟡 (conseil guidé encodeur matériel NVENC/AMF/QSV selon GPU) |
| 72/74 | Conseil de débit de streaming | 🟡 (`StreamingBitrateAdvisor` : débit H.264 indicatif selon résolution/FPS, plafonné au plateau de la plateforme — Twitch/YouTube/générique — implémenté et testé ; réglage fait dans OBS) ; **débit AUDIO `StreamAudioBitrateAdvisor`** ✅ et testé : selon le contenu (voix seule / jeu + voix / musical), verdict Trop bas / Bon / Généreux / Excessif / Inconnu (seuils par contenu, AAC) ; honnête — l'audio PARTAGE le débit montant avec la vidéo (chaque kbps audio = un de moins pour l'image), les plateformes plafonnent le débit TOTAL, et au-delà d'un seuil le gain est inaudible en direct ; guidé (OBS), concerne la qualité sonore du direct jamais les FPS, débit ≤ 0 → inconnu |
| 76/78 | Sortie de streaming adaptée au débit disponible | 🟡 (`StreamOutputDownscaleAdvisor` : quand la sortie visée dépasse le budget — plafond plateforme ou débit montant réel — propose la meilleure sortie standard qui rentre (ex. 1080p60 → 1080p30 ou 720p30), verdict Tenable / Réduction conseillée / Trop faible pour diffuser ; cadré sur la qualité du flux diffusé, pas les FPS en jeu, exprimé en i/s ; guidé, calcul testé. Mesure réelle du débit montant côté Windows/réseau 🔲) |
| 72/74 | Intervalle d'images clés (keyframe) | 🟡 (`StreamKeyframeAdvisor` : verdict Idéal / Acceptable / Auto / Trop élevé — recommande 2 s (convention Twitch/YouTube), signale « auto » et les intervalles > 4 s ; guidé (réglage OBS), concerne la compatibilité et la latence du direct, pas les FPS ; calcul testé) |
| compl. | Santé du flux (images perdues / retardées) | 🟡 (`StreamHealthAdvisor` : à partir des compteurs d'images d'OBS, isole le goulot DOMINANT — réseau (images abandonnées faute de débit montant) / encodage (images sautées, encodeur en retard) / rendu (GPU saturé, jeu + OBS en concurrence) — car chacun se corrige autrement ; verdict Sain / Réseau / Encodage / Rendu / Plusieurs / Indéterminé + gravité (signalé dès 1 % d'images perdues, sérieux dès 5 %) et conseil guidé (réseau → débit/Ethernet, encodage → encodeur matériel/préréglage, rendu → qualité jeu/décharge GPU). Honnête : concerne la qualité du DIRECT, jamais les FPS en jeu ; ne touche à rien (réglages dans OBS/jeu/réseau) ; sans données → indéterminé, jamais un faux « sain » ; expose les pourcentages par catégorie ; calcul testé) |
| 75–80 | Sauvegarde profils/scènes, réglages NVENC appliqués, charge GPU, profil mixte | 🔲 |

## I. Réseau / débit / latence / routeur (81–90)
| Fiche | Sujet | État |
|---|---|---|
| 81 | Audit réseau initial | ✅ (service de mesure + constats) |
| 84 | Ping / gigue / pertes | ✅ (méthode documentée, serveurs identifiés ; + verdict global compétitif `ConnectionQualityGrader` : note Excellente→Médiocre = pire des trois dimensions, seuils alignés sur les constats) |
| 84/85 | Préparation réseau (synthèse) | ✅ (`NetworkReadinessReport` ✅ et testé : compose la qualité de connexion (fiche 84) ET le bufferbloat (fiche 85) en UN verdict Prête / Utilisable / Limite / Pas prête + UNE action prioritaire ; le verdict suit le PIRE des deux axes — une latence à vide excellente mais un bufferbloat catastrophique n'est pas « prête » ; l'étape vise le problème dominant (bufferbloat → SQM routeur ; sinon pire sous-axe qualité : pertes > gigue > latence) ; le scénario oriente la formulation (compétition → régularité, streaming → débit montant), jamais le verdict ; cadré en latence/gigue/pertes, jamais en FPS, n'applique rien) |
| 85 | Bufferbloat et saturation de ligne | ✅ (latence à vide vs sous charge, note A→F) |
| 86 | DNS et résolution | ✅ (temps + échec ; **bilan `DnsResolverAdvisor`** ✅ et testé : des mesures de l'audit tire un verdict Rapide / Correct / Lent / Défaillant / Inconnu — temps médian des résolutions réussies (rapide < 20 ms, correct < 50 ms), le verdict prend le PIRE entre l'axe latence et l'axe fiabilité (≥ 50 % d'échecs → défaillant, échecs intermittents → au moins « lent ») ; honnête : un DNS lent/défaillant retarde le MATCHMAKING et la connexion aux serveurs, PAS la latence en partie, aucun FPS ; guidé — suggère un résolveur public réputé, ne change jamais le DNS ; sans mesure → inconnu, jamais un faux « rapide ») |
| 87/88 | Débit montant pour le streaming | 🟡 (`UploadHeadroomAdvisor` : à partir du débit montant **mesuré** et du débit choisi, verdict Confortable / Juste / Insuffisant + débit vidéo max confortable sur la ligne — audio et surcoût réseau comptés, formulation honnête : débit partagé, test = instantané, filaire conseillé ; calcul testé. La mesure réelle du débit montant reste côté Windows 🔲) |
| 82/83 | Ethernet / Wi-Fi / carte réseau | 🟡 (`ConnectionMediumAdvisor` : conseil guidé filaire vs Wi-Fi selon le profil — Ethernet idéal, Wi-Fi → filaire recommandé en compétition/mixte/streaming avec repli réaliste 5 GHz/QoS ; cadré en latence/gigue, jamais en FPS, ne modifie pas le réseau ; logique testée. Détection réelle du média côté Windows 🔲) ; **santé du lien filaire (✅ `NetworkLinkAdvisor` : verdict Semi-duplex / Débit bas / Correct / Optimal — le semi-duplex prime comme vrai drapeau rouge (collisions, latence sous charge), 100 Mbps full-duplex suffisant pour la latence de jeu, 10 Mbps = câble/port suspect ; honnête : le débit de lien change surtout le débit pas la latence, aucune promesse de FPS ; guidé, calcul testé, lecture débit/duplex côté Windows 🔲)** ; **qualité du lien Wi-Fi (✅ `WifiLinkAdvisor` : à partir du RSSI (dBm) et de la bande (2,4/5/6 GHz), verdict Fort / Correct / Faible / Très faible + conseil — se rapprocher du point d'accès, basculer vers 5/6 GHz en 2,4 GHz exigeant, filaire conseillé en compétition/streaming ; cadré en latence/gigue/pertes, jamais en FPS ; guidé, calcul testé, relevé RSSI/bande côté Windows 🔲)** ; **réglage des propriétés avancées de la carte réseau (✅ `NetworkAdapterTuningAdvisor` : ne conseille de désactiver QUE les fonctions d'économie d'énergie qui endorment/ralentissent le lien — Energy Efficient Ethernet, Green Ethernet, Selective Suspend — pour le jeu compétitif/streaming, gain net latence/gigue sans contrepartie sur poste fixe sur secteur ; les vrais compromis — Interrupt Moderation, Flow Control — sont laissés tels quels avec note honnête (pas de bascule à l'aveugle : charge CPU / congestion) ; jamais de FPS, guidé, réversible, calcul testé ; lecture/écriture des propriétés côté Windows 🔲)** |
| 89 | Routeur QoS/SQM | 🟡 (`SqmShaperAdvisor` : calcule un point de départ de bridage SQM — descendant/montant à ~85–95 % du débit mesuré, avec cake/fq_codel — pour maîtriser le bufferbloat ; calcul testé. **Guidé** : l'application ne configure jamais le routeur, gain sur la latence sous charge, pas sur le FPS ; mesure du débit côté Windows 🔲) |
| 90 | Diagnostic réseau continu | 🟡 (`NetworkStabilityTracker` : sur une fenêtre d'échantillons de latence dans le temps, verdict Stable / Intermittent / Dégradation + pertes, pics (médiane, donc un pic isolé ne passe pas pour une tendance) et tendance première/seconde moitié — implémenté et testé ; prélèvement périodique réel 🔲. Honnête : la fenêtre décrit la période mesurée, sans promesse ni cause certaine) |
| 85 | Algorithme de Nagle (petits paquets TCP) | 🟡 (`NagleAdvisor` : conseil honnête et dépendant du jeu — déjà désactivé → rien à faire ; compétitif/mixte → essai conseillé avec réserves ; général/streaming → optionnel. **Guidé et réversible** par interface, aucune promesse de FPS ; calcul testé, lecture/écriture du registre réseau côté Windows 🔲) |

## J. Monitoring / benchmarks / preuve des gains (91–98)
| Fiche | Sujet | État |
|---|---|---|
| 91 | Monitoring temps réel | ✅ (CPU/mémoire, fenêtre glissante, moyenne/pic ; **analyse de goulot GPU/CPU `GpuCpuBoundAnalyzer`** ✅ et testée : d'après l'utilisation moyenne GPU et CPU (+ limite de FPS active optionnelle), verdict Limité par le GPU / Limité par le CPU / Bridé par une limite de FPS / Sous-utilisé / Inconnu (seuils GPU ≥ 95 %, CPU ≥ 85 %) — distinct de `StreamHealthAdvisor` (goulot OBS) ; honnête — RAPPORTE des pourcentages (aucune promesse de FPS), le GPU saturé est le signal le plus net et est présenté comme NORMAL pour viser le maximum d'images, le % CPU GLOBAL sous-estime un goulot sur un seul thread (dit explicitement), « sous-utilisé » oriente vers l'investigation (V-Sync / limite launcher / mono-thread) plutôt qu'une conclusion ; mesures hors plage 0–100 → inconnu) |
| 95 | Comparaison avant/après | ✅ (persistance des audits + diff inter-sessions ; comparaison statistique frametime/FPS faite — capture des frames reste 🔲 ; **conclusion validée** `ValidatedPerformanceReport` ✅ et testée : compose le portail de comparabilité et la comparaison statistique en UN verdict — Gain / Recul / Aucun changement / Pas assez de données / Non comparables ; garde-fou d'honnêteté — si le portail bloque, REFUSE d'afficher le « +X FPS » du comparateur quelle que soit la conclusion statistique et renvoie « non comparables » + raisons ; les réserves (déséquilibre de taille, images perdues tolérées) sont conservées et jointes, jamais effacées) |
| 97 | Alertes | ✅ (alertes CPU/mémoire soutenues, sans alarmisme) |
| 98 | Export des rapports | ✅ (HTML + Markdown pour les humains ; **export JSON lisible par une machine `JsonReportWriter`** — schéma versionné `upo-audit-report/1`, champs explicites, énumérations en toutes lettres, accents préservés, ordre hiérarchisé déterministe, distingue changement auto/guidé ; utile pour l'archivage, le diff entre audits, un ticket de support ; ne change rien, n'invente aucun chiffre ; testé) |
| 92/93/94 | Frametime / 1 % low / 0,1 % low, moyenne FPS, variabilité, comparaison avant/après | 🟡 (analyse et comparaison statistiques implémentées et testées — `FrametimeAnalyzer` + `FrametimeComparer`, verdict gain/recul/non concluant via l'erreur-type de la moyenne ; **décodage de la sortie CSV de PresentMon** `PresentMonCsvParser` → temps par image, images abandonnées, lignes illisibles comptées, détecte la colonne `msBetweenPresents` / `FrameTime` / `msBetweenDisplayChange`, alimente l'analyseur ; **regroupement par application** `ParseByApplication` pour isoler le processus du jeu des overlays/compositeur, avec `Primary` = l'application ayant le plus d'images ; **portail de comparabilité** `CaptureComparabilityGate` : avant toute conclusion, refuse de comparer deux captures qui ne portent pas sur la MÊME application, sont contaminées par trop d'images perdues (> 5 %, réserve dès 2 %) ou trop courtes (< 1000 images), et signale un fort déséquilibre de taille — verdict Comparable / Comparable avec réserves / Non comparable, seuils documentés ; empêche d'afficher un « gain » tiré de données non comparables ; **retrait de l'échauffement** `FrametimeTrimmer` : écarte les premières images (fenêtre de temps explicite, 3 s par défaut) — chargement et compilation de shaders non représentatifs — SANS jamais rendre la mesure non concluante (si trop peu d'images resteraient, capture gardée entière et signalée), valeurs de tête invalides ignorées dans le budget ; **le lancement de la capture** PresentMon/ETW reste 🔲, nécessite Windows — rien n'est simulé) |
| 92/93/94 | Détection de micro-saccades (stutter) | 🟡 (`StutterAnalyzer` : compte les pics isolés — images > facteur × médiane (×2 par défaut) — verdict Fluide / Occasionnel / Fréquent selon la proportion de pics ; mesure distincte des 1 % lows, calculée sur les frames réelles, prudente sous un minimum d'images, aucune promesse de FPS ; logique testée. Capture des frames côté Windows 🔲) |
| 92/93/94 | Régularité : écart moyenne ↔ 1 % low | ✅ (`FrametimeConsistencyGrader` : interprète le RAPPORT 1%low/moyenne — Régulière / Correcte / Irrégulière / Très irrégulière / Inconnue (seuils 0,80 / 0,65 / 0,50) — sur les statistiques DÉJÀ calculées, distinct du `StutterAnalyzer` (pics bruts) ; honnête — un 1 % low très sous la moyenne = saccades même avec une « belle » moyenne, le conseil pousse vers la RÉGULARITÉ pas la moyenne brute ; rapporte les mesures (ne promet aucun chiffre), un 1 % low > moyenne = données incohérentes → inconnu, jamais un faux « fluide » ; calcul testé) |
| 96 | Profils adaptatifs | 🟡 (`ProfileRecommender` : suggère le profil — Général / Compétition / Streaming / Mixte — à partir des jeux et outils de streaming détectés, avec les preuves nommées ; implémenté et testé. Honnête : **suggestion** seulement, l'utilisateur choisit, l'application ne change jamais de profil seule ; branchement dans l'UI 🔲) |

## K. Sauvegarde / restauration / tests / livraison (99–108)
| Fiche | Sujet | État |
|---|---|---|
| 99 | Sauvegarde avant changement | ✅ |
| 99/101 | Rétention sûre des sauvegardes | ✅ (`BackupRetentionPlanner` : purge par clé de sauvegarde, garde **toujours** la plus récente de chaque clé — le point de restauration de l'état appliqué — plus un historique configurable ; ne supprime rien soi-même, propose un plan Keep/Prune déterministe ; logique pure testée. Plus sûr qu'une purge « N plus récentes » à plat qui pourrait perdre le seul moyen d'annuler un changement encore appliqué) |
| 100 | Point de restauration système | ✅ (WMI SystemRestore, avant chaque lot ; **conseil de fraîcheur `RestorePointAdvisor`** ✅ et testé : d'après l'horodatage du dernier point et l'instant courant, verdict Aucun / Ancien / Vieillissant / Récent (fenêtres < 24 h, < 7 j) et, si l'on s'apprête à appliquer des changements, dit s'il faut en créer un d'abord (filet de sécurité réversible) — un point récent suffit, inutile d'empiler ; honnête — un horodatage DANS LE FUTUR (horloge incohérente) est traité comme « aucun point fiable » plutôt que « récent », l'application ne supprime jamais de point ; calcul testé) |
| 101 | Restauration sélective | ✅ (moteur + bouton Restaurer par entrée sur la page Sauvegardes) ; **plan de restauration implémenté et testé** — `RestorePlanner` : à partir d'un ensemble de sauvegardes, produit une opération par clé distincte vers son **état d'origine** — la sauvegarde la plus ANCIENNE de la clé (jamais un état intermédiaire d'une réapplication), une « valeur absente » d'origine devenant une SUPPRESSION ; compte les sauvegardes plus récentes ignorées, sortie déterministe triée par clé ; se compose avec `GameProfileScope` pour « restaurer les réglages d'un jeu » (fiche 69). Écriture réelle puis confirmation par `RestoreVerifier` côté Windows 🔲 |
| 00/101 | Comparaison d'instantanés de réglages (avant → après) | ✅ (`TuningSnapshotComparer` : liste exactement les clés dont la valeur a changé — Modifiée / Apparue / Disparue, triées, avec « avant » et « après » ; sert à montrer précisément un lot d'optimisations et à vérifier qu'une restauration a bien remis les valeurs d'origine ; logique pure testée, ne lit ni n'écrit le système) |
| 101 | Vérification d'une restauration | ✅ (`RestoreVerifier` : par sauvegarde, verdict Restaurée / Non restaurée / Inattendue / Non vérifiable en comparant la valeur relue à l'origine ET à la valeur appliquée — distingue « encore appliquée » d'« une valeur tierce » ; prudent sur les valeurs non lisibles (pas de faux positif) ; bilan chiffré ; logique pure testée) |
| 102 | Sécurité applicative | ✅ (invariants + garanties de sécurité explicites dans le rapport) |
| 103 | Tests unitaires et intégration | ✅ (1332 tests du moteur, verts, + invariants du catalogue de règles, de sanction des cibles de registre et d'honnêteté des conseillers) |
| 104 | Tests de compatibilité | 🔲 |
| 105 | Tests de performance de l'outil | 🔲 |
| 106 | Gestion des erreurs et récupération | ✅ (résultats typés + journal + classification des erreurs fiche 14) |
| 107 | Documentation utilisateur et support | ✅ (guide utilisateur docs/GUIDE-UTILISATEUR.md + README + docs techniques) |
| 108 | Critères de livraison / définition de terminé | ✅ (docs/DEFINITION-OF-DONE.md : portes de qualité, livrables, acceptation) |

---

## Prochaines étapes recommandées (par priorité)

Faits à l'incrément 2 : collecteurs processus/services (25/26), point de restauration
(100), pack de réglages Windows sûrs (34/35/36/37), démarrage (31), réseau (81/84/86),
monitoring (91), comparaison avant/après (95, partiel).

Fait aux incréments 3–4 : détection des jeux (63) + 1ʳᵉ règle de profil par jeu
(64/66, désactivation des optimisations plein écran, réversible).

À suivre :
1. Processus assistant élevé séparé (fiche 10) pour exécuter les écritures HKLM/services
   batchées par `ElevationPlanner`, sans lancer toute l'app en administrateur (la
   répartition et la règle « une seule invite UAC » sont faites et testées).
2. Bouton de restauration par jeu dans l'UI (69 — la sélection `GameProfileScope` est faite)
   et page Jeux affichant le conseil de mode de rendu (65, `GameRenderModeRule` livrée).
3. NVIDIA via NVAPI (53–62) : détection des capacités, profils par application, Reflex.
4. Capture des frames (PresentMon/ETW, Windows) pour alimenter `FrametimeAnalyzer` et
   prouver les gains sur de vraies sessions (92–94, fiche 03) — l'analyse est déjà faite.
5. Réseau avancé : Wi-Fi, carte réseau, upload en stream (82/83/87/88).
6. Exécution de la suppression du nettoyage temp côté Windows (29 — le plan confirmé et
   son garde-fou sont faits et testés) + composants Windows via Storage Sense/DISM (30).
7. Installateur MSIX signé + mises à jour vérifiées (16, 17).
