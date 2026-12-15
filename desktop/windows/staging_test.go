package main

import (
	"os"
	"strings"
	"testing"
)

func TestFileURL(t *testing.T) {
	for _, c := range []struct{ path, want string }{
		{`C:\Users\Hérisson\Local Files\A #1.html`, "file:///C:/Users/H%C3%A9risson/Local%20Files/A%20%231.html"},
		{`\\pc\share\Test Studio.html`, "file://pc/share/Test%20Studio.html"},
	} {
		got, err := fileURL(c.path)
		if err != nil || got != c.want {
			t.Fatalf("%v: %q, %v", c.path, got, err)
		}
	}
	if _, err := fileURL("index.html"); err == nil {
		t.Fatal("relative path accepted")
	}
}
func TestStageEditor(t *testing.T) {
	root := t.TempDir()
	a, e := stageEditor(root, []byte("original"))
	if e != nil {
		t.Fatal(e)
	}
	b, e := stageEditor(root, []byte("original"))
	if e != nil || a != b {
		t.Fatal("cache should reuse identical payload")
	}
	c, e := stageEditor(root, []byte("new"))
	if e != nil || a == c {
		t.Fatal("updates should use separate cache paths")
	}
	contents, e := os.ReadFile(c)
	if e != nil || !strings.EqualFold(string(contents), "new") {
		t.Fatal("new payload missing")
	}
}
