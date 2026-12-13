#!/usr/bin/env bash
# Copy the app's SQLite database off an Android device/emulator so you can
# inspect it on your laptop.
#
#   ./scripts/pull-db.sh              # writes ./medicinereminder.db3
#   ./scripts/pull-db.sh /tmp/out.db3 # or wherever you like
#
# Requires a DEBUG build installed — `run-as` refuses Release builds, which is
# an Android security feature, not a bug.

set -euo pipefail

PACKAGE="com.companyname.medicinereminder"
REMOTE_DIR="/data/user/0/${PACKAGE}/files"
DB_NAME="medicinereminder.db3"
OUT="${1:-./${DB_NAME}}"

ADB="${ANDROID_HOME:-$HOME/Android/Sdk}/platform-tools/adb"
command -v adb >/dev/null 2>&1 && ADB="$(command -v adb)"
[ -x "$ADB" ] || { echo "adb not found. Set ANDROID_HOME or add platform-tools to PATH." >&2; exit 1; }

if [ -z "$("$ADB" devices | sed '1d' | grep -w device || true)" ]; then
	echo "No device attached. Start the emulator first:" >&2
	echo "  \${ANDROID_HOME:-\$HOME/Android/Sdk}/emulator/emulator -avd Pixel_8 &" >&2
	exit 1
fi

# SQLite runs in WAL mode, so recent writes live in the -wal sidecar file rather
# than the main database. Copying only the .db3 gives you a database with zero
# tables. All three files have to travel together.
for ext in "" "-wal" "-shm"; do
	if "$ADB" exec-out "run-as ${PACKAGE} test -f ${REMOTE_DIR}/${DB_NAME}${ext}" 2>/dev/null; then
		"$ADB" exec-out "run-as ${PACKAGE} cat ${REMOTE_DIR}/${DB_NAME}${ext}" > "${OUT}${ext}"
		printf '  pulled %-28s %s bytes\n' "${DB_NAME}${ext}" "$(stat -c%s "${OUT}${ext}")"
	fi
done

echo
echo "Wrote ${OUT}"
echo "Inspect it with:"
echo "  sqlite3 ${OUT} '.tables'"
echo "  sqlite3 ${OUT} -header -column 'SELECT * FROM Medicines;'"
echo "  sqlitebrowser ${OUT}     # GUI, if installed"
