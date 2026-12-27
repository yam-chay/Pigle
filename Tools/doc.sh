#!/bin/bash
# Read one section instead of a whole document.
#   Tools/doc.sh                     the sections of ARCHITECTURE.md, with their size
#   Tools/doc.sh "oak"               the sections whose title holds this text
#   Tools/doc.sh other.md ["text"]   the same for another file
f="$(dirname "$0")/../ARCHITECTURE.md"
[[ "$1" == *.md ]] && { f="$1"; shift; }
[ -f "$f" ] || { echo "no such file: $f" >&2; exit 1; }
awk -v want="$(echo "$1" | tr '[:upper:]' '[:lower:]')" '
  function flush() { if (title != "" && want == "") printf "%6d  %s\n", size, title }
  /^```/ { code = !code }
  /^#+ / && !code { flush(); match($0, /^#+/); level = RLENGTH; title = $0; size = 0
    if (on && level <= from) on = 0
    if (want != "" && !on && index(tolower($0), want)) { on = 1; from = level; found = 1 } }
  { size += length($0) + 1; if (on) print }
  END { flush(); if (want != "" && !found) { print "no section title holds: " want > "/dev/stderr"; exit 1 } }' "$f"
