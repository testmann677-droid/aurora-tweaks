#!/usr/bin/env bash
# Build the Aurora Tweaks self-contained app, then compile the Inno Setup installer.
#
# Inno Setup is a Windows tool. On Linux/macOS the publish step can run natively,
# but ISCC.exe needs Windows or Wine. Set ISCC_PATH to an ISCC.exe or iscc wrapper.
#
# Usage:
#   ./build-installer.sh
#   DOTNET=/tmp/dotnet/dotnet ISCC_PATH=/path/to/ISCC.exe ./build-installer.sh
#   SKIP_PUBLISH=1 ISCC_PATH='wine /path/to/ISCC.exe' ./build-installer.sh   (wrapper scripts only)
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
CONFIGURATION="${CONFIGURATION:-Release}"
RUNTIME="${RUNTIME:-win-x64}"
DOTNET="${DOTNET:-dotnet}"
PUBLISH_DIR="${PUBLISH_DIR:-$REPO_ROOT/artifacts/publish}"
PROJECT="$REPO_ROOT/AuroraTweaks/AuroraTweaks.csproj"
ISS_FILE="$SCRIPT_DIR/AuroraTweaks.iss"

if [[ "${SKIP_PUBLISH:-0}" != "1" ]]; then
    if ! command -v "$DOTNET" >/dev/null 2>&1 && [[ ! -x "$DOTNET" ]]; then
        echo "error: dotnet was not found. Install the .NET 10 SDK or set DOTNET=/path/to/dotnet." >&2
        exit 1
    fi

    if [[ ! -f "$PROJECT" ]]; then
        echo "error: project not found: $PROJECT" >&2
        exit 1
    fi

    rm -rf "$PUBLISH_DIR"
    mkdir -p "$PUBLISH_DIR"
    echo "Publishing Aurora Tweaks ($CONFIGURATION, $RUNTIME)..."
    "$DOTNET" publish "$PROJECT" -c "$CONFIGURATION" -r "$RUNTIME" --self-contained true -o "$PUBLISH_DIR"
fi

if [[ ! -f "$PUBLISH_DIR/AuroraTweaks.exe" ]]; then
    echo "error: publish output is incomplete; missing $PUBLISH_DIR/AuroraTweaks.exe" >&2
    exit 1
fi

ISCC_BIN="${ISCC_PATH:-}"
if [[ -z "$ISCC_BIN" ]]; then
    ISCC_BIN="$(command -v iscc || command -v ISCC.exe || true)"
fi

if [[ -z "$ISCC_BIN" ]]; then
    cat >&2 <<'EOF'
error: Inno Setup compiler (ISCC.exe, version 6.7 or newer) was not found.

Inno Setup runs on Windows. Options:
  1. Build on Windows:      .\build-installer.ps1
  2. Linux with Wine:       install wine, then run this script with ISCC_PATH pointing to ISCC.exe
  3. Linux VM + Windows:    copy the repo (including artifacts/publish) to a Windows machine and run build-installer.ps1
  4. Direct compile:        ISCC.exe /DMyAppSource="C:\path\to\artifacts\publish" AuroraTweaks.iss

Inno Setup downloads: https://jrsoftware.org/isdl.php
EOF
    exit 2
fi

is_windows_shell() {
    case "$(uname -s)" in
        MINGW*|MSYS*|CYGWIN*) return 0 ;;
        *) return 1 ;;
    esac
}

if is_windows_shell; then
    (cd "$SCRIPT_DIR" && "$ISCC_BIN" "/DMyAppSource=$PUBLISH_DIR" "AuroraTweaks.iss")
elif [[ "$ISCC_BIN" == *.exe || "$ISCC_BIN" == *.EXE ]]; then
    if ! command -v wine >/dev/null 2>&1 || ! command -v winepath >/dev/null 2>&1; then
        cat >&2 <<EOF
error: ISCC.exe is a Windows program and this host is $(uname -s), without Wine.

Compile the installer on Windows with build-installer.ps1, or install Wine and re-run:
  wine "$ISCC_BIN" /DMyAppSource="<windows path to publish>" AuroraTweaks.iss

The app has already been published to:
  $PUBLISH_DIR
EOF
        exit 2
    fi
    WINDOWS_PUBLISH="$(winepath -w "$PUBLISH_DIR")"
    (cd "$SCRIPT_DIR" && wine "$ISCC_BIN" "/DMyAppSource=$WINDOWS_PUBLISH" "AuroraTweaks.iss")
else
    # A native wrapper or script that forwards to Inno Setup.
    (cd "$SCRIPT_DIR" && "$ISCC_BIN" "/DMyAppSource=$PUBLISH_DIR" "AuroraTweaks.iss")
fi

OUTPUT="$SCRIPT_DIR/Output/AuroraTweaks-Setup.exe"
if [[ ! -f "$OUTPUT" ]]; then
    echo "error: ISCC finished but $OUTPUT was not created." >&2
    exit 1
fi
echo "Installer created: $OUTPUT"
