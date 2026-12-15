# Décal Labs · Windows x64

Le lanceur Go embarque l’éditeur et ouvre une fenêtre avec **Microsoft Edge WebView2 Runtime**. Il n’installe pas le runtime, ne demande pas les droits administrateur et ne contacte pas de serveur pour éditer ou exporter des décalques. Le HTML embarqué et le profil WebView2 se trouvent dans le cache local de l’utilisateur. Le dossier d’export est choisi par l’utilisateur ; les décalques existants ne sont pas écrasés.

The Go launcher embeds the editor and opens a desktop window through **Microsoft Edge WebView2 Runtime**. It does not install the runtime, need administrator rights, or contact a server to edit or export decals. The embedded HTML and the WebView2 profile are staged in the current user’s local cache. Exports go to the folder the user chooses, and existing decals are not overwritten.

- [Compilation et tests / Build and tests](../../docs/BUILD.md)
- [Vérifier un export dans CS2 / Test an export in CS2](../../docs/IN_GAME_ACCEPTANCE.md)
- [Avis de licence des dépendances / Third-party notices](notices/)

L’exécutable distribué est non signé. Si WebView2 manque, le programme propose d’ouvrir l’éditeur local hors ligne dans le navigateur, sans export natif en dossiers. L’icône et le manifeste Per-Monitor DPI sont inclus dans `rsrc_windows_amd64.syso`. Depuis la racine du dépôt, régénérer cette ressource avec `python3 tools/windows-icon-resource.py` (Python et Pillow).

The distributed executable is unsigned. If WebView2 is unavailable, the launcher offers to open the local offline editor in the browser, without native folder export. The icon and per-monitor DPI manifest are bundled in `rsrc_windows_amd64.syso`. From the repository root, regenerate the resource with `python3 tools/windows-icon-resource.py` (Python and Pillow).
