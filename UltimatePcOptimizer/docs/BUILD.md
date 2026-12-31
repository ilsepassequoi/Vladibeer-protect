# Compilation, exécution et distribution

## Prérequis

- **.NET 8 SDK** (LTS) — https://dotnet.microsoft.com/download
- Pour **exécuter** l'application : **Windows 11 64 bits**
  (WPF nécessite Windows à l'exécution).
- Pour **compiler** : Windows, macOS ou Linux (voir « compilation croisée »).

## Compiler et tester le cœur (toutes plateformes)

Le projet `Core` et ses tests ne dépendent pas de Windows et se compilent partout :

```bash
dotnet build src/UltimatePcOptimizer.Core
dotnet test  tests/UltimatePcOptimizer.Core.Tests
```

## Lancer l'application (Windows)

```bash
dotnet run --project src/UltimatePcOptimizer.App
```

Ou ouvrir `UltimatePcOptimizer.sln` dans Visual Studio 2022 (charge de travail
« Développement .NET Desktop ») et lancer le projet `UltimatePcOptimizer.App` (F5).

## Produire l'EXE Windows autonome

EXE **autonome, fichier unique** (ne nécessite aucun .NET installé sur la machine
cible — conforme à la fiche 16 : « démarre sans environnement Python ») :

```bash
dotnet publish src/UltimatePcOptimizer.App ^
  -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true
```

Résultat : `src/UltimatePcOptimizer.App/bin/Release/net8.0-windows/win-x64/publish/UltimatePcOptimizer.exe`

Variante **dépendante du framework** (plus légère, .NET 8 Desktop Runtime requis
sur la cible) : retirer `--self-contained true -p:PublishSingleFile=true`.

## Compilation croisée (CI non-Windows)

On peut **compiler** (pas exécuter) depuis Linux/macOS en ajoutant
`-p:EnableWindowsTargeting=true`. C'est ainsi que ce socle a été vérifié en CI :

```bash
dotnet build UltimatePcOptimizer.sln -p:EnableWindowsTargeting=true
```

## Signature (fiche 16)

Signer l'EXE et l'installateur quand un certificat de signature de code est
disponible :

```bash
signtool sign /fd SHA256 /tr http://horodatage-du-fournisseur /td SHA256 ^
  /a UltimatePcOptimizer.exe
```

Ne **jamais** désactiver SmartScreen/Defender pour faciliter l'installation
(fiche 16) : la bonne réponse est la signature + la réputation.

## Installateur (à venir — fiche 16)

L'installateur/désinstalleur (WiX ou MSIX) n'est pas encore inclus dans ce socle.
Recommandation : **MSIX** pour l'installation/désinstallation propre et les mises à
jour vérifiées (fiche 17), ou **WiX** pour un MSI classique.
