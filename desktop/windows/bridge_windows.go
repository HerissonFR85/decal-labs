package main

import (
	"fmt"
	webview2 "github.com/jchv/go-webview2"
	"golang.org/x/sys/windows"
	"os"
	"path/filepath"
	"runtime"
	"strings"
	"unsafe"
)

var shell = windows.NewLazySystemDLL("shell32.dll")
var user32 = windows.NewLazySystemDLL("user32.dll")
var ole32 = windows.NewLazySystemDLL("ole32.dll")

type browseInfo struct {
	owner    uintptr
	root     uintptr
	display  *uint16
	title    *uint16
	flags    uint32
	callback uintptr
	param    uintptr
	item     int32
}

var chooserCallback = windows.NewCallback(func(hwnd, msg, lparam, data uintptr) uintptr {
	if msg == 1 && data != 0 {
		user32.NewProc("SendMessageW").Call(hwnd, 1127, 1, data)
	}
	return 0
})

func pickFolder(owner uintptr, title, initial string) (string, error) {
	var name, path [260]uint16
	label, _ := windows.UTF16PtrFromString(title)
	start, _ := windows.UTF16PtrFromString(initial)
	bi := browseInfo{owner: owner, display: &name[0], title: label, flags: 0x001 | 0x040, callback: chooserCallback, param: uintptr(unsafe.Pointer(start))}
	pidl, _, _ := shell.NewProc("SHBrowseForFolderW").Call(uintptr(unsafe.Pointer(&bi)))
	runtime.KeepAlive(start)
	runtime.KeepAlive(label)
	runtime.KeepAlive(bi)
	if pidl == 0 {
		return "", nil
	}
	defer ole32.NewProc("CoTaskMemFree").Call(pidl)
	ok, _, _ := shell.NewProc("SHGetPathFromIDListW").Call(pidl, uintptr(unsafe.Pointer(&path[0])))
	if ok == 0 {
		return "", fmt.Errorf("choisis un dossier local valide")
	}
	return windows.UTF16ToString(path[:]), nil
}
func defaultExportFolder() string {
	home, e := os.UserHomeDir()
	if e != nil {
		return ""
	}
	eai := filepath.Join(home, "AppData", "LocalLow", "Colossal Order", "Cities Skylines II", "ModsData", "ExtraAssetsImporter")
	if info, e := os.Stat(eai); e == nil && info.IsDir() {
		return eai
	}
	if p := filepath.Join(home, "Desktop"); isDir(p) {
		return p
	}
	return home
}
func isDir(p string) bool { i, e := os.Stat(p); return e == nil && i.IsDir() }
func installExportBridge(w webview2.WebView) error {
	var dest, one, lastRoot string
	var count int
	var english bool
	if err := w.Bind("studioSetLanguage", func(lang string) { english = lang == "en" }); err != nil {
		return err
	}
	choose := func(category string, reselect bool, format string) (map[string]string, error) {
		dest, one, count = "", "", 0
		if format != formatModern {
			return nil, fmt.Errorf("seul le nouvel EAI est pris en charge")
		}
		if !validExportCategory(category, format) {
			return nil, fmt.Errorf("catégorie inconnue")
		}
		if !reselect && lastRoot != "" {
			var err error
			if dest, err = makeExportCategory(lastRoot, category, format); err == nil {
				return map[string]string{"path": dest}, nil
			}
		}
		initial := defaultExportFolder()
		if isDir(lastRoot) {
			initial = lastRoot
		}
		label := "Choisis le dossier ExtraAssetsImporter, Decals ou Decals/" + category
		if english {
			label = "Choose the ExtraAssetsImporter folder, Decals, or Decals/" + category
		}
		root, err := pickFolder(uintptr(w.Window()), label, initial)
		if err != nil || root == "" {
			return nil, err
		}
		dest, err = makeExportCategory(root, category, format)
		if err != nil {
			return nil, err
		}
		lastRoot = root
		return map[string]string{"path": dest}, nil
	}
	if err := w.Bind("studioChooseExport", choose); err != nil {
		return err
	}
	if err := w.Bind("studioWriteEAI", func(r exportRequest) (exportResult, error) {
		if dest == "" {
			return exportResult{}, fmt.Errorf("aucun dossier choisi")
		}
		if count >= 1000 {
			return exportResult{}, fmt.Errorf("lot limité à 1 000 fichiers")
		}
		result, err := writeDecal(dest, r)
		if err == nil {
			count++
			one = filepath.Join(dest, result.Name)
		}
		return result, err
	}); err != nil {
		return err
	}
	return w.Bind("studioFinishEAI", func() error {
		folder := dest
		if count == 1 {
			folder = one
		}
		dest, one = "", ""
		wrote := count
		count = 0
		if wrote < 1 || folder == "" {
			return nil
		}
		if !isDir(folder) || !strings.HasPrefix(strings.ToLower(filepath.Clean(folder)), strings.ToLower(filepath.VolumeName(folder))) {
			return fmt.Errorf("dossier introuvable")
		}
		return openLocal(folder)
	})
}
