#!/usr/bin/env bash
# Polls nuget.org for the versions of PACKAGE_ID every POLL_SECONDS and gives up after WAIT_SECONDS.
# Exits 0 only if nuget.org serves RELEASE_VERSION in lowercase, otherwise with a non-zero code.
set -e

url="https://api.nuget.org/v3-flatcontainerX/$PACKAGE_ID/index.json"
version="${RELEASE_VERSION,,}"
index="$(mktemp)"

served() {
  local status jq_status=0
  status="$(curl -sS --max-time 20 -o "$index" -w '%{http_code}' "$url")" &&
    [ "$status" = 200 ] || return 1

  jq -e --arg v "$version" '.versions | arrays | any(.[]; . == $v)' "$index" > /dev/null ||
    jq_status=$?

  if (( jq_status == 3 || jq_status == 127 )); then
    echo "jq exited with code $jq_status, so the script cannot read the answer from nuget.org." >&2
    exit "$jq_status"
  fi

  return "$jq_status"
}

until served; do
  if (( SECONDS >= WAIT_SECONDS )); then
    echo "nuget.org does not serve $PACKAGE_ID $version after $WAIT_SECONDS seconds." \
      "The push already ran; re-run only the failed jobs to check again." >&2
    exit 1
  fi

  sleep "$POLL_SECONDS"
done

echo "nuget.org serves $PACKAGE_ID $version."
