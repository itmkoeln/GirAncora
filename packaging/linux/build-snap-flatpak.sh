#!/usr/bin/env bash
# Erzeugt ein installierbares Snap-Paket (.snap) und ein Flatpak-Bundle (.flatpak).
# Aufruf: ./packaging/linux/build-snap-flatpak.sh <version> <rid> <publish_dir> <out_dir>
set -euo pipefail

VERSION="${1:?Version fehlt}"
RID="${2:?RID fehlt (linux-x64 oder linux-arm64)}"
PUBLISH_DIR="${3:?Publish-Verzeichnis fehlt}"
OUT_DIR="${4:?Ausgabe-Verzeichnis fehlt}"

case "$RID" in
  linux-x64)
    SNAP_ARCH="amd64"
    FLATPAK_ARCH="x86_64"
    ;;
  linux-arm64)
    SNAP_ARCH="arm64"
    FLATPAK_ARCH="aarch64"
    ;;
  *)
    echo "Unbekannte RID: $RID" >&2
    exit 1
    ;;
esac

mkdir -p "$OUT_DIR"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

# -------------------- 1. Snap (.snap via mksquashfs) --------------------
SNAP_ROOT="$WORK/snap-root"
mkdir -p "$SNAP_ROOT/meta/gui" "$SNAP_ROOT/opt/girancora" "$SNAP_ROOT/bin"
cp -r "$PUBLISH_DIR"/* "$SNAP_ROOT/opt/girancora/"
chmod +x "$SNAP_ROOT/opt/girancora/GirAncora.Desktop"
cat > "$SNAP_ROOT/bin/girancora" <<'EOF'
#!/usr/bin/env sh
exec "$SNAP/opt/girancora/GirAncora.Desktop" "$@"
EOF
chmod +x "$SNAP_ROOT/bin/girancora"

cp Grafik/GirAncora.png "$SNAP_ROOT/meta/gui/girancora.png"
cat > "$SNAP_ROOT/meta/gui/girancora.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=GirAncora
Comment=Circular application launcher
Exec=girancora
Icon=${SNAP}/meta/gui/girancora.png
Terminal=false
Categories=Utility;
EOF

cat > "$SNAP_ROOT/meta/snap.yaml" <<EOF
name: girancora
version: '${VERSION}'
summary: Circular application launcher for Linux
description: |
  GirAncora puts your favorite applications, folders, links, window layouts,
  sticky notes, tasks, calendar, and weather in a fast circular dock.
architectures:
  - ${SNAP_ARCH}
confinement: strict
grade: stable
base: core24
apps:
  girancora:
    command: bin/girancora
    plugs: [desktop, desktop-legacy, x11, wayland, opengl, network, home]
EOF

mksquashfs "$SNAP_ROOT" "$OUT_DIR/GirAncora-${VERSION}-${SNAP_ARCH}.snap" \
  -noappend -comp xz -no-xattrs -all-root >/dev/null

# -------------------- 2. Flatpak (.flatpak Bundle, x86_64 nativ) --------------------
if [ "$FLATPAK_ARCH" = "x86_64" ] && command -v flatpak-builder >/dev/null 2>&1; then
  FP_STAGE="$WORK/fp/stage"
  mkdir -p "$FP_STAGE/publish"
  cp -r "$PUBLISH_DIR"/* "$FP_STAGE/publish/"
  cp Grafik/GirAncora.png "$FP_STAGE/GirAncora.png"
  cp packaging/linux/flatpak/de.itmkoeln.GirAncora.metainfo.xml "$FP_STAGE/de.itmkoeln.GirAncora.metainfo.xml"
  cat > "$FP_STAGE/de.itmkoeln.GirAncora.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=GirAncora
Comment=Circular application launcher
Exec=girancora
Icon=de.itmkoeln.GirAncora
Terminal=false
Categories=Utility;
EOF
  cp packaging/linux/flatpak/de.itmkoeln.GirAncora.yml "$WORK/fp/de.itmkoeln.GirAncora.yml"

  flatpak remote-add --user --if-not-exists flathub https://dl.flathub.org/repo/flathub.flatpakrepo
  flatpak-builder --user --force-clean --install-deps-from=flathub \
    --repo="$WORK/fp-repo" "$WORK/fp-build" "$WORK/fp/de.itmkoeln.GirAncora.yml"
  flatpak build-bundle "$WORK/fp-repo" "$OUT_DIR/GirAncora-${VERSION}-${FLATPAK_ARCH}.flatpak" \
    de.itmkoeln.GirAncora --runtime-repo=https://dl.flathub.org/repo/flathub.flatpakrepo
fi

ls -lh "$OUT_DIR"
