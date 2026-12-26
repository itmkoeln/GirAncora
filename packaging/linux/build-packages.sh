#!/usr/bin/env bash
# Erzeugt native Linux-Pakete fuer Debian/Ubuntu (.deb), Fedora/Rocky (.rpm),
# openSUSE (.rpm), Arch/Manjaro (.pkg.tar.zst) sowie das portable .tar.gz.
# Aufruf: ./packaging/linux/build-packages.sh <version> <rid> <publish_dir> <out_dir>
set -euo pipefail

VERSION="${1:?Version fehlt (z. B. 1.23.0)}"
RID="${2:?RID fehlt (linux-x64 oder linux-arm64)}"
PUBLISH_DIR="${3:?Publish-Verzeichnis fehlt}"
OUT_DIR="${4:?Ausgabe-Verzeichnis fehlt}"

case "$RID" in
  linux-x64)
    NFPM_ARCH="amd64"
    RPM_ARCH="x86_64"
    ARCH_LABEL="x64"
    ;;
  linux-arm64)
    NFPM_ARCH="arm64"
    RPM_ARCH="aarch64"
    ARCH_LABEL="arm64"
    ;;
  *)
    echo "Unbekannte RID: $RID" >&2
    exit 1
    ;;
esac

mkdir -p "$OUT_DIR"
chmod +x "$PUBLISH_DIR/GirAncora.Desktop"
chmod +x packaging/linux/girancora-launcher.sh

# 1. Portables .tar.gz
STAGE_DIR="$(mktemp -d)"
trap 'rm -rf "$STAGE_DIR"' EXIT
mkdir -p "$STAGE_DIR/GirAncora"
cp -r "$PUBLISH_DIR"/* "$STAGE_DIR/GirAncora/"
cp Grafik/GirAncora.png "$STAGE_DIR/GirAncora/GirAncora.png"
cp packaging/linux/de.itmkoeln.girancora.desktop "$STAGE_DIR/GirAncora/de.itmkoeln.girancora.desktop"
tar -czf "$OUT_DIR/GirAncora-${VERSION}-linux-${ARCH_LABEL}.tar.gz" -C "$STAGE_DIR" GirAncora

# 2. nFPM fuer native Distro-Pakete installieren, falls noch nicht vorhanden
if ! command -v nfpm >/dev/null 2>&1; then
  NFPM_VER="2.41.2"
  curl -fsSL "https://github.com/goreleaser/nfpm/releases/download/v${NFPM_VER}/nfpm_${NFPM_VER}_Linux_x86_64.tar.gz" \
    | tar -xz -C "$STAGE_DIR" nfpm
  export PATH="$STAGE_DIR:$PATH"
fi

export VERSION NFPM_ARCH PUBLISH_DIR

render_cfg() {
  envsubst '${VERSION} ${NFPM_ARCH} ${PUBLISH_DIR}' < "$1" > "$STAGE_DIR/$(basename "$1")"
  echo "$STAGE_DIR/$(basename "$1")"
}

# 3. Debian / Ubuntu (.deb)
nfpm package --config "$(render_cfg packaging/linux/nfpm-debian.yaml)" --packager deb \
  --target "$OUT_DIR/GirAncora-${VERSION}-debian-ubuntu-${NFPM_ARCH}.deb"

# 4. Fedora / Rocky Linux (.rpm)
nfpm package --config "$(render_cfg packaging/linux/nfpm-fedora-rocky.yaml)" --packager rpm \
  --target "$OUT_DIR/GirAncora-${VERSION}-fedora-rocky-${RPM_ARCH}.rpm"

# 5. openSUSE (.rpm)
nfpm package --config "$(render_cfg packaging/linux/nfpm-opensuse.yaml)" --packager rpm \
  --target "$OUT_DIR/GirAncora-${VERSION}-opensuse-${RPM_ARCH}.rpm"

# 6. Arch Linux / Manjaro (.pkg.tar.zst)
nfpm package --config "$(render_cfg packaging/linux/nfpm-arch.yaml)" --packager archlinux \
  --target "$OUT_DIR/GirAncora-${VERSION}-arch-manjaro-${RPM_ARCH}.pkg.tar.zst"

ls -lh "$OUT_DIR"
