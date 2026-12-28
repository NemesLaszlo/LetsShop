#!/usr/bin/env bash
# Checks the two servers of compose.cluster.yaml. Start them first, as that file says, then in this folder:
#   bash smoke.sh
# It takes about half a minute, stops server 1 for a moment and starts it again. The data stays as it is.
set -uo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

compose=(docker compose --file compose.cluster.yaml)
site=http://localhost:5210
failed=0

# check <what it proves> <expected> <found>
check() {
  if [ "$2" = "$3" ]; then
    echo "ok      $1"
  else
    echo "WRONG   $1: expected '$2', found '$3'"
    failed=$((failed + 1))
  fi
}

# The status that an address answers with, 000 when nobody answers.
status() { curl --silent --output /dev/null --max-time 5 --write-out '%{http_code}' "$@"; }

# ask <times> <address> [options of curl]: requests with an address of their own, so that the log of the proxy can say which servers
# answered them.
ask() {
  local mark="$2?check=$RANDOM$RANDOM"
  for _ in $(seq "$1"); do status "${@:3}" "$site$mark" >/dev/null; done
  sleep 1
  "${compose[@]}" logs --no-log-prefix proxy | grep -F "$mark" | grep -o 'server-[12]' | sort -u | paste -sd ' ' -
}

echo "Each server"
for port in 5211 5212; do
  check "port $port is ready" 200 "$(status "http://localhost:$port/health/ready")"
  check "with the database, Redis and the file store" 3 \
    "$(curl --silent "http://localhost:$port/health/ready" | grep -o '"[a-z]*":"Healthy"' | grep -vc '"status"')"
done

echo "Through the proxy"
check "the basket page" 200 "$(status "$site/basket")"
check "both servers answer" "server-1 server-2" "$(ask 10 /api/app)"
# The same browser again and again: it keeps every cookie that it gets.
cookies=$(mktemp)
check "one browser gets both servers" "server-1 server-2" "$(ask 10 /api/app --cookie "$cookies" --cookie-jar "$cookies")"
rm -f "$cookies"

echo "What Stripe sends"
webhook=/api/webhooks/stripe
# Not from Stripe, so no server believes it. The proxy has to let it through all the same, to either server and without a login.
event=(--header "Content-Type: application/json" --header "Stripe-Signature: t=1,v1=0" --data '{"id":"evt_check"}')
check "reaches both servers" "server-1 server-2" "$(ask 10 "$webhook" "${event[@]}")"
check "gets the answer of the server" "$(status "${event[@]}" "http://localhost:5211$webhook")" "$(status "${event[@]}" "$site$webhook")"

echo "Server 1 stops"
"${compose[@]}" stop server-1 >/dev/null 2>&1
# The proxy asks every 2 seconds who is ready.
sleep 4
check "the other one answers" server-2 "$(ask 10 /api/app)"
check "without an error" 200 "$(status "$site/api/app")"
check "and takes what Stripe sends" server-2 "$(ask 10 "$webhook" "${event[@]}")"
"${compose[@]}" up --detach --no-build --wait server-1 >/dev/null 2>&1
sleep 4
check "after its start, both answer again" "server-1 server-2" "$(ask 10 /api/app)"

if [ "$failed" -gt 0 ]; then
  echo "$failed checks failed. The log: docker compose --file compose.cluster.yaml logs"
  exit 1
fi
echo "All checks passed."
