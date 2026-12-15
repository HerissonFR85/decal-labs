package main

import (
	"bytes"
	"encoding/base64"
	"encoding/json"
	"fmt"
	"image"
	"image/png"
	"math"
	"os"
	"path/filepath"
	"strings"
	"unicode"
)

type textureArea struct {
	X float64 `json:"x"`
	Y float64 `json:"y"`
	Z float64 `json:"z"`
	W float64 `json:"w"`
}
type prefabAlias struct {
	Name string `json:"m_Name"`
	Type string `json:"m_Type"`
}
type legacyRecipe struct {
	Float      map[string]float64            `json:"Float"`
	Vector     map[string]map[string]float64 `json:"Vector"`
	UIPriority *int64                        `json:"UiPriority"`
	Aliases    []prefabAlias                 `json:"prefabIdentifierInfos"`
}
type exportRequest struct {
	MetersY     *float64       `json:"metersY"`
	TextureArea *textureArea   `json:"textureArea"`
	UIPriority  *int64         `json:"uiPriority"`
	Recipe      *legacyRecipe  `json:"recipe"`
	Aliases     *[]prefabAlias `json:"prefabIdentifierInfos"`
	Name        string         `json:"name"`
	Width       int            `json:"width"`
	Height      int            `json:"height"`
	MetersX     float64        `json:"metersX"`
	MetersZ     float64        `json:"metersZ"`
	Mask        int            `json:"mask"`
	Order       int            `json:"order"`
	PNG         string         `json:"png"`
}
type exportResult struct {
	Name string `json:"name"`
}

const formatModern = "modern"

var modernCategories = map[string]bool{
	"Alphabet": true, "Beach": true, "Flag": true, "Graffiti": true,
	"Ground": true, "Industry": true, "Leaf": true, "Misc": true,
	"Numbers": true, "Parking": true, "Puddles": true, "RoadAssets": true,
	"RoadMarkings": true, "Stains": true, "Trash": true, "WallDecor": true,
}

func validExportCategory(category, format string) bool {
	return format == formatModern && modernCategories[category]
}

func createDirectChild(root, name string) (string, error) {
	dest := filepath.Join(root, name)
	if err := os.Mkdir(dest, 0755); err != nil && !os.IsExist(err) {
		return "", err
	}
	info, err := os.Lstat(dest)
	if err != nil {
		return "", err
	}
	if !info.IsDir() || info.Mode()&os.ModeSymlink != 0 {
		return "", fmt.Errorf("ce nom de catégorie est déjà utilisé par un fichier ou un lien")
	}
	canonical, err := filepath.EvalSymlinks(dest)
	if err != nil || canonical != dest {
		return "", fmt.Errorf("la catégorie redirige vers un autre dossier")
	}
	return dest, nil
}

func makeExportCategory(root, category, format string) (string, error) {
	if !validExportCategory(category, format) {
		return "", fmt.Errorf("catégorie EAI inconnue")
	}
	root, err := filepath.Abs(root)
	if err != nil {
		return "", err
	}
	root, err = filepath.EvalSymlinks(root)
	if err != nil {
		return "", err
	}
	info, err := os.Stat(root)
	if err != nil || !info.IsDir() {
		return "", fmt.Errorf("choisis un dossier existant")
	}
	base, parent := filepath.Base(root), filepath.Base(filepath.Dir(root))
	if strings.EqualFold(parent, "Decals") {
		if strings.EqualFold(base, category) {
			return root, nil
		}
		return "", fmt.Errorf("choisis Decals ou le dossier de la catégorie retenue")
	}
	if strings.EqualFold(base, "CustomDecals") || strings.EqualFold(parent, "CustomDecals") {
		return "", fmt.Errorf("CustomDecals est réservé à EAI historique")
	}
	if !strings.EqualFold(base, "Decals") {
		root, err = createDirectChild(root, "Decals")
		if err != nil {
			return "", err
		}
	}
	return createDirectChild(root, category)
}

func safeName(s string) string {
	var b strings.Builder
	count := 0
	for _, ch := range strings.TrimSpace(s) {
		if count >= 64 {
			break
		}
		if unicode.IsLetter(ch) || unicode.IsDigit(ch) || strings.ContainsRune(" _-", ch) {
			b.WriteRune(ch)
			count++
		} else if ch == '.' || ch == '/' || ch == '\\' {
			b.WriteByte('-')
			count++
		}
	}
	n := strings.Trim(b.String(), " -_.")
	if n == "" {
		n = "Decalque"
	}
	u := strings.ToUpper(n)
	if u == "CON" || u == "PRN" || u == "AUX" || u == "NUL" || u == "CONIN" || u == "CONOUT" || (len(u) == 4 && (strings.HasPrefix(u, "COM") || strings.HasPrefix(u, "LPT")) && u[3] >= '0' && u[3] <= '9') {
		n = "Decal-" + n
	}
	return n
}
func allocateDir(dest, name string) (string, error) {
	for i := 1; i <= 2000; i++ {
		n := name
		if i > 1 {
			n = fmt.Sprintf("%s-%02d", name, i)
		}
		d := filepath.Join(dest, n)
		if e := os.Mkdir(d, 0755); e == nil {
			return d, nil
		} else if !os.IsExist(e) {
			return "", e
		}
	}
	return "", fmt.Errorf("trop de dossiers portent ce nom")
}

func validSize(n int) bool  { return n >= 4 && n <= 4096 && n%4 == 0 }
func validM(n float64) bool { return n > 0 && n <= 100 && !math.IsNaN(n) && !math.IsInf(n, 0) }
func writeBlob(dir, name string, b []byte) error {
	f, e := os.OpenFile(filepath.Join(dir, name), os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0644)
	if e != nil {
		return e
	}
	_, e = f.Write(b)
	errClose := f.Close()
	if e != nil {
		return e
	}
	return errClose
}
func writeTexture(dir, name string, m image.Image) error {
	f, e := os.OpenFile(filepath.Join(dir, name), os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0644)
	if e != nil {
		return e
	}
	e = (&png.Encoder{CompressionLevel: png.BestSpeed}).Encode(f, m)
	ce := f.Close()
	if e != nil {
		return e
	}
	return ce
}
func decalSettings(r exportRequest) (map[string]any, error) {
	priority := 0.0
	fl := map[string]float64{"_Metallic": 0, "_Smoothness": 0, "_NormalOpacity": 0, "_MetallicOpacity": 0}
	vec := map[string]map[string]float64{}
	depth := 0.0025
	area := textureArea{Z: 1, W: 1}
	var aliases []prefabAlias
	if recipe := r.Recipe; recipe != nil {
		if len(recipe.Float) > 256 || len(recipe.Vector) > 256 {
			return nil, fmt.Errorf("trop de paramètres dans le decal.json")
		}
		for k, v := range recipe.Float {
			if !validProperty(k) || !finite(v) {
				return nil, fmt.Errorf("propriété Float invalide : %q", k)
			}
			fl[k] = v
		}
		for k, v := range recipe.Vector {
			if !validProperty(k) || len(v) == 0 || len(v) > 4 {
				return nil, fmt.Errorf("propriété Vector invalide : %q", k)
			}
			for component, n := range v {
				if len(component) != 1 || !strings.Contains("xyzw", component) || !finite(n) {
					return nil, fmt.Errorf("composante Vector invalide : %q", k)
				}
			}
			vec[k] = v
		}
		if y, ok := vec["colossal_MeshSize"]["y"]; ok {
			depth = y
		}
		if uv, ok := vec["colossal_TextureArea"]; ok {
			area = textureArea{uv["x"], uv["y"], uv["z"], uv["w"]}
		}
		priority = fl["UiPriority"]
		if recipe.UIPriority != nil {
			priority = float64(*recipe.UIPriority)
		}
		aliases = recipe.Aliases
	}
	if r.MetersY != nil {
		depth = *r.MetersY
	}
	if r.TextureArea != nil {
		area = *r.TextureArea
	}
	if r.UIPriority != nil {
		priority = float64(*r.UIPriority)
	}
	if r.Aliases != nil {
		aliases = *r.Aliases
	}
	if !validM(depth) {
		return nil, fmt.Errorf("profondeur de projection invalide (0 < profondeur ≤ 100 m)")
	}
	if !finite(area.X) || !finite(area.Y) || !finite(area.Z) || !finite(area.W) ||
		area.X < 0 || area.Y < 0 || area.Z > 1 || area.W > 1 || area.X >= area.Z || area.Y >= area.W {
		return nil, fmt.Errorf("zone de texture invalide : bornes croissantes entre 0 et 1 requises")
	}
	if !finite(priority) || math.Trunc(priority) != priority || math.Abs(priority) > 9007199254740991 {
		return nil, fmt.Errorf("priorité du menu invalide : entier requis")
	}
	if len(aliases) > 128 {
		return nil, fmt.Errorf("trop d’identifiants de sauvegarde")
	}
	for _, a := range aliases {
		if !validAliasPart(a.Name) || !validAliasPart(a.Type) {
			return nil, fmt.Errorf("identifiant de sauvegarde invalide")
		}
	}
	fl["UiPriority"] = priority
	fl["colossal_DecalLayerMask"] = float64(r.Mask)
	if r.Order != 0 {
		fl["_DrawOrder"] = float64(r.Order)
	} else {
		delete(fl, "_DrawOrder")
	}
	vec["colossal_MeshSize"] = map[string]float64{"x": r.MetersX, "y": depth, "z": r.MetersZ, "w": 0}
	vec["colossal_TextureArea"] = map[string]float64{"x": area.X, "y": area.Y, "z": area.Z, "w": area.W}
	out := map[string]any{"Float": fl, "Vector": vec}
	if len(aliases) > 0 {
		out["prefabIdentifierInfos"] = aliases
	}
	return out, nil
}

func modernDecalJSON(r exportRequest) (material, prefab []byte, err error) {
	settings, err := decalSettings(r)
	if err != nil {
		return nil, nil, err
	}
	fl := settings["Float"].(map[string]float64)
	priority := fl["UiPriority"]
	delete(fl, "UiPriority")
	if priority < math.MinInt32 || priority > math.MaxInt32 {
		return nil, nil, fmt.Errorf("priorité du menu du nouvel EAI hors limites : entier 32 bits requis")
	}
	aliases, _ := settings["prefabIdentifierInfos"].([]prefabAlias)
	delete(settings, "prefabIdentifierInfos")
	material, err = json.MarshalIndent(settings, "", "  ")
	if err != nil {
		return nil, nil, err
	}
	components := map[string]any{}
	_, recipePriority := r.RecipePriority()
	if priority != 0 || r.UIPriority != nil || recipePriority {
		components["Game.Prefabs.UIObject"] = map[string]any{"m_Priority": int32(priority)}
	}
	if len(aliases) > 0 {
		components["Game.Prefabs.ObsoleteIdentifiers"] = map[string]any{"PrefabIdentifiers": aliases}
	}
	if len(components) > 0 {
		prefab, err = json.MarshalIndent(map[string]any{"Components": components}, "", "  ")
	}
	return material, prefab, err
}

func (r exportRequest) RecipePriority() (float64, bool) {
	if r.Recipe == nil {
		return 0, false
	}
	if r.Recipe.UIPriority != nil {
		return float64(*r.Recipe.UIPriority), true
	}
	p, ok := r.Recipe.Float["UiPriority"]
	return p, ok
}
func finite(v float64) bool       { return !math.IsNaN(v) && !math.IsInf(v, 0) }
func validProperty(s string) bool { return s == strings.TrimSpace(s) && validAliasPart(s) }
func validAliasPart(s string) bool {
	return strings.TrimSpace(s) != "" && len(s) <= 512 && strings.IndexFunc(s, unicode.IsControl) < 0
}
func writeDecal(dest string, r exportRequest) (exportResult, error) {
	if !validSize(r.Width) || !validSize(r.Height) || !validM(r.MetersX) || !validM(r.MetersZ) {
		return exportResult{}, fmt.Errorf("texture : dimensions multiples de 4 (4 à 4096) et cotes positives requises")
	}
	if r.Mask < 0 || r.Mask > 63 || r.Order < -170 || r.Order > 200 {
		return exportResult{}, fmt.Errorf("paramètres de surface invalides")
	}
	if len(r.PNG) == 0 || len(r.PNG) > 102*1024*1024 {
		return exportResult{}, fmt.Errorf("PNG vide ou trop volumineux")
	}
	data, err := base64.StdEncoding.DecodeString(r.PNG)
	if err != nil {
		return exportResult{}, fmt.Errorf("données PNG illisibles")
	}
	c, err := png.DecodeConfig(bytes.NewReader(data))
	if err != nil || c.Width != r.Width || c.Height != r.Height {
		return exportResult{}, fmt.Errorf("les dimensions du PNG ne correspondent pas au cadre")
	}
	source, err := png.Decode(bytes.NewReader(data))
	if err != nil {
		return exportResult{}, fmt.Errorf("PNG invalide : %w", err)
	}
	js, prefab, err := modernDecalJSON(r)
	if err != nil {
		return exportResult{}, err
	}
	dir, err := allocateDir(dest, safeName(r.Name))
	if err != nil {
		return exportResult{}, err
	}
	files := []string{"_BaseColorMap.png", "Material.json", "icon.png"}
	if prefab != nil {
		files = append(files, "Prefab.json")
	}
	committed := false
	defer func() {
		if !committed {
			for _, n := range files {
				_ = os.Remove(filepath.Join(dir, n))
			}
			_ = os.Remove(dir)
		}
	}()
	if err = writeBlob(dir, files[0], data); err != nil {
		return exportResult{}, err
	}
	if err = writeBlob(dir, files[1], append(js, '\n')); err != nil {
		return exportResult{}, err
	}
	if prefab != nil {
		if err = writeBlob(dir, "Prefab.json", append(prefab, '\n')); err != nil {
			return exportResult{}, err
		}
	}
	thumb := image.NewNRGBA(image.Rect(0, 0, 128, 128))
	tw, th := 128, 128
	if r.Width >= r.Height {
		th = max(1, 128*r.Height/r.Width)
	} else {
		tw = max(1, 128*r.Width/r.Height)
	}
	for y := 0; y < th; y++ {
		for x := 0; x < tw; x++ {
			thumb.Set(x+(128-tw)/2, y+(128-th)/2, source.At(x*r.Width/tw, y*r.Height/th))
		}
	}
	if err = writeTexture(dir, "icon.png", thumb); err != nil {
		return exportResult{}, err
	}
	committed = true
	return exportResult{filepath.Base(dir)}, nil
}
