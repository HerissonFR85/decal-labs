package main

import (
	"unsafe"

	"golang.org/x/sys/windows"
)

const (
	wmDPIChanged = 0x02e0
	wmNCDestroy  = 0x0082
	dpiSubclass  = 1
)

var (
	commonControls    = windows.NewLazySystemDLL("comctl32.dll")
	setWindowSubclass = commonControls.NewProc("SetWindowSubclass")
	defSubclassProc   = commonControls.NewProc("DefSubclassProc")
	removeSubclass    = commonControls.NewProc("RemoveWindowSubclass")
	setWindowPosition = windows.NewLazySystemDLL("user32.dll").NewProc("SetWindowPos")
	dpiCallback       uintptr
)

type dpiRect struct{ left, top, right, bottom int32 }

func installWindowDPI(window unsafe.Pointer) {
	if window != nil && setWindowSubclass.Find() == nil && defSubclassProc.Find() == nil && removeSubclass.Find() == nil {
		dpiCallback = windows.NewCallback(dpiWindowProc)
		setWindowSubclass.Call(uintptr(window), dpiCallback, dpiSubclass, 0)
	}
}

// go-webview2 already updates the controller on WM_SIZE, but does not handle
// WM_DPICHANGED. Use Windows' suggested bounds so its resize is DPI-correct.
func dpiWindowProc(hwnd uintptr, message uint32, wparam uintptr, lparam unsafe.Pointer, id, _ uintptr) uintptr {
	if message == wmDPIChanged && lparam != nil {
		r := (*dpiRect)(lparam)
		if r.right > r.left && r.bottom > r.top {
			const noZOrderOrActivate = 0x0004 | 0x0010
			result, _, _ := setWindowPosition.Call(hwnd, 0, uintptr(r.left), uintptr(r.top), uintptr(r.right-r.left), uintptr(r.bottom-r.top), noZOrderOrActivate)
			if result != 0 {
				return 0
			}
		}
	}
	if message == wmNCDestroy {
		removeSubclass.Call(hwnd, dpiCallback, id)
	}
	result, _, _ := defSubclassProc.Call(hwnd, uintptr(message), wparam, uintptr(lparam))
	return result
}
