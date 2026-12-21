#!/usr/bin/env bash
# Builds the two release zips into release/ (git-ignored). Nothing is uploaded.
#
# Usage: bash tools/package-release.sh <sources folder>
# The sources folder holds the official, unmodified downloads:
#   melonloader-0.6.1/MelonLoader.x64.zip   (+ MelonLoader.x64.sha512 from the same release)
#   nvda/nvda_<version>_controllerClient.zip
#   prism-<version>/prism-windows-x64.zip
# Build first: dotnet build NocturneAccess.sln -c Release
set -euo pipefail

REPO="$(cd "$(dirname "$0")/.." && pwd)"
SRC="${1:?sources folder}"
SEVENZIP="/c/Program Files/7-Zip/7z.exe"

VERSION="$(sed -n 's#.*<Version>\(.*\)</Version>.*#\1#p' "$REPO/src/NocturneAccess/NocturneAccess.csproj")"
DLL="$REPO/src/NocturneAccess/bin/Release/NocturneAccess.dll"
ML_ZIP="$SRC/melonloader-0.6.1/MelonLoader.x64.zip"
NVDA_ZIP="$(ls "$SRC"/nvda/nvda_*_controllerClient.zip | tail -1)"
PRISM_ZIP="$(ls "$SRC"/prism-*/prism-windows-x64.zip | tail -1)"

for f in "$DLL" "$ML_ZIP" "$NVDA_ZIP" "$PRISM_ZIP"; do [ -f "$f" ] || { echo "missing: $f"; exit 1; }; done

# MelonLoader: checked against its release's own SHA-512 (the .sha512 file is UTF-16).
want="$(iconv -f UTF-16 -t UTF-8 "$SRC/melonloader-0.6.1/MelonLoader.x64.sha512" | tr -d ' \r\n' | tr 'A-F' 'a-f')"
have="$(sha512sum "$ML_ZIP" | cut -d' ' -f1)"
[ "$want" = "$have" ] || { echo "MelonLoader checksum mismatch"; exit 1; }

OUT="$REPO/release"
STAGE="$OUT/stage"
rm -rf "$STAGE"
mkdir -p "$STAGE/full" "$STAGE/mod"

docs() {  # the documents both zips carry, in "Nocturne Access"
    local d="$1/Nocturne Access"
    mkdir -p "$d"
    cp "$REPO/README.md" "$REPO/LICENSE" "$REPO/THIRD_PARTY_NOTICES.md" "$d/"
    cp "$REPO/docs/USER-GUIDE.md" "$REPO/docs/KEYS.md" "$REPO/docs/CONTENT-CHANGES.md" "$d/"
}

# Full zip: MelonLoader exactly as released, then the mod, the speech files and every licence.
"$SEVENZIP" x -y -bso0 -bsp0 -o"$STAGE/full" "$ML_ZIP"
mkdir -p "$STAGE/full/Mods"
cp "$DLL" "$STAGE/full/Mods/"
"$SEVENZIP" e -y -bso0 -bsp0 -o"$STAGE/full" "$NVDA_ZIP" "x64/nvdaControllerClient.dll"
"$SEVENZIP" e -y -bso0 -bsp0 -o"$STAGE/full" "$PRISM_ZIP" "dynamic/release/bin/prism.dll"
docs "$STAGE/full"
L="$STAGE/full/Nocturne Access/licenses"
mkdir -p "$L/prism"
cp "$REPO/licenses/LGPL-3.0.txt" "$L/"
"$SEVENZIP" e -y -bso0 -bsp0 -so "$NVDA_ZIP" "license.txt" > "$L/NVDA-controllerClient-LGPL-2.1.txt"
"$SEVENZIP" x -y -bso0 -bsp0 -o"$L/prism" "$PRISM_ZIP" "NOTICE" "LICENSES"

# Mod-only zip: the mod and its documents.
mkdir -p "$STAGE/mod/Mods"
cp "$DLL" "$STAGE/mod/Mods/"
docs "$STAGE/mod"

FULL="$OUT/NocturneAccess-$VERSION-full.zip"
MOD="$OUT/NocturneAccess-$VERSION-mod-only.zip"
rm -f "$FULL" "$MOD"
(cd "$STAGE/full" && "$SEVENZIP" a -tzip -mx=9 -bso0 -bsp0 "$FULL" ./*)
(cd "$STAGE/mod" && "$SEVENZIP" a -tzip -mx=9 -bso0 -bsp0 "$MOD" ./*)
rm -rf "$STAGE"

(cd "$OUT" && sha256sum "NocturneAccess-$VERSION-full.zip" "NocturneAccess-$VERSION-mod-only.zip" > "NocturneAccess-$VERSION.sha256")
ls -la "$OUT"
