# Kubernetes

Kubernetes runs containers on a group of computers, a cluster. It starts them, watches them and replaces them when one breaks. LetsShop comes with a
**chart**: a set of templates from which the tool Helm makes everything that Kubernetes needs.

Take this way when you have a cluster already, and somebody who looks after it. A small shop does not need a cluster.

- [Before you start](#before-you-start)
- [Bring the image into the cluster](#bring-the-image-into-the-cluster)
- [Install it](#install-it)
- [Create the administrator](#create-the-administrator)
- [Set up the shop](#set-up-the-shop)
- [Open it for others](#open-it-for-others)
- [Payments](#payments)
- [Change a setting](#change-a-setting)
- [Bring a new version](#bring-a-new-version)
- [Work on the data while the shop is stopped](#work-on-the-data-while-the-shop-is-stopped)
- [Remove it](#remove-it)
- [When something goes wrong](#when-something-goes-wrong)
- [In detail](#in-detail)
- [Sources](#sources)

![What the chart makes in the cluster, with the volume, the Service and the way in](diagrams/kubernetes.png)

## Before you start

| What | Why |
|---|---|
| Kubernetes 1.30 or newer, and `kubectl` that may work with it | the cluster, and the tool that talks to it |
| [Helm](https://helm.sh/docs/intro/install/) 3 or 4 | installs the chart |
| Docker and Git on your computer | to build the image |
| a registry of your own, unless the cluster runs on your computer | a store for images, from which the cluster takes them |
| an ingress controller in the cluster | the proxy that lets people in. Not needed for the first try |

Get the source code:

```bash
git clone --recurse-submodules https://github.com/NemesLaszlo/LetsShop.git
cd LetsShop
```

## Bring the image into the cluster

1. Build it, in the folder `LetsShop`:

   ```bash
   docker build -f Docker/Dockerfile -t letsshop .
   ```

2. Give it to the cluster:

   | Your cluster | Commands |
   |---|---|
   | minikube | `minikube image load letsshop:latest` |
   | kind | `kind load docker-image letsshop:latest` |
   | any other | the two below, with the name of your registry |

   ```bash
   docker tag letsshop registry.example.com/letsshop:2.0.0
   docker push registry.example.com/letsshop:2.0.0
   ```

Give each build a tag of its own, the part behind the colon. With the same tag again, the cluster goes on with the old image. Let the registry ask for
a login, so that strangers do not get your image.

## Install it

1. Make a file `my-values.yaml` in the folder `Docker/helm`. It holds only what differs from the chart. With a registry:

   ```yaml
   image:
     repository: registry.example.com/letsshop
     tag: "2.0.0"
   ```

   With minikube or kind, the file can stay empty.
2. Install, in the folder `Docker/helm`:

   ```bash
   helm install letsshop ./letsshop --namespace letsshop --create-namespace --values my-values.yaml
   ```

   A **namespace** is a part of the cluster with a name of its own. Helm answers with the next commands. This one waits until LetsShop has started:

   ```bash
   kubectl rollout status deployment/letsshop --namespace letsshop
   ```

You now have one server with SQLite and a volume of 10 GB. Nobody outside the cluster can reach it yet.

## Create the administrator

This opens a way that only your computer can use:

```bash
kubectl port-forward service/letsshop 8080:80 --namespace letsshop
```

Keep it running, open `http://localhost:8080` in Chrome, Edge or Firefox, and go to the sign-in page. It shows a form for the first administrator.
Fill it in now. The first visitor can do that, whoever it is, so do it before the next steps. Until then nobody can create an account, and so nobody
can order.

## Set up the shop

The shop is empty, and some choices are easier before the first order. Add them to `my-values.yaml`:

```yaml
shop:
  currency: eur
  countries: DE,AT
  sellerEmail: orders@example.com
```

| Value | Default | What to write |
|---|---|---|
| `shop.currency` | `usd` | the currency of all prices. **Choose it before the first order.** Afterwards the shop does not start with another one |
| `shop.countries` | `US` | the countries that you ship to, as codes of two letters with commas between them |
| `shop.reservationMinutes` | `30` | how long an unpaid order holds its goods, 5 to 120 |
| `shop.sellerEmail` | empty | who hears about new orders. Needs a mail server, see [Change a setting](#change-a-setting) |
| `shop.returnsUrl` | empty | a link to your rules for returns |

All except the currency can also be changed on the page Administration > Settings. What was changed there comes before these values.

They apply with the `helm upgrade` of the next step. What else a shop needs is on
[Before you sell](Before-You-Sell.md).

## Open it for others

People come in through the **ingress controller**, the proxy of the cluster. Add this to `my-values.yaml`:

```yaml
publicUrl: https://letsshop.example.com
trustedProxies: [10.244.0.0/16]
ingress:
  enabled: true
  className: traefik
  tlsSecretName: letsshop-tls
```

| Value | What to write |
|---|---|
| `publicUrl` | the address that people type |
| `trustedProxies` | the addresses of the pods of the controller. `kubectl get pods --all-namespaces --output wide` shows them. A pod gets a new address at each start, so most clusters need the range of all pods |
| `ingress.className` | one of `kubectl get ingressclass`. Empty means the default of the cluster |
| `ingress.tlsSecretName` | the Secret with the certificate. Empty when the controller has the certificate itself |

If you have the certificate as two files, this makes the Secret:

```bash
kubectl create secret tls letsshop-tls --namespace letsshop --cert=letsshop.crt --key=letsshop.key
```

Then bring the values into the cluster:

```bash
helm upgrade letsshop ./letsshop --namespace letsshop --values my-values.yaml
```

Pictures of products need requests of up to 11 MB. Traefik, HAProxy and the load balancer of AWS allow that as installed. For the NGINX controller
of F5, [`values.yaml`](../Docker/helm/letsshop/values.yaml) has the line under `ingress.annotations`.

Everything in the range of `trustedProxies` can claim to be any visitor. If it is the range of all pods, add a NetworkPolicy, a firewall rule inside
the cluster, that lets only the ingress controller reach LetsShop.

## Payments

Without the keys of Stripe the shop runs, and its checkout says that payments are not set up. With them:

1. Get [the three values](Stripe.md#the-three-values). The shop needs its address for that, so do the step before first.
2. Put them into a Secret. The lines for it are in [`values.yaml`](../Docker/helm/letsshop/values.yaml) under `stripe`.
3. Name the Secret in `my-values.yaml`, and run `helm upgrade`:

   ```yaml
   stripe:
     secretName: letsshop-stripe
   ```

The chart wants all three values, also with test keys. While one is missing in the Secret, the new server does not start, and `kubectl describe pods`
names it.

Stripe calls the shop at `/api/webhooks/stripe` and signs what it sends. **No proxy may change these requests or ask for a login there,** otherwise
the shop refuses them. This also counts for a login page that you put in front of a shop that is not open yet.

## Change a setting

Change `my-values.yaml` and run `helm upgrade` as above. LetsShop starts again with the new values. The most common ones have a name of their own in
the chart, and all others go under `settings`, with the names of [`appsettings.json`](../Backend/LetsShop/appsettings.json):

```yaml
mail:
  host: smtp.example.com
  fromEmail: no-reply@example.com
settings:
  Serilog:
    MinimumLevel:
      Default: Debug
```

**Passwords do not belong in this file**, because Helm keeps it where others may read it. The chart refuses the ones it recognizes. They go into a
**Secret**, an object of Kubernetes for passwords and keys:

1. Write them into a file `secrets.env`, one in each line:

   ```
   EmailSettings__SmtpUser=letsshop
   EmailSettings__SmtpPassword=...
   ```

2. Make the Secret, and delete the file:

   ```bash
   kubectl create secret generic letsshop-secrets --namespace letsshop --from-env-file=secrets.env
   ```

3. Name it in `my-values.yaml`, and run `helm upgrade`:

   ```yaml
   secrets: [letsshop-secrets]
   ```

When only the Secret has changed, start the servers again:

```bash
kubectl rollout restart deployment/letsshop --namespace letsshop
```

## Bring a new version

Make a [copy of the data](#work-on-the-data-while-the-shop-is-stopped) first. Then build the new version with a new tag, push it, write the tag into
`my-values.yaml` and run `helm upgrade`. LetsShop updates its tables at the start.

## Work on the data while the shop is stopped

A backup and the move to another database need a shop that is stopped, and still a program that can read the volume. A small pod does that. If your
cluster can make a copy of a volume by itself, called a snapshot, use that for the backup.

1. Make a file `work-pod.yaml`. If your image comes from a registry, write its name into it, and `IfNotPresent` in place of `Never`:

   ```yaml
   apiVersion: v1
   kind: Pod
   metadata:
     name: letsshop-work
   spec:
     securityContext:
       runAsUser: 1654
       runAsGroup: 1654
       fsGroup: 1654
     containers:
       - name: work
         image: letsshop:latest
         imagePullPolicy: Never
         command: ["sleep", "infinity"]
         volumeMounts:
           - name: data
             mountPath: /app/data
     volumes:
       - name: data
         persistentVolumeClaim:
           claimName: letsshop-data
   ```

2. Stop LetsShop and start the pod:

   ```bash
   kubectl scale deployment/letsshop --replicas=0 --namespace letsshop
   kubectl wait --for=delete pod --selector app.kubernetes.io/instance=letsshop --namespace letsshop --timeout=60s
   kubectl apply --filename work-pod.yaml --namespace letsshop
   kubectl wait --for=condition=Ready pod/letsshop-work --namespace letsshop
   ```

3. Do the work. This packs the database and the pictures into a file on your computer. Run it in Bash, because older versions of PowerShell damage
   the file:

   ```bash
   kubectl exec letsshop-work --namespace letsshop -- sh -c 'cd /app/data && tar -czf - database.db* FileStorage' > letsshop-data.tar.gz
   ```

   The move is on [Command line](Command-Line.md#move-to-another-database).

4. Remove the pod and start LetsShop again:

   ```bash
   kubectl delete pod letsshop-work --namespace letsshop
   kubectl scale deployment/letsshop --replicas=1 --namespace letsshop
   ```

   After a move, write the new database into your values, and run `helm upgrade` in place of the second line. Otherwise the shop starts with the old
   one.

Nobody can buy in the meantime. A payment that was on its way is not lost, because Stripe repeats its messages. Keep `my-values.yaml` with the copy,
and the passwords from your Secrets in the place where you keep passwords.

This is for SQLite and pictures on the volume. A database server and a store in the cloud have tools of their own, see
[Databases](Databases.md#what-to-save) and [Files and mail](Files-and-Mail.md#what-to-save).

## Remove it

```bash
helm uninstall letsshop --namespace letsshop
```

The volume with the data stays. This deletes it. **The orders and the pictures are gone then, and nothing brings them back.** You may have to keep
orders for years, so make a copy first:

```bash
kubectl delete pvc letsshop-data --namespace letsshop
```

Then remove the webhook in the Stripe Dashboard, otherwise Stripe goes on calling an address that does not answer.

## When something goes wrong

These two say why LetsShop does not start:

```bash
kubectl describe pods --selector app.kubernetes.io/instance=letsshop --namespace letsshop
kubectl logs deployment/letsshop --namespace letsshop
```

| What you see | What to do |
|---|---|
| `The chart refuses these values:` | nothing was changed. Below it is a line for each problem, with what to set instead |
| `ErrImageNeverPull` | the image is not in the cluster. Load it as [above](#bring-the-image-into-the-cluster), or write your registry into `image.repository` |
| `ImagePullBackOff` | the cluster cannot get the image from the registry: a wrong name or tag, or a missing login, see `image.pullSecrets` |
| the pod stays `Pending` | often there is no storage for the volume. `kubectl get storageclass` shows what the cluster has. The value is `data.storageClass` |
| after an update, the old version still runs | the tag was the same as before |
| `couldn't find key` with the name of a value of Stripe | the Secret in `stripe.secretName` has to hold all three |
| orders stay unpaid although the customer has paid | the requests of Stripe do not get through, see [Payments](#payments) |

Some of the lines behind `The chart refuses these values:`

| The line begins with | Why |
|---|---|
| `replicas is 2, but database.type is Sqlite` | only one server can use this file |
| `replicas is 2, but cache.type is InMemory` | a server would go on showing old prices after a change at another one |
| `ingress.enabled is true, but publicUrl is empty` | LetsShop has to know its address |
| `ingress.enabled is true, but trustedProxies is empty` | all visitors would look like one, and wrong passwords of one would lock out the others |
| `mail.host is set, but publicUrl is empty` | the links in the mails begin with it |
| `ConnectionStrings__InternalDb is a secret` | it belongs into a Secret |
| `the values have StripeSettings__SecretKey, but not` | payments need all three values, best through `stripe.secretName` |

## In detail

### What the chart makes

| Object | Name | What it is |
|---|---|---|
| Deployment | `letsshop` | the servers, one as shipped |
| Service | `letsshop` | the address inside the cluster, port 80 |
| ConfigMap | `letsshop` | the settings that are no secret |
| PersistentVolumeClaim | `letsshop-data` | the volume with the database and the pictures |
| Ingress | `letsshop` | the way in, only with `ingress.enabled` |

They are called like the installation, the first `letsshop` in `helm install`.

### The most important values

| Value | Default | Description |
|---|---|---|
| `replicas` | `1` | the number of servers |
| `database.type` | `Sqlite` | `Sqlite`, `MsSql`, `Postgres` or `MySql`. The last three need `ConnectionStrings__InternalDb` in a Secret |
| `cache.type` | `InMemory` | `InMemory` or `Redis` |
| `files.type` | `Physical` | where the pictures are. `Physical` is the volume |
| `data.size` | `10Gi` | the size of the volume. It can grow later if the storage allows it, and never shrink |
| `data.storageClass` | empty | the kind of storage. SQLite needs a disk and breaks on a network share |
| `data.accessMode` | `ReadWriteOnce` | `ReadWriteMany` for several servers that share the volume |
| `logs.existingClaim` | empty | a volume of yours for the log files of all servers |
| `resources` | 100m, 256Mi, at most 1Gi | processor and memory that are kept free, and the most memory it gets |
| `startSeconds` | `600` | how long a start may take. Raise it before the update of a very large database |

[`values.yaml`](../Docker/helm/letsshop/values.yaml) explains all of them.

### Several servers

They need a database server, Redis and a file store that all of them reach, see
[One server and several](Architecture.md#one-server-and-several). The chart refuses values that do not fit together. The ingress controller needs
nothing special, because each server can answer every request.

Each server writes log files of its own and shows only those, and they are gone with its pod. With `logs.existingClaim` they stay, and the page
Administration > Log files has those of all servers. The claim has to be able to do `ReadWriteMany`, and the user with the number 1654 has to be able
to write there. The files have the names of the pods. Delete those of pods that are gone from time to time.

### What happens at a change

With SQLite, or with a volume for one node, Kubernetes stops the old server before it starts the new one, and the shop is away for a moment.
Otherwise the new server starts first. A server that stops still answers the requests that it has.

### A certificate for the login keys

LetsShop keeps the keys that protect the login cookies in the database. If you want them encrypted there, give it a certificate:

```bash
kubectl create secret generic letsshop-key --namespace letsshop --from-file=key.pfx
```

```yaml
secretFiles: [letsshop-key]
settings:
  LoginSettings:
    KeyCertificate:
      Path: /etc/letsshop/letsshop-key/key.pfx
```

The password of the file goes into your Secret as `LoginSettings__KeyCertificate__Password`. Keep a copy of the certificate with your backup.

### The Gateway API

If your cluster uses the Gateway API and no Ingress, leave `ingress.enabled` at `false`, set `publicUrl` and `trustedProxies` all the same, and write
an HTTPRoute that leads to the Service.

## Sources

- [Using Helm](https://helm.sh/docs/intro/using_helm/)
- Kubernetes: [Secrets](https://kubernetes.io/docs/concepts/configuration/secret/),
  [volumes](https://kubernetes.io/docs/concepts/storage/persistent-volumes/),
  [network policies](https://kubernetes.io/docs/concepts/services-networking/network-policies/)
