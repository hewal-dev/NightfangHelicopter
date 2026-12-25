#!/usr/bin/env bash
# NightfangHelicopter Build Script (7 Days to Die v3.x, Linux / Mono)
#
# Usage:
#   bash build.sh                    # Spielverzeichnis automatisch suchen
#   bash build.sh "/path/to/game"    # explizit angeben
#   GAME_DIR="/path/to/game" bash build.sh
#
# Benoetigt Mono (mcs). Die Spiel-Assemblies werden nur zum Kompilieren referenziert und
# niemals kopiert. Harmony kommt ausschliesslich aus der Spielinstallation
# (<Game>/Mods/0_TFP_Harmony/) und ist nie Teil des Build-Ergebnisses.
#
# Die fertigen Unity-Bundles (Resources/nightfang.unity3d, Resources/nightfangsounds.unity3d)
# entstehen ausserhalb dieses Skripts (Blender/Unity) und liegen nicht im Repository.
# Sie stecken im Release-Archiv und muessen vor dem Build nach Resources/ kopiert werden.

set -u

MOD_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SRC_DIR="$MOD_ROOT/_quellen/csharp"
BIN_DIR="$MOD_ROOT/bin"
DIST="$MOD_ROOT/dist/NightfangHelicopter"
OUT_DLL="$BIN_DIR/NightfangHelicopter.dll"
SOURCES=("$SRC_DIR/NightfangGear.cs" "$SRC_DIR/NightfangBeam.cs" "$SRC_DIR/NightfangStorage.cs")

find_game_dir() {
    local candidates=(
        "${GAME_DIR:-}"
        "$HOME/.steam/steam/steamapps/common/7 Days To Die"
        "$HOME/.local/share/Steam/steamapps/common/7 Days To Die"
        "$HOME/.steam/steam/steamapps/common/7 Days to Die"
        "/mnt/c/Program Files (x86)/Steam/steamapps/common/7 Days To Die"
    )
    local c
    for c in "${candidates[@]}"; do
        [ -n "$c" ] || continue
        if [ -d "$c/7DaysToDie_Data/Managed" ]; then
            printf '%s\n' "$c"
            return 0
        fi
    done
    return 1
}

GAME_DIR="${1:-$(find_game_dir || true)}"

if [ -z "$GAME_DIR" ] || [ ! -d "$GAME_DIR/7DaysToDie_Data/Managed" ]; then
    echo "ERROR: Spielverzeichnis nicht gefunden." >&2
    echo "Explizit angeben:  bash build.sh \"/path/to/7 Days To Die\"" >&2
    echo "oder:              GAME_DIR=\"/path/to/7 Days To Die\" bash build.sh" >&2
    exit 1
fi

MANAGED="$GAME_DIR/7DaysToDie_Data/Managed"
HARMONY="${HARMONY:-$GAME_DIR/Mods/0_TFP_Harmony/0Harmony.dll}"

echo "=== NightfangHelicopter Build ==="
echo "Spielverzeichnis: $GAME_DIR"
echo "Ausgabe:          $OUT_DLL"
echo

if ! command -v mcs >/dev/null 2>&1; then
    echo "ERROR: 'mcs' (Mono C#-Compiler) fehlt." >&2
    echo "Installieren: sudo pacman -S mono   (Debian/Ubuntu: sudo apt install mono-devel)" >&2
    exit 1
fi

for src in "${SOURCES[@]}"; do
    if [ ! -f "$src" ]; then
        echo "ERROR: Quelldatei fehlt: $src" >&2
        exit 1
    fi
done

if [ ! -f "$HARMONY" ]; then
    FOUND="$(find "$GAME_DIR" -name '0Harmony.dll' 2>/dev/null | head -1)"
    if [ -n "$FOUND" ]; then
        HARMONY="$FOUND"
    else
        echo "ERROR: 0Harmony.dll nicht gefunden." >&2
        echo "Erwartet: $GAME_DIR/Mods/0_TFP_Harmony/0Harmony.dll" >&2
        echo "Sie gehoert zur Spielinstallation (Harmony 2.13) und darf NIE in einen Mod-Ordner kopiert werden." >&2
        echo "Alternativ HARMONY=/pfad/0Harmony.dll setzen." >&2
        exit 1
    fi
fi

MISSING=0
for req in Assembly-CSharp.dll Assembly-CSharp-firstpass.dll LogLibrary.dll; do
    if [ ! -f "$MANAGED/$req" ]; then
        echo "ERROR: Referenz fehlt: $MANAGED/$req" >&2
        MISSING=1
    fi
done
for req in UnityEngine.CoreModule.dll UnityEngine.PhysicsModule.dll UnityEngine.InputLegacyModule.dll; do
    if [ ! -f "$MANAGED/$req" ]; then
        echo "ERROR: Referenz fehlt: $MANAGED/$req" >&2
        MISSING=1
    fi
done
[ "$MISSING" -eq 0 ] || exit 1

# Die beiden Unity-Bundles sind kompilierte Assets und nicht im Repository.
for asset in "$MOD_ROOT/Resources/nightfang.unity3d" "$MOD_ROOT/Resources/nightfangsounds.unity3d"; do
    if [ ! -f "$asset" ]; then
        echo "ERROR: Asset-Bundle fehlt: $asset" >&2
        echo "Das Modell- und das Sound-Bundle werden mit Blender und Unity gebaut und liegen" >&2
        echo "fertig im Release-Archiv (GitHub Releases / Nexus Mods). Bitte von dort nach" >&2
        echo "  $MOD_ROOT/Resources/" >&2
        echo "kopieren und den Build erneut starten." >&2
        exit 1
    fi
done

mkdir -p "$BIN_DIR" "$DIST"

mcs -nologo -target:library -sdk:4.5 -nostdlib -noconfig \
    -out:"$OUT_DLL" \
    -r:"$MANAGED/mscorlib.dll" \
    -r:"$MANAGED/System.dll" \
    -r:"$MANAGED/System.Core.dll" \
    -r:"$MANAGED/netstandard.dll" \
    -r:"$MANAGED/Assembly-CSharp.dll" \
    -r:"$MANAGED/Assembly-CSharp-firstpass.dll" \
    -r:"$MANAGED/LogLibrary.dll" \
    -r:"$MANAGED/UnityEngine.dll" \
    -r:"$MANAGED/UnityEngine.CoreModule.dll" \
    -r:"$MANAGED/UnityEngine.PhysicsModule.dll" \
    -r:"$MANAGED/UnityEngine.InputLegacyModule.dll" \
    -r:"$HARMONY" \
    "${SOURCES[@]}" || { echo "BUILD FEHLGESCHLAGEN" >&2; exit 1; }

# Laufzeitbaum: genau das, was in den Mod-Ordner gehoert.
cp "$OUT_DLL" "$DIST/NightfangHelicopter.dll"
cp "$MOD_ROOT/ModInfo.xml" "$DIST/ModInfo.xml"
for d in Config Resources UIAtlases; do
    rm -rf "$DIST/$d"; cp -r "$MOD_ROOT/$d" "$DIST/$d"
done
find "$DIST" -maxdepth 1 -type f -name '*.md' -delete

# Harmony/MonoMod niemals mitliefern - das Spiel bringt Harmony selbst mit.
rm -f "$DIST/0Harmony.dll"
if find "$DIST" -type f \( -iname '*harmony*.dll' -o -iname 'monomod*' -o -iname 'mono.cecil*' \) | grep -q .; then
    echo "ERROR: Harmony/MonoMod-DLL im Laufzeitbaum ($DIST) - niemals ausliefern." >&2
    exit 1
fi

echo
echo "BUILD ERFOLGREICH"
sha256sum "$OUT_DLL"
echo
echo "Installation: den Ordner"
echo "  $DIST"
echo "nach"
echo "  <Mods>/NightfangHelicopter/"
echo "kopieren."
