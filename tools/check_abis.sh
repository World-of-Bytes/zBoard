#!/usr/bin/env bash
# Prüft, dass jede übergebene .apk/.aab native Bibliotheken für alle unterstützten ABIs enthält.
# Aufruf: tools/check_abis.sh <datei.apk|datei.aab> [...]
# Die Liste muss zu <RuntimeIdentifiers> in den .csproj passen (android-arm, android-arm64, android-x64).
set -euo pipefail

# Überschreibbar: REQUIRED_ABIS="armeabi-v7a arm64-v8a" tools/check_abis.sh …
read -r -a REQUIRED_ABIS <<< "${REQUIRED_ABIS:-armeabi-v7a arm64-v8a x86_64}"

if [ "$#" -eq 0 ]; then
  echo "Aufruf: $0 <datei.apk|datei.aab> [...]" >&2
  exit 2
fi

status=0
for pkg in "$@"; do
  # .apk: lib/<abi>/…, .aab: <modul>/lib/<abi>/…
  found=$(unzip -Z1 "$pkg" | grep -oE '(^|/)lib/[^/]+/' | sed -E 's#^.*lib/([^/]+)/$#\1#' | sort -u)
  echo "$pkg: ${found//$'\n'/ }"
  for abi in "${REQUIRED_ABIS[@]}"; do
    if ! grep -qx "$abi" <<< "$found"; then
      echo "::error::$pkg enthält keine nativen Bibliotheken für $abi"
      status=1
    fi
  done
done
exit $status
