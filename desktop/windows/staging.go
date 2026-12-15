package main

import (
	"bytes"
	"crypto/sha256"
	"encoding/hex"
	"fmt"
	"net/url"
	"os"
	"path/filepath"
	"strings"
)

// Stage only our embedded editor. Do not write into game or project folders.
func stageEditor(appData string, html []byte) (string, error) {
	checksum := sha256.Sum256(html)
	dir := filepath.Join(appData, "editor", hex.EncodeToString(checksum[:8]))
	if err := os.MkdirAll(dir, 0700); err != nil {
		return "", err
	}
	dest := filepath.Join(dir, "CS2-Decal-Studio.html")
	if current, err := os.ReadFile(dest); err == nil && bytes.Equal(current, html) {
		return dest, nil
	}
	tmp, err := os.CreateTemp(dir, ".studio-*.tmp")
	if err != nil {
		return "", err
	}
	defer os.Remove(tmp.Name())
	if _, err = tmp.Write(html); err != nil {
		_ = tmp.Close()
		return "", err
	}
	if err = tmp.Close(); err != nil {
		return "", err
	}
	if err = os.Rename(tmp.Name(), dest); err != nil {
		if current, readErr := os.ReadFile(dest); readErr == nil && bytes.Equal(current, html) {
			return dest, nil
		}
		return "", err
	}
	return dest, nil
}

func fileURL(p string) (string, error) {
	p = strings.ReplaceAll(p, "\\", "/")
	if strings.HasPrefix(p, "//") {
		parts := strings.SplitN(strings.TrimPrefix(p, "//"), "/", 2)
		if len(parts) != 2 || parts[0] == "" {
			return "", fmt.Errorf("chemin réseau invalide")
		}
		return (&url.URL{Scheme: "file", Host: parts[0], Path: "/" + parts[1]}).String(), nil
	}
	if len(p) < 3 || p[1] != ':' || p[2] != '/' {
		return "", fmt.Errorf("chemin Windows non absolu")
	}
	return (&url.URL{Scheme: "file", Path: "/" + p}).String(), nil
}
