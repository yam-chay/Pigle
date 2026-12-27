#!/bin/bash
# A task's card: one comment on its Issue, starting with "CARD", kept up to date. It is all that whoever continues the task needs.
#   Tools/card.sh get 164            print it
#   Tools/card.sh set 164 card.md    write it (replaces the old one)
#   Tools/card.sh new                an empty card
repo="yam-chay/Pigle"
id() { gh api "repos/$repo/issues/$1/comments" --paginate --jq '.[] | select(.body | startswith("CARD")) | .id' | tail -1; }
case "$1" in
  get) c="$(id "$2")"; [ -n "$c" ] || { echo "no card on #$2" >&2; exit 1; }; gh api "repos/$repo/issues/comments/$c" --jq .body ;;
  set) [ "$(head -c4 "$3")" = CARD ] || { echo "a card starts with CARD" >&2; exit 1; }
       c="$(id "$2")"
       if [ -n "$c" ]; then gh api -X PATCH "repos/$repo/issues/comments/$c" -F body=@"$3" --jq .html_url
       else gh api "repos/$repo/issues/$2/comments" -F body=@"$3" --jq .html_url; fi ;;
  new) cat <<'C'
CARD
**Goal:** what the player gets, in one sentence.
**Approved by Yam:** what, where (sketch or build), and his words. Not to be changed.
**Rejected by Yam:** what was tried and why it fell. Not to be brought back.
**Acceptance:** a list that can each be answered yes or no, by looking or playing.
**Out of scope:**
**Branch and files:**
**Stages:** one commit each. [ ] 1 … [ ] 2 …
**Now:** last finished stage, commit.
**Next step:** exactly what to do first when continuing.
**Decided on the way:**
**Not checked:**
C
  ;;
  *) sed -n 2,6p "$0"; exit 1 ;;
esac
