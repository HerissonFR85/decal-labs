package main

import (
	"bytes"
	"encoding/base64"
	"encoding/json"
	"image"
	"image/color"
	"image/png"
	"os"
	"path/filepath"
	"testing"
)

func fixture(t *testing.T) exportRequest {
	im := image.NewNRGBA(image.Rect(0, 0, 16, 8))
	im.SetNRGBA(8, 4, color.NRGBA{255, 60, 10, 255})
	var b bytes.Buffer
	if e := png.Encode(&b, im); e != nil {
		t.Fatal(e)
	}
	return exportRequest{Name: "La Fabrik Pixels", Width: 16, Height: 8, MetersX: 2, MetersZ: 1, Mask: 16, PNG: base64.StdEncoding.EncodeToString(b.Bytes())}
}
func TestNativeWriteAndCollision(t *testing.T) {
	base := t.TempDir()
	d, e := makeExportCategory(base, "WallDecor", formatModern)
	if e != nil {
		t.Fatal(e)
	}
	a, e := writeDecal(d, fixture(t))
	if e != nil {
		t.Fatal(e)
	}
	b, e := writeDecal(d, fixture(t))
	if e != nil || a.Name == b.Name {
		t.Fatalf("overwrite risk %v", e)
	}
	for _, n := range []string{"_BaseColorMap.png", "icon.png", "Material.json"} {
		if _, e = os.Stat(filepath.Join(d, a.Name, n)); e != nil {
			t.Fatal(e)
		}
	}
	var j struct{ Vector map[string]map[string]float64 }
	raw, _ := os.ReadFile(filepath.Join(d, a.Name, "Material.json"))
	if e = json.Unmarshal(raw, &j); e != nil || j.Vector["colossal_MeshSize"]["x"] != 2 {
		t.Fatal("wrong size")
	}
	if got, e := makeExportCategory(d, "WallDecor", formatModern); e != nil || got != d {
		t.Fatal("duplicated category")
	}
	x := fixture(t)
	x.Width = 17
	if _, e = writeDecal(d, x); e == nil {
		t.Fatal("invalid size")
	}
	if safeName("../CON") == "CON" || safeName("aux") == "aux" {
		t.Fatal("reserved Windows name")
	}
}
func TestNativeWrite300(t *testing.T) {
	base := t.TempDir()
	d, e := makeExportCategory(base, "Ground", formatModern)
	if e != nil {
		t.Fatal(e)
	}
	r := fixture(t)
	r.Name = "Même nom"
	r.Mask = 1
	for i := 0; i < 300; i++ {
		if _, e := writeDecal(d, r); e != nil {
			t.Fatalf("file %d: %v", i, e)
		}
	}
	all, e := os.ReadDir(d)
	if e != nil || len(all) != 300 {
		t.Fatalf("want 300 distinct output directories: %v", e)
	}
}

func TestNativeBadAdvancedSettings(t *testing.T) {
	for _, raw := range []string{
		`{"metersY":0}`,
		`{"textureArea":{"x":0.9,"y":0,"z":0.7,"w":1}}`,
		`{"recipe":{"Float":{"UiPriority":0.4}}}`,
		`{"uiPriority":9007199254740992}`,
		`{"recipe":{"Vector":{"_BaseColor":{"r":1}}}}`,
		`{"prefabIdentifierInfos":[{"m_Name":"","m_Type":"StaticObjectPrefab"}]}`,
	} {
		r := fixture(t)
		if err := json.Unmarshal([]byte(raw), &r); err != nil {
			t.Fatal(err)
		}
		dest := t.TempDir()
		if _, err := writeDecal(dest, r); err == nil {
			t.Fatalf("attendait une erreur : %s", raw)
		}
		entries, err := os.ReadDir(dest)
		if err != nil || len(entries) != 0 {
			t.Fatalf("l'échec ne doit pas écrire de dossier : %v", err)
		}
	}
}

func TestModernNativeExport(t *testing.T) {
	root := t.TempDir()
	d, err := makeExportCategory(root, "WallDecor", formatModern)
	if err != nil || d != filepath.Join(root, "Decals", "WallDecor") {
		t.Fatalf("modern destination %q: %v", d, err)
	}
	for _, base := range []string{filepath.Dir(d), d} {
		got, err := makeExportCategory(base, "WallDecor", formatModern)
		if got != d || err != nil {
			t.Fatalf("duplicate tree at %q: %q, %v", base, got, err)
		}
	}
	if _, err := makeExportCategory(d, "Parking", formatModern); err == nil {
		t.Fatal("silently used wrong category")
	}
	if _, err := makeExportCategory(root, "Billboards", formatModern); err == nil {
		t.Fatal("legacy-only category accepted")
	}

	req := fixture(t)
	raw := []byte(`{"metersY":0.07,"textureArea":{"x":0.25,"y":0.125,"z":0.75,"w":1},"mask":4,"order":42,"uiPriority":88,"recipe":{"UiPriority":555,"Float":{"UiPriority":444,"colossal_DecalLayerMask":2,"_DrawOrder":-30,"_NormalOpacity":0.5},"Vector":{"_BaseColor":{"x":1,"y":0.4,"z":0.7,"w":1}},"prefabIdentifierInfos":[{"m_Name":"Ancien nom","m_Type":"StaticObjectPrefab"}]}}`)
	if err := json.Unmarshal(raw, &req); err != nil {
		t.Fatal(err)
	}
	a, err := writeDecal(d, req)
	if err != nil {
		t.Fatal(err)
	}
	b, err := writeDecal(d, req)
	if err != nil || a.Name == b.Name {
		t.Fatalf("modern overwrite risk: %v", err)
	}
	target := filepath.Join(d, a.Name)
	nodes, err := os.ReadDir(target)
	if err != nil || len(nodes) != 4 {
		t.Fatalf("unexpected modern file set: %v, %v", nodes, err)
	}
	for _, file := range []string{"_BaseColorMap.png", "Material.json", "Prefab.json", "icon.png"} {
		if _, err := os.Stat(filepath.Join(target, file)); err != nil {
			t.Fatal(err)
		}
	}
	var material legacyRecipe
	data, err := os.ReadFile(filepath.Join(target, "Material.json"))
	if err != nil {
		t.Fatal(err)
	}
	if err := json.Unmarshal(data, &material); err != nil {
		t.Fatal(err)
	}
	if _, ok := material.Float["UiPriority"]; ok || material.UIPriority != nil || len(material.Aliases) != 0 {
		t.Fatalf("legacy metadata in Material.json: %s", data)
	}
	if material.Float["colossal_DecalLayerMask"] != 4 || material.Float["_DrawOrder"] != 42 || material.Float["_NormalOpacity"] != .5 ||
		material.Vector["colossal_MeshSize"]["y"] != .07 || material.Vector["colossal_TextureArea"]["x"] != .25 || material.Vector["_BaseColor"]["y"] != .4 {
		t.Fatalf("converted settings changed: %s", data)
	}
	data, err = os.ReadFile(filepath.Join(target, "Prefab.json"))
	if err != nil {
		t.Fatal(err)
	}
	var prefab struct {
		Components struct {
			UI struct {
				Priority int `json:"m_Priority"`
			} `json:"Game.Prefabs.UIObject"`
			Old struct {
				IDs []prefabAlias `json:"PrefabIdentifiers"`
			} `json:"Game.Prefabs.ObsoleteIdentifiers"`
		}
	}
	if err := json.Unmarshal(data, &prefab); err != nil || prefab.Components.UI.Priority != 88 || len(prefab.Components.Old.IDs) != 1 || prefab.Components.Old.IDs[0].Name != "Ancien nom" {
		t.Fatalf("invalid Prefab.json: %s (%v)", data, err)
	}
	plain, err := writeDecal(d, fixture(t))
	if err != nil {
		t.Fatal(err)
	}
	if _, err := os.Stat(filepath.Join(d, plain.Name, "Prefab.json")); !os.IsNotExist(err) {
		t.Fatal("unexpected optional Prefab.json")
	}
	big := int64(2147483648)
	req.UIPriority = &big
	if _, err := writeDecal(d, req); err == nil {
		t.Fatal("accepted out-of-range new priority")
	}
	if _, err := makeExportCategory(root, "WallDecor", "legacy"); err == nil {
		t.Fatal("legacy route accepted")
	}
	if _, err := os.Stat(filepath.Join(root, "CustomDecals")); !os.IsNotExist(err) {
		t.Fatal("legacy output directory created")
	}
}
