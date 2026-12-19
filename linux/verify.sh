#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
base=$PWD
if [[ -d tests/merge-fixtures/Samples ]]; then cd tests/merge-fixtures; fi
export XDG_RUNTIME_DIR=$(mktemp -d)
export XDG_SESSION_TYPE=x11 XDG_CURRENT_DESKTOP=ubuntu:GNOME GNOME_SHELL_SESSION_MODE=ubuntu LIBGL_ALWAYS_SOFTWARE=1
unset WAYLAND_DISPLAY DBUS_SESSION_BUS_ADDRESS
ulimit -c 0
target=$(mktemp -d "$HOME/verify.XXXXXX")
echo "$target"
xvfb-run -a -s '-screen 0 1600x1000x24' dbus-run-session -- bash -ec '
gnome-shell --x11 --replace >"$1/gnome.log" 2>&1 &
wm=$!
sleep 4
kill -0 "$wm"
xprop -root _NET_SUPPORTING_WM_CHECK
"$2" --verify "$1" "$3"
kill -0 "$wm"
kill "$wm"
wait "$wm" || true
' desktop "$target" "$1" "$2" >"$target/session.log" 2>&1 || { tail -6 "$target/gnome.log"; tail -6 "$target/session.log"; tail -10 "$target"/run-*/checks.txt; exit 1; }
tail -6 "$target"/run-*/checks.txt
report=("$target"/run-*/checks.txt)
passed=$(grep -c '^PASS ' "${report[0]}")
test "$passed" -ge 138
grep -qx "TOTAL$passed" "${report[0]}"
grep -qx 'PASS resize adds previews and keeps current' "${report[0]}"
cd "$base"
mkdir -p "tests/ubuntu-$2"
cp "$target"/run-*/*.png "$target"/run-*/checks.txt "$target/gnome.log" "tests/ubuntu-$2/"
