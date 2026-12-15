package main

import (
	_ "embed"
	"fmt"
	"os"
	"path/filepath"
	"runtime"
	"strings"
	"unsafe"

	webview2 "github.com/jchv/go-webview2"
	"github.com/jchv/go-webview2/webviewloader"
	"golang.org/x/sys/windows"
)

//go:embed studio.html
var editor []byte

const title = "Décal Labs · Beta V1.1"

func main() {
	runtime.LockOSThread()
	cache, err := os.UserCacheDir()
	if err != nil {
		showError(err)
		return
	}
	data := filepath.Join(cache, "La Fabrik Pixels", "CS2 Decal Studio")
	entry, err := stageEditor(data, editor)
	if err != nil {
		showError(err)
		return
	}
	target, err := fileURL(entry)
	if err != nil {
		showError(err)
		return
	}
	if len(os.Args) == 2 && strings.EqualFold(os.Args[1], "--browser") {
		if err = openLocal(entry); err != nil {
			showError(err)
		}
		return
	}
	runtimeVersion, err := webviewloader.GetInstalledVersion()
	if err != nil || runtimeVersion == "" {
		if err == nil {
			err = fmt.Errorf("le composant Microsoft Edge WebView2 Runtime n’est pas installé")
		}
		fallback(entry, err)
		return
	}
	w := webview2.NewWithOptions(webview2.WebViewOptions{
		Debug: false, AutoFocus: true, DataPath: filepath.Join(data, "WebView2"),
		WindowOptions: webview2.WindowOptions{Title: title, Width: 1280, Height: 900, Center: true, IconId: 1},
	})
	if w == nil {
		fallback(entry, fmt.Errorf("impossible d’ouvrir la fenêtre WebView2"))
		return
	}
	defer w.Destroy()
	installWindowDPI(w.Window())
	w.SetSize(760, 560, webview2.HintMin)
	if err := installGuideBridge(w, data); err != nil {
		showError(err)
		return
	}
	if err := installExportBridge(w); err != nil {
		showError(err)
		return
	}
	w.Navigate(target)
	w.Run()
}

func installGuideBridge(w webview2.WebView, data string) error {
	marker := filepath.Join(data, "hide-first-run-guide")
	if err := w.Bind("studioGuideHidden", func() bool {
		s, e := os.Stat(marker)
		return e == nil && s.Mode().IsRegular()
	}); err != nil {
		return err
	}
	if err := w.Bind("studioHideGuide", func(hidden bool) error {
		if hidden {
			return os.WriteFile(marker, []byte("1"), 0600)
		}
		e := os.Remove(marker)
		if os.IsNotExist(e) {
			return nil
		}
		return e
	}); err != nil {
		return err
	}
	return w.Bind("studioOpenGuide", func() error {
		exe, e := os.Executable()
		if e != nil {
			return e
		}
		path := filepath.Join(filepath.Dir(exe), "Guide-Decal-Labs.html")
		info, e := os.Stat(path)
		if e != nil || !info.Mode().IsRegular() {
			return fmt.Errorf("Guide-Decal-Labs.html")
		}
		return openLocal(path)
	})
}

func message(text string, options uintptr) uintptr {
	p, _ := windows.UTF16PtrFromString(text)
	t, _ := windows.UTF16PtrFromString(title)
	r, _, _ := windows.NewLazySystemDLL("user32.dll").NewProc("MessageBoxW").Call(0, uintptr(unsafe.Pointer(p)), uintptr(unsafe.Pointer(t)), options)
	return r
}
func showError(err error) {
	message("Impossible de lancer Décal Labs. / Could not start Décal Labs.\n\n"+err.Error(), 0x10)
}
func fallback(entry string, err error) {
	if message("La fenêtre Windows ne peut pas s’ouvrir : "+err.Error()+".\n\nOuvrir l’éditeur local dans ton navigateur ? / Open the local editor in your browser?", 0x04|0x30) == 6 {
		if err := openLocal(entry); err != nil {
			showError(err)
		}
	}
}
func openLocal(entry string) error {
	p, e := windows.UTF16PtrFromString(entry)
	if e != nil {
		return e
	}
	op, _ := windows.UTF16PtrFromString("open")
	r, _, _ := windows.NewLazySystemDLL("shell32.dll").NewProc("ShellExecuteW").Call(0, uintptr(unsafe.Pointer(op)), uintptr(unsafe.Pointer(p)), 0, 0, 1)
	if r <= 32 {
		return fmt.Errorf("impossible d’ouvrir l’éditeur local (Windows %d)", r)
	}
	return nil
}
