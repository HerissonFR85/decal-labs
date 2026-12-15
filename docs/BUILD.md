# Compiler et tester / Build and test

Les commandes ci-dessous reconstruisent l’éditeur local et le programme Windows x64. / These commands rebuild the local editor and the Windows x64 program.

## Préparer l’interface / Build the UI

Utiliser Node.js (version 22 ou 24) et Go 1.25.5 ou version compatible. Depuis la racine du dépôt :  
Use Node.js (22 or 24) and Go 1.25.5 or a compatible later version. From the repository root:

```sh
node tools/build-standalone.mjs
node tools/build-windows-ui.mjs
```

Le premier script produit `dist/Decal-Labs.html`, l’éditeur autonome pour le navigateur. Le second produit `desktop/windows/studio.html`, intégré à l’exécutable par Go. L’export en dossiers EAI n’est disponible que dans le programme Windows.  
The first script creates `dist/Decal-Labs.html`, the standalone browser editor. The second prepares `desktop/windows/studio.html`, which Go embeds in the executable. The EAI folder writer is only available in the Windows program.

## Windows x64

Sous PowerShell / In PowerShell:

```powershell
Set-Location desktop/windows
$env:GOOS = 'windows'
$env:GOARCH = 'amd64'
$env:CGO_ENABLED = '0'
go build -buildvcs=false -mod=readonly -trimpath -ldflags '-s -w -H=windowsgui' -o ../../Decal-Labs.exe .
```

Ou depuis un shell compatible POSIX / Or from a POSIX-compatible shell:

```sh
cd desktop/windows
GOOS=windows GOARCH=amd64 CGO_ENABLED=0 go build -buildvcs=false -mod=readonly -trimpath -ldflags '-s -w -H=windowsgui' -o ../../Decal-Labs.exe .
```

Le binaire utilise Microsoft Edge WebView2 Runtime sur le PC cible. La ressource d’icône et le manifeste DPI sont déjà présents dans le dépôt ; pour les régénérer, lancer `python3 tools/windows-icon-resource.py` depuis la racine avec Python et Pillow installés.  
The executable uses Microsoft Edge WebView2 Runtime on the target machine. The icon resource and DPI manifest are already included; to regenerate them, run `python3 tools/windows-icon-resource.py` from the repository root with Python and Pillow installed.

## Tests

Depuis la racine / From the repository root:

```sh
node --test tests/engine.test.cjs
(cd desktop/windows && go test ./...)
```

Exécuter Go avec le système hôte par défaut pour les tests ; si les variables de compilation croisée sont encore définies dans PowerShell, réinitialiser `GOOS`, `GOARCH` et `CGO_ENABLED` ou ouvrir un nouveau terminal.  
Run Go with the default host settings for tests; if PowerShell still has the cross-build environment variables set, clear `GOOS`, `GOARCH` and `CGO_ENABLED` or open a fresh terminal.

Avec Playwright et Chromium installés localement, reconstruire l’interface puis lancer :  
With Playwright and Chromium installed locally, rebuild the UI and run:

```sh
STUDIO_ENTRY=desktop/windows/studio.html node tests/browser.cjs
node tests/language.cjs
node tests/catalogue-pages.cjs
node tests/high-dpi.cjs
```

`CHROMIUM_PATH` peut pointer vers une installation Chromium compatible. Les tests navigateur simulent le pont Windows ; les tests Go vérifient séparément l’écriture en dossiers. Ces tests ne remplacent pas un essai du programme sur Windows ni la vérification d’un export dans Cities: Skylines II.  
`CHROMIUM_PATH` can point to a compatible Chromium installation. Browser tests simulate the Windows bridge, while Go tests exercise folder writes separately. These tests are not a substitute for running the Windows program or verifying an export in Cities: Skylines II.
