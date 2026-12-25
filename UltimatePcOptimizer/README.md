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
| Audit matériel/logiciel **en lecture seule** (CPU, GPU, RAM, stockage, écrans, carte mère, logiciels, démarrage, **processus, services**) | ✅ | 18–26, 31 |
| Moteur de règles versionné + détection de conflits | ✅ | 12 |
| **Pack de réglages Windows réversibles** : Game Mode, Game DVR (capture en arrière-plan), HAGS, effets visuels, plan d'alimentation | ✅ | 34, 35, 36, 37 |
| **Diagnostic réseau mesuré** : latence, gigue, pertes, DNS + **verdict global compétitif** (pire des trois dimensions) | ✅ | 81, 84, 86 |
| **Monitoring temps réel** CPU / mémoire (fenêtre glissante) | ✅ | 91 |
| **Comparaison avant/après** des constats (persistée entre sessions) | ✅ | 95 |
| Sauvegarde avant changement + restauration sélective + **point de restauration système** | ✅ | 99, 100, 101 |
| **Comparaison avant → après des réglages** (`TuningSnapshotComparer` : liste précise des clés modifiées / apparues / disparues ; vérifie qu'une restauration a bien remis les valeurs d'origine) — logique pure testée | ✅ | 00, 101 |
| Exécuteur de changement **typé et réversible** (registre + plan d'alimentation) | ✅ | 09, 10 |
| Journalisation sans secrets · rapport HTML sourcé · **export JSON machine** (`JsonReportWriter`, schéma versionné, pour archivage/diff/support) | ✅ | 14, 18, 98 |
| Interface sombre, accessible, navigation, profils | ✅ | 02, 05–08 |
| **Détection des jeux installés** (Fortnite, Valorant, CS2, …) | ✅ | 63 |
| **Profil par jeu** : désactivation réversible des optimisations plein écran + **restauration par jeu** (`GameProfileScope`) | 🟡 | 64, 66, 69 |
| **Analyse frametime / 1 % low / 0,1 % low** + **comparaison avant/après** (gain/recul/non concluant via l'erreur-type de la moyenne) | 🟡 analyse et comparaison testées ; capture des frames (PresentMon/ETW, Windows) 🔲 | 92–94, 95, 03 |
| **Détection de micro-saccades** (`StutterAnalyzer` : pics isolés > ×médiane → Fluide / Occasionnel / Fréquent ; distinct des 1 % lows) | 🟡 logique testée ; capture des frames (Windows) 🔲 | 92–94 |
| **Nettoyage temporaire** : scan, exclusions (verrouillé/récent) + **plan de suppression confirmée** (jamais d'élément exclu) | 🟡 plan testé ; exécution de la suppression (Windows) 🔲 | 29 |
| **Moindre privilège** : séparation des changements utilisateur / élevés / guidés, **une seule invite UAC** (`ElevationPlanner`) | 🟡 planification testée ; processus assistant élevé (Windows) 🔲 | 10 |
| **Conseil de mode de rendu** (plein écran exclusif, V-Sync en jeu) — guidé, jamais automatisé | ✅ | 65 |
| **Conseil de débit de streaming** (H.264 selon résolution/FPS, plafonné par plateforme) — guidé | 🟡 calcul testé ; encodeur matériel conseillé (73) | 72, 74 |
| **Conseil SSD pour les jeux** (jeux sur HDD → SSD/NVMe) — guidé, gain sur chargements/streaming d'assets, pas sur le FPS soutenu | ✅ | 40–52 |
| **Marge de débit montant pour le streaming** (débit choisi vs upload mesuré → Confortable / Juste / Insuffisant + débit vidéo max confortable) — guidé | 🟡 calcul testé ; mesure réelle du débit montant (Windows) 🔲 | 87, 88 |
| **Marge thermique** (température mesurée vs point de throttling → Frais / Tiède / Chaud / Throttling) — refroidissement guidé | 🟡 calcul testé ; mesure réelle du capteur (Windows) 🔲 | 40–52 |
| **Conseil de source d'alimentation** (`PowerSourceAdvisor` : portable sur batterie → brancher le secteur, le bridage de puissance baisse les fréquences soutenues ; PC fixe sans objet ; pas un gain de FPS) — guidé, calcul testé | 🟡 logique testée ; détection portable/batterie (Windows) 🔲 | 36 |
| **Analyse des journaux système** (regroupe les erreurs récurrentes par source + id, classe par gravité/fréquence/récence) — résume, ne diagnostique pas | 🟡 analyse testée ; lecture réelle du journal Windows 🔲 | 27 |
| **Contexte d'événement en langage clair** (`KnownEventInterpreter` : petit catalogue d'identifiants Windows canoniques — disk, Ntfs, Kernel-Power 41, WHEA, DCOM 10016, … → note + pertinence À examiner / Informatif / Bruit connu / Non répertorié ; distingue un vrai drapeau rouge du bruit connu ; contexte, pas diagnostic, jamais de FPS ; inconnu → honnêtement « non répertorié ») — logique pure testée | 🟡 | 27 |
| **Suggestion de profil** (Général / Compétition / Streaming / Mixte selon jeux et outils de streaming détectés) — suggestion, jamais appliquée seule | 🟡 logique testée ; branchement UI 🔲 | 96 |
| **Stabilité réseau dans le temps** (fenêtre d'échantillons → Stable / Intermittent / Dégradation + pertes, pics, tendance) — constat, pas de cause certaine | 🟡 analyse testée ; prélèvement périodique réel 🔲 | 90 |
| **Priorisation du plan d'action** (ordre explicable : gains sûrs réversibles d'abord, élévation/redémarrage/risque ensuite) — réordonne seulement, aucun score opaque | ✅ | 28 |
| **Garde-fou règle de vérité** (`RecommendationContractValidator` : refuse tout changement automatique non réversible ou tout effet citant un nombre de FPS) | ✅ | 00, 12 |
| **Détecteur partagé de promesse de FPS** (`FpsClaimDetector` : définition canonique réutilisée par le validateur et l'affichage ; laisse passer les formulations honnêtes) | ✅ | 00 |
| **Conseil anti-placebo sur le fichier d'échange** (`PagefileAdvisor` : « géré par le système » recommandé ; déconseille de désactiver le pagefile « pour les FPS ») — guidé, calcul testé | 🟡 logique testée ; lecture de la config (Windows) 🔲 | 21, 00 |
| **Conseil filaire vs Wi-Fi** (Ethernet idéal ; Wi-Fi → filaire recommandé en compétition/streaming, repli 5 GHz/QoS) — guidé, cadré en latence | 🟡 logique testée ; détection du média (Windows) 🔲 | 82, 83 |
| **Bridage SQM du routeur** (caps descendant/montant à ~85–95 % du débit mesuré, cake/fq_codel) contre le bufferbloat — guidé, ne configure pas le routeur | 🟡 calcul testé ; mesure du débit (Windows) 🔲 | 89 |
| **Conseil honnête sur l'algorithme de Nagle** (`NagleAdvisor` : essai conseillé en compétitif, optionnel ailleurs ; dépendant du jeu, non garanti) — guidé, réversible, calcul testé | 🟡 logique testée ; registre réseau (Windows) 🔲 | 85 |
| **Conseil de synchronisation adaptative** (`AdaptiveSyncAdvisor` : G-SYNC/FreeSync/VRR — activer si pris en charge et désactivé ; supprime le tearing, n'augmente pas les FPS) — guidé, calcul testé | 🟡 logique testée ; détection des capacités (Windows/pilote) 🔲 | 53–62 |
| **Conseil de latence d'entrée souris** (`MouseInputAdvisor` : taux de scrutation → 500–1000 Hz conseillé, marginal au-delà) — guidé, cadré en latence, calcul testé | 🟡 logique testée ; lecture du taux (Windows) 🔲 | 67 |
| **Conseil d'accélération souris** (`PointerPrecisionAdvisor` : « Améliorer la précision du pointeur » → désactivation conseillée en compétition pour un déplacement 1:1 ; cadré en constance de visée, pas en FPS) — guidé, réversible, testé | 🟡 logique testée ; lecture de l'état (Windows) 🔲 | 67 |
| **Conseil sur l'espace disque libre** (`DiskSpaceAdvisor` : Confortable / Bas / Critique par % et quantité ; bloquer mises à jour et cache de shaders, pas un gain de FPS) — guidé, calcul testé | 🟡 logique testée ; lecture des octets libres (Windows) 🔲 | 40–52 |
| **Conseil anti-placebo sur la priorité processus** (`ProcessPriorityAdvisor` : Normal recommandé ; Temps réel fortement déconseillé — Windows priorise déjà le premier plan) — guidé, calcul testé | ✅ | 00, 34 |
| **Conseil d'intervalle d'images clés streaming** (`StreamKeyframeAdvisor` : 2 s recommandé, signale « auto » et > 4 s) — guidé (OBS), calcul testé | 🟡 logique testée ; lecture de la config OBS 🔲 | 72, 74 |
| **Rétention sûre des sauvegardes** (`BackupRetentionPlanner` : purge par clé, garde toujours le dernier point de restauration de chaque clé + un historique configurable) — logique pure testée | ✅ | 99, 101 |
| **Vérification de restauration** (`RestoreVerifier` : par sauvegarde, Restaurée / Non restaurée / Inattendue / Non vérifiable ; distingue « encore appliquée » d'une valeur tierce, prudent sur le non lisible) — logique pure testée | ✅ | 101 |
| **Conseil de marge VRAM** (`VramHeadroomAdvisor` : Confortable / Faible / Saturée selon % utilisé ; VRAM saturée → pop-in de textures, baisser textures/résolution, pas un gain de FPS) — guidé, calcul testé | 🟡 logique testée ; usage VRAM temps réel (Windows) 🔲 | 20, 53–62 |
| **Conseil de santé du lien réseau** (`NetworkLinkAdvisor` : Semi-duplex / Débit bas / Correct / Optimal — le semi-duplex est le vrai drapeau rouge ; 100 Mbps suffit pour la latence, pas un gain de FPS) — guidé, calcul testé | 🟡 logique testée ; lecture débit/duplex (Windows) 🔲 | 82, 83 |
| Décodage de la sortie **PresentMon CSV** → temps par image, **regroupés par application** pour isoler le jeu (`PresentMonCsvParser` + `ParseByApplication`/`Primary`, alimente l'analyseur ; lancement de la capture encore 🔲, nécessite Windows) | 🟡 | 92–94 |
| **Protocole d'élévation typé** (`ElevationProtocol` : lot sérialisable/versionné à passer à un assistant élevé, construit à partir des recommandations, validé avant application ; **réconciliation du résultat** `ElevatedResultReconciler` : applique/échec/non-rapporté, règles inattendues, sans faux succès ; processus assistant + écritures HKLM/services encore 🔲, Windows) | 🟡 | 10 |
| **Conseil de qualité du lien Wi-Fi** (`WifiLinkAdvisor` : RSSI + bande 2,4/5/6 GHz → Fort / Correct / Faible / Très faible ; se rapprocher, basculer de bande, filaire conseillé — cadré latence/gigue, jamais FPS ; relevé côté Windows 🔲) | ✅ | 82–83 |
| **Bilan de nettoyage honnête** (`CleanupDeletionReconciler` : espace libéré = seulement les éléments réellement supprimés, échec/ignoré jamais comptés comme gain ; suppression côté Windows 🔲) | 🟡 | 29 |
| **Éligibilité d'une mise à jour** (`UpdateEligibilityGate`, intégrée à `UpdatePlanner` : ne propose pas un paquet que la machine ne peut pas exécuter — architecture incompatible ou build Windows trop ancienne, bloqué même si plus récent ; émulation x86/x64 reconnue et signalée ; détection machine côté Windows 🔲) | 🟡 | 15, 17 |
| **Sortie de streaming adaptée au débit** (`StreamOutputDownscaleAdvisor` : si la sortie visée dépasse le plafond plateforme ou le débit montant, propose la meilleure sortie qui rentre — ex. 1080p60 → 720p30 ; qualité du flux, pas les FPS en jeu ; mesure réelle côté Windows 🔲) | 🟡 | 76, 78 |
| **Santé du flux (images perdues / retardées)** (`StreamHealthAdvisor` : à partir des compteurs d'images d'OBS, isole le goulot dominant — réseau / encodage / rendu, chacun corrigé autrement — verdict + gravité (dès 1 %, sérieux dès 5 %) et conseil guidé ; qualité du direct, jamais les FPS en jeu ; sans données → indéterminé, jamais un faux « sain » ; calcul testé) | 🟡 | 75-80 |
| **Conseil de nettoyage du magasin de composants** (`ComponentStoreAdvisor` : interprète les chiffres de DISM `/AnalyzeComponentStore` en verdict Inutile / Gain modéré / Pertinent ; énonce que l'opération est lente et non pleinement réversible ; guidé, exécution côté Windows 🔲) | 🟡 | 30 |
| **Conseil sur l'Assistant Stockage** (`StorageSenseAdvisor` : config (activé, cadence, temporaires, rétention corbeille/Téléchargements) → Désactivé / Téléchargements à risque / Configuration sûre ; nettoyage AUTOMATIQUE de Windows, distinct du nettoyage manuel ; signale en priorité la suppression auto du dossier Téléchargements (installeurs/mods/clips) → « Jamais » ; hygiène de maintenance, PAS un réglage de FPS ; lecture seule, guidé, ne modifie rien) — logique pure testée | ✅ | 30 |
| **Réglage de la carte réseau** (`NetworkAdapterTuningAdvisor` : désactiver les économies d'énergie qui ajoutent de la latence — EEE / Green Ethernet / Selective Suspend — pour le compétitif/streaming ; laisse les vrais compromis — Interrupt Moderation, Flow Control — tels quels ; latence/gigue, pas de FPS ; écriture côté Windows 🔲) | 🟡 | 82, 83 |
| **Épinglage de l'éditeur (signature)** (`SignatureAcceptancePolicy` : une signature « valide » ne suffit pas — le signataire doit être l'éditeur attendu, par sujet exact et/ou empreinte épinglée ; refuse non signé / non fiable / mauvais éditeur / certificat inattendu ; défense en profondeur après le SHA-256 ; WinVerifyTrust côté Windows 🔲) | 🟡 | 17 |
| **Plan de restauration** (`RestorePlanner` : une opération par clé vers son état d'origine — la sauvegarde la plus ancienne, jamais un intermédiaire ; « valeur absente » → suppression ; se compose avec la sélection par jeu pour « restaurer un jeu » ; écriture + vérification côté Windows 🔲) | ✅ | 69, 99, 101 |
| **Prévisualisation avant restauration** (`RestorePreview` : confronte le plan à l'état actuel et dit, AVANT confirmation, ce qui changerait — Réécriture / Déjà à l'origine / Suppression / État inconnu, compteurs cohérents ; honnête sur « déjà absent » vs « non lisible ») — logique pure testée | ✅ | 69, 101 |
| **Bilan de redémarrage après application** (`RebootRequirementSummarizer` : classe chaque changement en Effet immédiat / En attente de redémarrage / Non appliqué / Indéterminé — un changement appliqué exigeant un redémarrage, ex. HAGS, n'est jamais montré comme actif avant le redémarrage) — logique pure testée | ✅ | 04, 10 |
| **Graphe de dépendances des services** (`ServiceDependencyGraph` : impact transitif complet — ce dont un service a besoin et ce qui casserait s'il s'arrêtait ; complète les dépendants directs du portail de rétrogradation ; insensible à la casse, trié, robuste aux cycles) — logique pure testée | ✅ | 26, 33 |
| **Rapport d'impact de rétrogradation** (`ServiceChangeImpactAnalyzer` : réunit « est-ce permis ? » (portail) et « que casserait-on ? » (graphe), en isolant les dépendants transitifs actuellement actifs — réellement concernés, démarrables à la demande en « Manuel ») — logique pure testée | ✅ | 26, 33 |
| **Conseil d'intégrité système** (`IntegrityCheckAdvisor` : d'un état normalisé SFC/DISM — Sain / Réparable / Corrompu / … — recommande l'étape suivante guidée (CheckHealth → ScanHealth → RestoreHealth) avec gravité ; n'exécute jamais SFC/DISM, ne promet aucune réparation) + **lecture de la sortie DISM** (`DismHealthOutputParser` : phrases canoniques → état, code de sortie non nul ou texte non reconnu → Indéterminé, jamais un faux « sain ») + **lecture de la sortie SFC** (`SfcScanInterpreter` : issue + conseil guidé, le non-réparé oriente vers DISM, non reconnu par défaut) + **bilan combiné** (`SystemIntegrityReport` : fusionne SFC/DISM en un verdict + une action, priorité au signal le plus prudent, « sain » seulement sur signal positif) — logique pure testée | 🟡 | 39 |
| **Parsing défensif de la réponse élevée** (`ElevationProtocol.DeserializeResult`/`ValidateResult` : la sortie de l'assistant privilégié est une source séparée — un JSON malformé ou une issue inconnue donne `null` = échec, jamais un crash ; refus de schéma inattendu / résultat vide / identifiant en double avant réconciliation) | ✅ | 10 |
| **Portail de comparabilité des captures** (`CaptureComparabilityGate` : refuse de comparer avant/après si ce n'est pas la même application, si trop d'images perdues contaminent la mesure, ou si une capture est trop courte ; verdict Comparable / avec réserves / Non comparable — empêche un « gain » tiré de données non comparables, avant `FrametimeComparer`) | ✅ | 03, 70 |
| **Retrait d'échauffement des captures** (`FrametimeTrimmer` : écarte les premières secondes — chargement / compilation de shaders non représentatifs — par fenêtre de temps explicite, sans jamais rendre la mesure non concluante ; alimente `FrametimeAnalyzer`) | ✅ | 03, 92–94 |
| **Conclusion de perf validée** (`ValidatedPerformanceReport` : compose le portail de comparabilité et la comparaison statistique en un verdict — Gain / Recul / Aucun changement / Pas assez de données / Non comparables ; si le portail bloque, refuse d'afficher le « +X FPS » du comparateur et renvoie « non comparables » + raisons ; conserve et joint les réserves) — logique pure testée | ✅ | 95, 70, 03 |
| **Portail de rétrogradation de service** (`ServiceDemotionGate` : valide une bascule Auto → Manuel avant toute écriture — seulement les services tiers, jamais Microsoft/pilote/sécurité/Boot, jamais « Désactivé », signale les dépendants ; écriture côté Windows 🔲) | ✅ | 26, 33 |
| **Confinement des chemins de nettoyage** (`CleanupPathSafety` : garde-fou pur sans I/O refusant toute suppression hors d'une racine autorisée — normalisation lexicale des `..`/séparateurs/casse, refuse la racine elle-même, les remontées hors racine ou au-dessus du disque, le relatif et l'UNC ; invariant dur avant toute suppression Windows 🔲) | ✅ | 29 |
| **Confinement des écritures registre** (`RegistryWriteTargetPolicy` : garde-fou pur confinant toute écriture à une clé sanctionnée — normalisation des alias de ruche/séparateurs/casse + convention « clé\|valeur », refuse ruche inconnue, ruche seule, clé hors allowlist ; pendant registre de `CleanupPathSafety`, avant toute écriture Windows 🔲) | ✅ | 09, 10 |
| **Liste blanche curée des clés de registre** (`SanctionedRegistryKeys` + invariant : chaque cible de registre émise par le catalogue réel est vérifiée sanctionnée — une règle hors périmètre casse le test) | ✅ | 09, 10 |
| **Filtrage de confinement à la frontière d'élévation** (`ElevatedRegistryScreen` : avant application par l'assistant élevé, écarte du lot toute écriture de registre hors des clés sanctionnées ; `Confine` renvoie le lot sûr en conservant identité et schéma — protège l'exécution, là où l'invariant protège le catalogue) | ✅ | 09, 10 |
| **Confinement des services à la frontière d'élévation** (`ElevatedServiceScreen` + `SanctionedServices` : pendant du filtrage registre pour les changements de type de démarrage de service, confronte chaque opération de service à une liste blanche de noms ; **refus par défaut** — la liste est vide tant qu'aucune règle revue n'en a besoin, donc toute opération de service est écartée ; la sûreté d'une rétrogradation reste décidée par `ServiceDemotionGate` à la planification) | ✅ | 09, 10 |
| **Confinement des tâches planifiées à la frontière d'élévation** (`ElevatedScheduledTaskScreen` + `SanctionedScheduledTasks` : pendant exact pour les opérations d'activation/désactivation de tâche planifiée, confronte chaque opération à une liste blanche de chemins ; **refus par défaut** — liste vide tant qu'aucune règle revue n'en a besoin ; ne laisse plus à confiner à la frontière que `StartupItemEnabled` et `PowerPlan`) | ✅ | 09, 10 |
| **Confinement des éléments de démarrage à la frontière d'élévation** (`ElevatedStartupItemScreen` + `SanctionedStartupItems` : pendant exact pour les opérations d'activation/désactivation d'élément de démarrage, confronte chaque opération à une liste blanche d'identifiants ; **refus par défaut** — liste vide, le tri du démarrage reste guidé ; ne laisse plus à confiner à la frontière que `PowerPlan`) | ✅ | 09, 10 |
| **Confinement des plans d'alimentation à la frontière d'élévation** (`ElevatedPowerPlanScreen` + `SanctionedPowerPlans` : pendant exact pour l'activation d'un schéma d'alimentation, confronte chaque opération à une liste blanche d'identifiants (GUID/nom) ; **refus par défaut** — liste vide, le conseil d'alimentation reste guidé ; **avec ce filtre, les 5 types de changement élevé sont tous confinés par liste blanche à la frontière**) | ✅ | 09, 10 |
| **Préparation réseau (synthèse)** (`NetworkReadinessReport` : compose la qualité de connexion et le bufferbloat en un verdict Prête / Utilisable / Limite / Pas prête + une action prioritaire ; le verdict suit le pire des deux axes ; l'étape vise le problème dominant ; cadré latence/gigue/pertes, jamais FPS, n'applique rien) — logique pure testée | ✅ | 84, 85 |
| **Bilan de résolution DNS** (`DnsResolverAdvisor` : des mesures de l'audit → verdict Rapide / Correct / Lent / Défaillant / Inconnu, pire entre latence et fiabilité ; honnête : un DNS lent retarde le matchmaking/la connexion aux serveurs, pas la latence en partie ; guidé, ne change pas le DNS) — logique pure testée | ✅ | 86 |
| **Tendance thermique dans le temps** (`ThermalTrendAnalyzer` : sur une fenêtre de mesures — pic passager vs chaleur soutenue — verdict Stable frais / Pics occasionnels / Chaleur soutenue / Throttling + tendance à la hausse, pic, marge minimale ; décrit la période mesurée, aucune cause certaine, jamais de FPS ; refroidissement guidé) — logique pure testée | 🟡 | 40–52 |
| **Interprétation du statut SMART** (`SmartStatusInterpreter` : chaîne brute — « OK », « Pred Fail », « Degraded », … — → Sain / Avertissement / Échec / Inconnu + conseil ; un échec = « SAUVEGARDER IMMÉDIATEMENT », l'app ne touche pas au disque ; statut vide/non reconnu → inconnu, jamais FPS) — logique pure testée | ✅ | 46 |
| **Conseil de capacité mémoire** (`MemoryCapacityAdvisor` : RAM installée + scénario → Juste / Suffisante / Confortable / Large / Inconnue ; base 16 Gio pour le jeu, 32 Gio pour le streaming ; cadré en pagination/à-coups, jamais en FPS ; informatif, l'app n'ajoute pas de RAM) — logique pure testée | ✅ | 21, 44 |
| **Projection du bénéfice d'un nettoyage** (`CleanupBenefitProjector` : projette le verdict d'espace avant/après un volume récupérable — Franchit vers confortable / Améliore / Marginal / Déjà confortable ; si ça ne change rien, le dit et oriente vers désinstallation/déplacement, ne survend pas, jamais FPS) — logique pure testée | ✅ | 29 |
| **Conseil d'adéquation des cœurs CPU** (`CpuCoreAdvisor` : cœurs + scénario → Juste / Convenable / Confortable / Large / Inconnu ; base 6 cœurs pour le jeu, 8 pour le streaming ; cadré en « CPU goulot », jamais en gain de FPS garanti, note SMT ; informatif) — logique pure testée | ✅ | 19 |
| **Conseil de capacité VRAM** (`VramCapacityAdvisor` : VRAM + palier de résolution (1080p/1440p/4K) → Juste / Convenable / Confortable / Large / Inconnu ; seuils par palier ; distinct du `%` utilisé temps réel ; VRAM juste = pop-in/saccades, levier = textures/résolution, jamais FPS) — logique pure testée | ✅ | 20 |
| **Synthèse de capacité matérielle** (`HardwareCapacityReport` : compose mémoire + cœurs CPU + VRAM en un verdict global par maillon faible — Prêt / Convenable / Juste / Indéterminé, axe le plus juste nommé ; pas de compensation, axe non situé signalé, jamais FPS) — logique pure testée | ✅ | 19, 20, 21, 44 |
| **Conseil d'adéquation de la fréquence d'écran** (`RefreshRateAdvisor` : fréquence max + scénario → Basse / Convenable / Bonne / Très élevée / Inconnue ; jeu rapide plus exigeant, mixte rangé avec compétitif ; distinct du panneau bloqué sous sa fréquence et de la limite de FPS ; caractéristique matérielle, jamais FPS) — logique pure testée | ✅ | 23, 67 |
| **Régularité moyenne ↔ 1 % low** (`FrametimeConsistencyGrader` : interprète le rapport 1%low/moyenne → Régulière / Correcte / Irrégulière / Très irrégulière / Inconnue ; distinct du compteur de pics ; un 1 % low très sous la moyenne = saccades malgré une belle moyenne, pousse vers la régularité ; 1%low > moyenne = incohérent → inconnu) — logique pure testée | ✅ | 92–94 |
| **Conseil de plan d'alimentation** (`PowerPlanAdvisor` : schéma actif (Économie / Équilibré / Performances élevées / ultimes) × scénario × source → Idéal / Convenable / Trop bridé / Trop gourmand / Inconnu ; Équilibré bon défaut, Performances élevées utiles en compétition sur secteur seulement ; cadré en stabilité fréquences/latence/autonomie, jamais FPS) — logique pure testée | ✅ | 36 |
| **Synthèse de la chaîne d'entrée** (`InputLatencyReport` : compose taux de scrutation + accélération souris → Prête / Réglage optionnel / À régler, actions ordonnées (visée 1:1 d'abord) ; l'état suit le point le plus faible, un choix personnel n'est pas une action ; latence/constance de visée, jamais FPS) — logique pure testée | ✅ | 63–70 |
| **Conseil de fraîcheur du point de restauration** (`RestorePointAdvisor` : horodatage + instant → Aucun / Ancien / Vieillissant / Récent (< 24 h, < 7 j) ; avant d'appliquer, dit s'il faut en créer un d'abord ; un horodatage dans le futur = non fiable, pas « récent » ; filet de sécurité réversible) — logique pure testée | ✅ | 99, 100 |
| **Conseil de débit audio de streaming** (`StreamAudioBitrateAdvisor` : kbps + contenu (voix / jeu+voix / musique) → Trop bas / Bon / Généreux / Excessif / Inconnu ; l'audio partage le débit montant avec la vidéo, au-delà d'un seuil le gain est inaudible ; qualité sonore du direct, jamais FPS) — logique pure testée | ✅ | 72, 74 |
| **Verdict du support de stockage des jeux** (`GameDriveMediaAdvisor` : type de média (NVMe/SSD/HDD, chaînes ou codes MSFT 3/4/5) → Idéal / Bon / Amélioration conseillée / Inconnu ; complète `StorageMediaRule` par la lecture positive ; SSD = confort (chargements, saccades), pas FPS soutenu) — logique pure testée | ✅ | 46 |
| **Analyse de goulot GPU/CPU** (`GpuCpuBoundAnalyzer` : utilisation GPU/CPU (+ limite FPS) → Limité GPU / Limité CPU / Bridé par limite FPS / Sous-utilisé / Inconnu ; GPU saturé = normal pour le max d'images, le % CPU global masque un goulot mono-thread (dit), sous-utilisé → investiguer ; rapporte des %, jamais FPS) — logique pure testée | ✅ | 91 |
| **Conseil de conflits d'overlays** (`OverlayConflictAdvisor` : repère les apps qui peuvent injecter un overlay (RTSS, Afterburner, Discord, Game Bar, Overwolf, Medal, XSplit) → Aucun / Faible / Élevé ; nom exact (pas de faux positif), plusieurs injecteurs = risque de conflits de hook + mise en garde anti-triche ; ne désactive rien, jamais FPS) — logique pure testée | ✅ | 25, 68 |
| **Bilan de session en direct** (`LiveSessionDiagnostic` : compose régularité de cadence + goulot GPU/CPU → Fluide / Légères saccades / Saccades marquées / Indéterminé ; explique les saccades PAR le goulot ; rapporte la cadence (img/s), suit la régularité pas la moyenne ; n'applique rien) — logique pure testée | ✅ | 91, 92, 94 |
| **Conseil de latence DPC** (`DpcLatencyAdvisor` : latence DPC max en µs (style LatencyMon) → Bon / Correct / Élevé / Problématique / Inconnu ; latence haute = un pilote monopolise le CPU → craquements audio/saccades, pas FPS ; oriente vers LatencyMon + pistes pilotes, ne touche aucun pilote) — logique pure testée | ✅ | 27 |
| **Conseil de résolution du minuteur** (`TimerResolutionAdvisor`, anti-placebo : résolution (ms) + horloge de plateforme forcée + scénario → Défaut sain / Minuteur fin actif / Horloge de plateforme forcée / Inconnu ; forcer `useplatformclock`/HPET augmente la latence (à défaire), Win11 gère la résolution par processus, forcer 0,5 ms = placebo ; ne touche NI BCD NI minuteur, jamais FPS) — logique pure testée | ✅ | 34 |
| **Conseil de mode audio exclusif/partagé** (`AudioExclusiveModeAdvisor` : réglage « contrôle exclusif » + scénario → Défaut adapté / Mixage menacé / Partagé pour le mixage ; vrai compromis — exclusif = latence marginale mais casse le mixage (Discord/alertes/OBS), streaming → garder partagé ; concerne le son pas les FPS ; guidé, ne modifie rien) — logique pure testée | ✅ | 73, 74 |
| **Conseil de cohérence des fréquences d'échantillonnage audio** (`AudioSampleRateAdvisor` : formats partagés des périphériques + scénario → Inconnu / Périphérique unique / Cohérent / Alignement recommandé ; fréquences divergentes → Windows rééchantillonne → crachotements/désynchro, surtout quand plusieurs sources alimentent un même encodeur ; alignement sur 48 kHz (standard vidéo, défaut OBS) ; qualité et cohérence, PAS performance ni FPS ; ne nag pas si déjà cohérent ; périphérique illisible ignoré ; guidé, ne modifie rien) — logique pure testée | ✅ | 73, 74 |
| **Synthèse de la chaîne de latence locale** (`LocalLatencyChainReport` : compose entrée + latence système (DPC) + fréquence d'écran → Au mieux / Correct / À améliorer + maillon le plus faible + actions priorisées ; qualitatif, aucun total en ms inventé, réseau à part, maillons non mesurés signalés ; jamais FPS) — logique pure testée | ✅ | 91, 92 |
| **Estimation de bande passante du lien écran** (`DisplayLinkBandwidthAdvisor` : résolution + fréquence + standard (HDMI/DP/DVI par version) → Suffisant / Limite / Insuffisant / Inconnu ; repère l'écran bridé par un câble/port trop limité ; estimation hors DSC (signalée), DSC notée quand elle pourrait aider ; Hz portés, jamais FPS ; ne change rien) — logique pure testée | ✅ | 23 |
| **Conseil de strobe du rétroéclairage** (`BacklightStrobingAdvisor` : support ULMB/MBR/BFI + synchro adaptative + scénario → Non proposé / À essayer en compétition / À laisser (incompatible VRR) / Préférence ; vrai compromis — luminosité, scintillement, exclusivité avec G-Sync/FreeSync ; à essayer pas d'office ; netteté pas FPS ; OSD, l'app ne touche à rien) — logique pure testée | ✅ | 23 |
| **Conseil d'overdrive / temps de réponse** (`MonitorOverdriveAdvisor` : artefact rapporté (ghosting / traînage inverse) → Bien calibré / Monter / Baisser / Inconnu ; anti-placebo « le plus fort n'est pas le mieux » ; netteté en mouvement pas performance, jamais FPS ; réglage OSD de l'écran, l'app ne touche à rien) — logique pure testée | ✅ | 23 |
| **Conseil de plage de couleurs** (`ColorRangeAdvisor` : plage de sortie (complète 0-255 / limitée 16-235) + écran ou TV → Complète correcte / Limitée sur écran PC / Limitée sur TV / Inconnu ; corrige les noirs délavés en HDMI, reconnaît le cas TV ; justesse des couleurs pas performance, jamais FPS ; ne modifie rien) — logique pure testée | ✅ | 23 |
| **Conseil Resizable BAR / SAM** (`ResizableBarAdvisor` : support GPU + état + préparation plateforme (UEFI/Above 4G) → Activé / Désactivé mais compatible / Plateforme non prête / Non compatible ; bénéfice VARIABLE selon les jeux (parfois nul/négatif), jamais de FPS promis ; s'active au BIOS, l'app n'y touche pas) — logique pure testée | ✅ | 20 |
| **Conseil anti-interruption Windows Update** (`WindowsUpdateInterruptionAdvisor` : heures d'activité + scénario → Protégé / Configurer les heures d'activité / Défaut acceptable ; évite un redémarrage en pleine partie via heures d'activité / suspension temporaire, SANS jamais désactiver Windows Update (sécurité) ; interruption pas performance, jamais FPS ; ne modifie rien) — logique pure testée | ✅ | 34 |
| **Conseil Assistant de concentration** (`FocusAssistAdvisor` : règle auto « quand je joue » + scénario → Déjà active / Activation conseillée / Préférence ; évite les notifications en jeu (et sur la capture en streaming) ; confort/confidentialité pas performance, jamais FPS ; ne modifie rien) — logique pure testée | ✅ | 34 |
| **Conseil de raccourcis d'accessibilité** (`AccessibilityShortcutAdvisor` : repère les raccourcis clavier (Touches rémanentes Maj ×5, Touches filtres, Touches bascule) qui surgissent en jeu → Aucun / Désactivation conseillée ; désactive le raccourci en gardant la fonction ; confort pas performance, jamais FPS ; ne modifie rien) — logique pure testée | ✅ | 34 |
| Tests unitaires du moteur (**1545, verts**) | ✅ | 103 |
| **Invariant d'honnêteté transversal** : un test vérifie qu'aucun conseiller guidé ne promet de FPS (via `FpsClaimDetector`) ; **garde-fou de catalogue par réflexion** : tout nouveau `*Advisor` doit être enregistré comme revu, sinon le test échoue | ✅ | 00, 103 |
| **Conseils NVIDIA guidés** : Reflex / mode faible latence (`NvidiaReflexAdvisorRule`) **+ mode d'alimentation « performance maximale »** (`NvidiaPowerModeRule`, compétition/mixte, coût conso/chaleur assumé, jamais de FPS promis) — réglés dans le panneau NVIDIA, pas par l'app | ✅ | 53, 55, 56 |
| NVIDIA *appliqué* via NVAPI (profils par application, bascule auto), réglages OBS/streaming appliqués | 🔲 spécifiés, non implémentés (affichés honnêtement « à venir ») | 53–62, 75–80 |
| **Décision de mise à jour** (version/manifeste : à jour / disponible / requise, pas de rétrogradation) **+ vérification d'intégrité SHA-256** (`UpdateIntegrityVerifier`, comparaison en temps constant, intégrité ≠ authenticité) **+ validation du manifeste** (`ReleaseManifestValidator` : min ≤ dernière, URL absolue HTTPS, SHA-256 bien formé) **+ orchestration** (`UpdatePlanner` : valider avant de faire confiance, proposer/exiger, jamais silencieux) | 🟡 décision + intégrité + manifeste + orchestration testés ; téléchargement + signature Authenticode + installateur 🔲 | 17 |
| Installateur signé | 🔲 à faire | 16 |

Voir [`docs/STATUS.md`](docs/STATUS.md) pour le détail fiche par fiche, et
[`docs/CHEMIN-VERS-LA-SORTIE.md`](docs/CHEMIN-VERS-LA-SORTIE.md) pour la checklist
honnête de ce qu'il reste à faire sur Windows avant une sortie.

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

Détails complets : [`docs/BUILD.md`](docs/BUILD.md) · Conception : [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) · Guide utilisateur : [`docs/GUIDE-UTILISATEUR.md`](docs/GUIDE-UTILISATEUR.md)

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
