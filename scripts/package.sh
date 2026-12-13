#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 || $# -gt 2 ]]; then
  echo "Usage: $0 <git-tag> [output-directory]" >&2
  exit 2
fi

TAG="$1"
OUTPUT_DIR="${2:-dist}"
REPOSITORY_ROOT="$(git rev-parse --show-toplevel)"
OUTPUT_PATH="$REPOSITORY_ROOT/$OUTPUT_DIR"
TEMP_DIR="$(mktemp -d)"
trap 'rm -rf "$TEMP_DIR"' EXIT

if ! git -C "$REPOSITORY_ROOT" rev-parse --verify --quiet "${TAG}^{commit}" >/dev/null; then
  echo "Tag or Git ref '$TAG' does not resolve to a commit." >&2
  exit 1
fi

mkdir -p "$OUTPUT_PATH"

git -C "$REPOSITORY_ROOT" archive "$TAG" \
  packages/GDC.Native packages/GDC.Mono \
  | tar -x -C "$TEMP_DIR"

NATIVE_DIR="$TEMP_DIR/packages/GDC.Native"
MONO_DIR="$TEMP_DIR/packages/GDC.Mono"

for path in \
  "$NATIVE_DIR/Bytecode" \
  "$NATIVE_DIR/Language" \
  "$NATIVE_DIR/Project" \
  "$NATIVE_DIR/Runtime" \
  "$NATIVE_DIR/Versioning" \
  "$NATIVE_DIR/addons/gdc/plugin.cfg" \
  "$NATIVE_DIR/addons/gdc/gdc_editor_plugin.gd"; do
  if [[ ! -e "$path" ]]; then
    echo "GDC.Native package is missing required path: $path" >&2
    exit 1
  fi
done

for path in \
  "$MONO_DIR/Bytecode" \
  "$MONO_DIR/Language" \
  "$MONO_DIR/Project" \
  "$MONO_DIR/Runtime" \
  "$MONO_DIR/Versioning" \
  "$MONO_DIR/GDC.Mono.csproj"; do
  if [[ ! -e "$path" ]]; then
    echo "GDC.Mono package is missing required path: $path" >&2
    exit 1
  fi
done

NATIVE_ARCHIVE="$OUTPUT_PATH/GDC.Native.zip"
MONO_ARCHIVE="$OUTPUT_PATH/GDC.Mono.zip"

rm -f "$NATIVE_ARCHIVE" "$MONO_ARCHIVE"

(
  cd "$NATIVE_DIR"
  zip -qr "$NATIVE_ARCHIVE" \
    Bytecode Language Project Runtime Versioning addons
)

(
  cd "$MONO_DIR"
  zip -qr "$MONO_ARCHIVE" \
    Bytecode Language Project Runtime Versioning Properties GDC.Mono.csproj
)

unzip -t "$NATIVE_ARCHIVE"
unzip -t "$MONO_ARCHIVE"

echo "Packaged tag '$TAG':"
echo "  $NATIVE_ARCHIVE"
echo "  $MONO_ARCHIVE"
