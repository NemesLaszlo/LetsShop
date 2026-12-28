#!/bin/sh
# Checks the chart without a cluster: what it makes, what it refuses, and what it tells the person who installs it.
#   Docker/helm/test.sh
# It needs Helm 3 or 4. Without it, a container does the same, here started in the folder of LetsShop:
#   docker run --rm --volume "$PWD/Docker/helm:/helm:ro" --entrypoint /helm/test.sh alpine/helm:4.3.3
# With a folder after the command, it writes the objects of some installations into it, for a tool that knows the rules of Kubernetes.

chart=$(dirname "$0")/letsshop
folder=$1
failed=0

ok() { printf 'ok      %s\n' "$1"; }
wrong() { printf 'WRONG   %s\n' "$1"; printf '%s\n' "$2" | sed 's/^/        /'; failed=$((failed + 1)); }

# The options of Helm are in one text, separated by spaces, so $1 has no quotes in all these functions.
# shellcheck disable=SC2086
render() { helm template letsshop "$chart" --namespace letsshop --kube-version 1.35.0 $1 2>&1; }

# notes <options>: the text after an installation. Helm 3 shows it only with a cluster, so a copy of the chart gets one more template that
# makes it part of the output.
copy=$(mktemp -d)
trap 'rm -rf "$copy"' EXIT
cp -R "$chart" "$copy/letsshop"
printf 'notes: |\n%s\n' '{{ include (print .Template.BasePath "/NOTES.txt") . | indent 2 }}' > "$copy/letsshop/templates/notes.yaml"
# shellcheck disable=SC2086
notes() { helm template letsshop "$copy/letsshop" --namespace letsshop --kube-version 1.35.0 --show-only templates/notes.yaml $1 2>&1; }

# has <what it proves> <text> <line that has to be in it>, and hasNot for the opposite. Spaces at the beginning of a line do not count.
has() { if printf '%s\n' "$2" | sed 's/^[ -]*//' | grep -qxF -- "$3"; then ok "$1"; else wrong "$1" "missing: $3"; fi; }
hasNot() { if printf '%s\n' "$2" | sed 's/^[ -]*//' | grep -qxF -- "$3"; then wrong "$1" "there is: $3"; else ok "$1"; fi; }

# says <what it proves> <text> <part of it>, and saysNot for the opposite.
says() { case $2 in *"$3"*) ok "$1" ;; *) wrong "$1" "missing: $3
$2" ;; esac; }
saysNot() { case $2 in *"$3"*) wrong "$1" "there is: $3" ;; *) ok "$1" ;; esac; }

# refuses <part of the reason> <options> <the same options with the fault corrected>. The second installation has to work, otherwise the
# first one could have been refused for something else.
refuses() {
    if out=$(render "$2"); then wrong "refused: $1" "accepted: $2"; else says "refused: $1" "$out" "$1"; fi
    if out=$(render "$3"); then ok "         and accepted when corrected"; else wrong "accepted: $3" "$out"; fi
}

# keep <name> <objects>: writes them into the folder of the command.
keep() { [ -z "$folder" ] || printf '%s\n' "$2" > "$folder/$1.yaml"; }

echo "The chart"
if out=$(helm lint --strict "$chart" 2>&1); then ok "helm lint"; else wrong "helm lint" "$out"; fi

echo "Without any value"
out=$(render "")
keep default "$out"
has "one server" "$out" "replicas: 1"
hasNot "no ingress" "$out" "kind: Ingress"
hasNot "no Secret of its own" "$out" "kind: Secret"
has "the file system is read-only" "$out" "readOnlyRootFilesystem: true"
has "not root" "$out" "runAsNonRoot: true"
has "a folder for temporary files" "$out" "mountPath: /tmp/letsshop"
has "which is empty at the start" "$out" "emptyDir:"
has "a volume for the data" "$out" "mountPath: /app/data"
has "that Helm never deletes" "$out" "helm.sh/resource-policy: keep"
has "the old server stops first, because of SQLite" "$out" "type: Recreate"
has "a wait before the stop" "$out" "preStop:"
has "of 5 seconds" "$out" "seconds: 5"
has "and 45 for the whole stop" "$out" "terminationGracePeriodSeconds: 45"
has "a check of the start" "$out" "startupProbe:"
has "a check before it gets requests" "$out" "path: /health/ready"
has "a check whether it hangs" "$out" "livenessProbe:"
has "no image of a stranger from Docker Hub" "$out" "imagePullPolicy: Never"
has "the currency" "$out" "ShopSettings__Currency: usd"
has "the countries" "$out" 'ShopSettings__Countries: "US"'
hasNot "no key of Stripe" "$out" "name: StripeSettings__SecretKey"
hasNot "no volume for the log files" "$out" "mountPath: /app/data/Logs"

echo "Payments"
out=$(render "--set stripe.secretName=letsshop-stripe")
keep payments "$out"
for value in SecretKey PublishableKey WebhookSecret; do
    has "$value comes from the Secret" "$out" "key: StripeSettings__$value"
done
hasNot "which is not made" "$out" "kind: Secret"
# name <number> <setting>: an entry of "env" that takes a setting from a Secret with other keys.
name() { printf 'env[%s].name=StripeSettings__%s,env[%s].valueFrom.secretKeyRef.name=x,env[%s].valueFrom.secretKeyRef.key=%s' "$1" "$2" "$1" "$1" "$2"; }
stripe="--set $(name 0 SecretKey) --set $(name 1 PublishableKey) --set $(name 2 WebhookSecret)"
has "they can also come from a Secret with other keys" "$(render "$stripe")" "key: WebhookSecret"

echo "Several servers with everything"
several="--set replicas=2,database.type=Postgres,cache.type=Redis,files.type=AmazonS3"
web="--set publicUrl=https://letsshop.example.com,trustedProxies[0]=10.244.0.0/16"
out=$(render "$several $web --set ingress.enabled=true,ingress.tlsSecretName=letsshop-tls,mail.host=smtp.example.com \
    --set secrets[0]=letsshop-secrets,secretFiles[0]=letsshop-key \
    --set image.repository=registry.example.com/letsshop,settings.Example.LargeNumber=10000000 \
    --set env[0].name=ConnectionStrings__InternalDb,env[0].valueFrom.secretKeyRef.name=database,env[0].valueFrom.secretKeyRef.key=url")
keep several "$out"
has "a data folder for what does not have to last" "$out" "mountPath: /app/data"
has "two servers" "$out" "replicas: 2"
has "the new server starts first" "$out" "type: RollingUpdate"
hasNot "no volume that has to be kept" "$out" "kind: PersistentVolumeClaim"
has "the host of the ingress is that of publicUrl" "$out" "host: letsshop.example.com"
has "the Secret is named" "$out" "name: letsshop-secrets"
has "the Secret with files too" "$out" "secretName: letsshop-key"
has "and it becomes a folder" "$out" "mountPath: /etc/letsshop/letsshop-key"
hasNot "and not made" "$out" "kind: Secret"
has "the proxies arrive" "$out" 'HttpSettings__TrustedProxies__0: "10.244.0.0/16"'
has "the image comes from the registry" "$out" "imagePullPolicy: IfNotPresent"
has "a setting with a large number arrives" "$out" 'Example__LargeNumber: "10000000"'

echo "Several servers with a shared folder"
shared="--set replicas=2,database.type=Postgres,cache.type=Redis,data.accessMode=ReadWriteMany"
out=$(render "$shared")
keep shared "$out"
has "the log files of all servers can have a volume of their own" "$(render "$several --set logs.existingClaim=my-logs")" "claimName: my-logs"
has "in the folder of the log files" "$(render "$several --set logs.existingClaim=my-logs")" "mountPath: /app/data/Logs"
has "where each one has a file with the name of its pod" "$(render "$several --set logs.existingClaim=my-logs")" "Serilog__WriteTo__1__Args__path: /app/data/Logs/log-%SERVER_NAME%-.txt"
has "the new server starts first" "$out" "type: RollingUpdate"
has "the volume can be shared" "$out" "ReadWriteMany"
has "each server has a log file of its own, outside of it" "$out" "Serilog__WriteTo__1__Args__path: /tmp/letsshop/Logs/log-.txt"
has "a disk for one node makes the old server stop first" "$(render "--set database.type=Postgres")" "type: Recreate"
hasNot "a volume that exists is not made again" "$(render "--set data.existingClaim=my-disk")" "kind: PersistentVolumeClaim"

echo "What it refuses"
refuses "database.type is Sqlite: only one server can use that file" \
    "$several --set database.type=Sqlite" "$several"
refuses "cache.type is InMemory: a server would go on showing products as they were" \
    "$several --set cache.type=InMemory" "$several"
refuses "data.accessMode is ReadWriteOnce: servers on other nodes could not reach the pictures" \
    "$shared --set data.accessMode=ReadWriteOnce" "$shared"
refuses "ingress.enabled is true, but publicUrl is empty" \
    "--set ingress.enabled=true $web --set publicUrl=" "--set ingress.enabled=true $web"
refuses "ingress.enabled is true, but trustedProxies is empty" \
    "--set ingress.enabled=true $web --set trustedProxies=null" "--set ingress.enabled=true $web"
refuses "mail.host is set, but publicUrl is empty" \
    "--set mail.host=smtp.example.com" "--set mail.host=smtp.example.com,publicUrl=https://letsshop.example.com"
refuses "Set database.type instead" \
    "--set settings.ConnectionStrings.InternalDbType=Postgres" "--set settings.ConnectionStrings.Schema=letsshop"
refuses "Set cache.type instead" \
    "--set env[0].name=cachesettings__type,env[0].value=Redis" "--set env[0].name=Serilog__MinimumLevel__Default,env[0].value=Debug"
refuses "FileStorage__AmazonS3__SecretKey is a secret" \
    "--set files.type=AmazonS3,settings.FileStorage.AmazonS3.SecretKey=x" "--set files.type=AmazonS3,settings.FileStorage.AmazonS3.BucketName=x"
refuses "ConnectionStrings__InternalDb is a secret" \
    "--set env[0].name=ConnectionStrings__InternalDb,env[0].value=x" \
    "--set env[0].name=ConnectionStrings__InternalDb,env[0].valueFrom.secretKeyRef.name=x,env[0].valueFrom.secretKeyRef.key=x"
refuses "Set shop.currency instead" "--set settings.ShopSettings.Currency=eur" "--set shop.currency=eur"
refuses "Put it into a Secret, and the name of that into stripe.secretName" "$stripe --set env[0].value=sk_test_x,env[0].valueFrom=null" "$stripe"
refuses "the values have StripeSettings__SecretKey, but not StripeSettings__PublishableKey and StripeSettings__WebhookSecret" \
    "--set $(name 0 SecretKey)" "$stripe"
refuses "the values have StripeSettings__WebhookSecret, but not StripeSettings__SecretKey and StripeSettings__PublishableKey" \
    "--set $(name 0 WebhookSecret)" "$stripe"
refuses "the values have StripeSettings__SecretKey and StripeSettings__PublishableKey, but not StripeSettings__WebhookSecret" \
    "--set $(name 0 SecretKey) --set $(name 1 PublishableKey)" "$stripe"
refuses "and also stripe.secretName" "$stripe --set stripe.secretName=letsshop-stripe" "$stripe"
# These come from values.schema.json, in the words of Helm.
refuses "currency" "--set shop.currency=EUR" "--set shop.currency=eur"
refuses "countries" "--set shop.countries=USA" "--set shop.countries=US\,CA"
refuses "reservationMinutes" "--set shop.reservationMinutes=3" "--set shop.reservationMinutes=5"
refuses "returnsUrl" "--set shop.returnsUrl=javascript:alert(1)" "--set shop.returnsUrl=https://example.com/returns"
refuses "replica" "--set replica=2" "--set replicas=1"
refuses "publicUrl" "--set publicUrl=https://example.com/letsshop" "--set publicUrl=https://letsshop.example.com"
refuses "database" "--set database.type=postgres" "--set database.type=Postgres"
refuses "secretFiles" "--set secretFiles[0]=../../app" "--set secretFiles[0]=letsshop-key"

echo "What it tells"
out=$(notes "")
says "the installation is done" "$out" "LetsShop is installed"
says "create the administrator first" "$out" "Create the administrator right after the installation, before the application is reachable"
says "how to get there" "$out" "kubectl port-forward service/letsshop 8080:80 --namespace letsshop"
says "that payments are not set up" "$out" "They are not set up yet"
says "and which address Stripe will need" "$out" "https://<your address>/api/webhooks/stripe"
out=$(notes "--set stripe.secretName=letsshop-stripe,publicUrl=https://letsshop.example.com/")
says "the address of the webhook" "$out" "  https://letsshop.example.com/api/webhooks/stripe"
saysNot "and nothing about setting up payments" "$out" "They are not set up yet"
saysNot "the same when the values of Stripe are under env" "$(notes "$stripe")" "They are not set up yet"
says "hurry when others can reach it already" "$(notes "$web --set ingress.enabled=true")" "Do it now"
out=$(notes "$web --set ingress.enabled=true --is-upgrade")
says "the address after an update" "$out" "https://letsshop.example.com"
saysNot "and nothing about the administrator" "$out" "ADMINISTRATOR"

if [ "$failed" -gt 0 ]; then echo "$failed checks failed."; exit 1; fi
echo "All checks passed."
