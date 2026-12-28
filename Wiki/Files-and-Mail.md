# Files and mail

Two things that LetsShop hands over to others: the pictures of the products go into a file store, and mails go to a mail server. As shipped, the file
store is a folder, and there is no mail server. The shop runs like that. Before you sell, set up the mail, because a buyer expects one after paying.

- [What happens to a picture](#what-happens-to-a-picture)
- [Which file store to take](#which-file-store-to-take)
- [A folder or a network share](#a-folder-or-a-network-share)
- [A store in the cloud](#a-store-in-the-cloud)
- [Check the pictures](#check-the-pictures)
- [What to save](#what-to-save)
- [Move to another store](#move-to-another-store)
- [Mail: what it is for](#mail-what-it-is-for)
- [Set up the mail server](#set-up-the-mail-server)
- [Check the mail](#check-the-mail)
- [What usually goes wrong with mail](#what-usually-goes-wrong-with-mail)
- [In detail](#in-detail)

## What happens to a picture

![A picture is checked, painted anew in three sizes, stored, and shown to every visitor](diagrams/product-picture.png)

**Pictures of products are public.** Everybody who opens the shop can see them, and anybody can copy their address. So put nothing into a picture that
is not for everybody, such as a label with the price that you paid yourself. The place where a photo was taken is not in it any more, because LetsShop
paints new pictures and keeps only what can be seen.

A product that is switched off disappears from the shop. A picture that you remove from a product cannot be loaded from LetsShop any more, but a
browser that has seen it can keep it for up to a year.

## Which file store to take

| `FileStorage:Type` | Take it when |
|---|---|
| `Physical` (default) | LetsShop runs on one server, or on several that share a folder |
| `AmazonS3` | you use Amazon Web Services |
| `AzureBlob` | you use Microsoft Azure |
| `Minio` | you run MinIO yourself, or another store that speaks the protocol of S3 |
| `GoogleCloudStorage` | you use Google Cloud |
| `Box` | you have Box already |
| `SharePoint` | you have SharePoint Online already |

If you do not know, stay with the folder. Box and SharePoint are made for people who work together on documents. For the pictures of a shop, one of
the others fits better.

All settings begin with `FileStorage:` and apply after a restart. LetsShop reads only the block of the chosen type.

## A folder or a network share

| Setting | Default | Description |
|---|---|---|
| `FileStorage:Type` | `Physical` | |
| `FileStorage:Physical:RootPath` | `FileStorage` | The folder. A relative path starts at the folder of LetsShop. In a container, the default is `data/FileStorage`, in the volume `/app/data` |

```
FileStorage__Physical__RootPath=/mnt/letsshop
```

A network share works for the files, for example `\\server\share\letsshop` on Windows. The account that runs LetsShop needs the right to read, write
and delete there, and nobody else needs any. In a container, the folder has to be a volume. Otherwise the files are gone with the container.

## A store in the cloud

Every value marked "secret" is better given as an environment variable or through the secret store of your platform. `RootPath` is always optional. It
is a folder in the store, such as `letsshop/files`, and empty means the top.

**Keep the store private,** although the pictures are public. Browsers never go there. LetsShop reads a picture and passes it on, so nobody else needs
a way into your store.

### Amazon S3

Create a bucket, and a user who may read, write, list and delete in it.

| Setting | Required | Where to find it |
|---|---|---|
| `FileStorage:AmazonS3:AccessKey` | yes | AWS console > IAM > Users > the user > Security credentials > Create access key |
| `FileStorage:AmazonS3:SecretKey` | yes, secret | On the last page after "Create access key". It is shown only once |
| `FileStorage:AmazonS3:BucketName` | yes | AWS console > S3. The bucket has to exist |
| `FileStorage:AmazonS3:BucketRegion` | yes | In the same list, for example `eu-central-1` |
| `FileStorage:AmazonS3:RootPath` | no | |

```
FileStorage__Type=AmazonS3
FileStorage__AmazonS3__AccessKey=...
FileStorage__AmazonS3__SecretKey=...
FileStorage__AmazonS3__BucketName=letsshop
FileStorage__AmazonS3__BucketRegion=eu-central-1
```

### Azure Blob Storage

| Setting | Required | Where to find it |
|---|---|---|
| `FileStorage:AzureBlob:AccountName` | yes | Azure portal > the storage account > Security + networking > Access keys |
| `FileStorage:AzureBlob:AccountKey` | yes, secret | On the same page: Show keys, then Key under key1 |
| `FileStorage:AzureBlob:ContainerName` | yes | Azure portal > the storage account > Data storage > Containers. It is created if it does not exist |
| `FileStorage:AzureBlob:Url` | no | Only when the address is not `https://<AccountName>.blob.core.windows.net` |
| `FileStorage:AzureBlob:RootPath` | no | |

### MinIO and others with the protocol of S3

| Setting | Required | Description |
|---|---|---|
| `FileStorage:Minio:HostAndPort` | yes | Host and port without `https://`, for example `minio.example.com:9000`. Not those of the console |
| `FileStorage:Minio:UseSSL` | no | `true` by default. `false` only for a server in the same private network |
| `FileStorage:Minio:AccessKey` | yes | The name of a user, or an access key |
| `FileStorage:Minio:SecretKey` | yes, secret | The password of the user, or the secret key |
| `FileStorage:Minio:BucketName` | yes | It is created if it does not exist |
| `FileStorage:Minio:RootPath` | no | |

### Google Cloud Storage

Give a service account the role "Storage Object Admin" on the bucket.

| Setting | Required | Description |
|---|---|---|
| `FileStorage:GoogleCloudStorage:BucketName` | yes | The bucket has to exist |
| `FileStorage:GoogleCloudStorage:ClientEmail` | no | `client_email` in the key file of the service account. Empty: the login that the computer has at Google Cloud |
| `FileStorage:GoogleCloudStorage:PrivateKey` | with `ClientEmail`, secret | `private_key` in the same file, with its `\n` |
| `FileStorage:GoogleCloudStorage:ProjectId` | no | `project_id` in the same file |
| `FileStorage:GoogleCloudStorage:RootPath` | no | |

The key file comes from Google Cloud console > IAM & Admin > Service Accounts > the account > Keys > Add key > Create new key > JSON.

### Box

You need a "Platform App" with server authentication (JWT), and an administrator of your Box has to authorize it. Box Developer Console > the app >
Configuration > Add and Manage Public Keys > Generate a Public/Private Keypair downloads a file with the values.

| Setting | Required | In that file |
|---|---|---|
| `FileStorage:Box:ClientId` | yes | `boxAppSettings.clientID` |
| `FileStorage:Box:ClientSecret` | yes, secret | `boxAppSettings.clientSecret` |
| `FileStorage:Box:EnterpriseId` | yes | `enterpriseID` |
| `FileStorage:Box:PublicKeyId` | yes | `boxAppSettings.appAuth.publicKeyID` |
| `FileStorage:Box:PrivateKey` | yes, secret | `boxAppSettings.appAuth.privateKey`, with its `\n` |
| `FileStorage:Box:Passphrase` | yes, secret | `boxAppSettings.appAuth.passphrase` |
| `FileStorage:Box:RootFolderId` | no | Not in the file. The number at the end of the address when the folder is open in Box. The service account of the app needs access to it. `0` by default, the top folder of that account, which people do not see |

### SharePoint Online

You need an app registration in the Microsoft Entra admin center with the application permission `Sites.ReadWrite.All` of Microsoft Graph, and the
consent of an administrator. This permission is for all sites of the organization, so ask before you choose this store.

| Setting | Required | Where to find it |
|---|---|---|
| `FileStorage:SharePoint:SiteUrl` | yes | The address of the site, for example `https://example.sharepoint.com/sites/letsshop` |
| `FileStorage:SharePoint:DocumentLibraryName` | yes | The name of the library as the site shows it, for example `Documents` |
| `FileStorage:SharePoint:TenantId` | yes | App registrations > the app > Overview > Directory (tenant) ID |
| `FileStorage:SharePoint:ClientId` | yes | On the same page: Application (client) ID |
| `FileStorage:SharePoint:ClientSecret` | yes, secret | Certificates & secrets > New client secret, the column "Value". It ends on the day you choose there |
| `FileStorage:SharePoint:RootPath` | no | |

## Check the pictures

1. Open `/health/ready` behind your address. It names the file store as `files`.
2. The page Administration > Status names the kind of store.
3. Add a picture to a product, and look at the product in a private window.
4. Look into the store. There are new files in it.

When a required value is missing, the start stops and names it, for example `FileStorage:AmazonS3:BucketName`. When the store refuses LetsShop, the
reason is in the log.

## What to save

Save the whole folder, or the bucket with the tools of its provider, at the same time as the [database](Databases.md#what-to-save). Without the files
the products have no pictures, and you would have to add every one again.

## Move to another store

The files do not move when you change the type.

1. Stop LetsShop.
2. Copy all files to the new place with the same folders and names. Each provider has a tool for this.
3. Change the settings and start LetsShop.
4. Look at a few products before you delete the old files.

## Mail: what it is for

| Mail | To | When |
|---|---|---|
| Your order | the buyer | the order is paid. With number, items, totals, address and delivery |
| Not paid in time | the buyer | the time to pay is over, and the goods are free again |
| On its way | the buyer | the order is shipped, and again when the tracking number is corrected |
| Money paid back | the buyer | a refund has succeeded |
| A new order | you | an order is paid. With number, total and a link |
| An order needs [attention](Payments.md#orders-that-need-attention) | you | something has happened that a person has to look at |
| Confirm your email address | the account | somebody registers, changes the address, or asks for the mail again |
| Set a new password | the account | somebody asks for it on the sign-in page |

Buyers get their mails at the address of the order, which they type or confirm in the first step of the checkout. It can be another one than that of
their account. The two mails to you go to `ShopSettings:SellerEmail`. While it is empty, nobody gets them. They name the order and never the customer.

There is no newsletter and no advertising.

![An order and its mail are saved in one step, and the mail goes out a few seconds later](diagrams/mail.png)

LetsShop hands its mails to a **mail server**, a program that delivers them. Your mail provider or your web host has one. Without one, the shop still
sells, and this is different:

| | Without mail |
|---|---|
| Buyers | hear nothing. They see the state of an order only on its page, after signing in |
| You | hear nothing about new orders. Look at the overview of the shop |
| Forgotten password | the link "Forgot your password?" is missing. Somebody with the permission "Manage users" makes a link on the page Administration > Users and passes it on |
| Email addresses | nobody can confirm one, and `RequireConfirmedEmail` cannot be `true`. The start stops |

## Set up the mail server

Ask your mail provider for the values for **SMTP**, the language in which programs hand over mails:

1. the name of the server, for example `smtp.example.com`,
2. the port, usually 587 or 465,
3. a user name and a password. Many providers want a special password for programs, often called an app password,
4. which sender address is allowed. Most servers refuse any other.

Then enter them, with the address that hears about orders, and restart LetsShop:

```
EmailSettings__SmtpHost=smtp.example.com
EmailSettings__SmtpUser=letsshop@example.com
EmailSettings__SmtpPassword=...
EmailSettings__FromEmail=letsshop@example.com
HttpSettings__PublicUrl=https://letsshop.example.com
ShopSettings__SellerEmail=orders@example.com
```

`PublicUrl` is the address of the shop itself. The links in the mails begin with it. As soon as a mail server is set, LetsShop does not start without
it, except in the environment `Development`.

| Setting | Type | Default | Description |
|---|---|---|---|
| `EmailSettings:SmtpHost` | text | empty | The mail server. Empty: no mails |
| `EmailSettings:SmtpPort` | number | `587` | `465` is for servers that are encrypted from the start |
| `EmailSettings:Encryption` | choice | `Auto` | `Auto`, `StartTls`, `Tls` or `None`, see [Encryption of the mail](#encryption-of-the-mail) |
| `EmailSettings:SmtpUser` | text | empty | The login at the server. Empty for a server that needs none |
| `EmailSettings:SmtpPassword` | text | empty | Required with `SmtpUser`. A secret |
| `EmailSettings:FromEmail` | text | empty | Required with `SmtpHost`. The address people see as the sender. Customers will answer to it, so somebody should read it |
| `EmailSettings:FromName` | text | `LetsShop` | The name next to it. Write the name of your shop |
| `ShopSettings:SellerEmail` | text | empty | Who hears about paid orders and those that need attention. Also on the page Administration > Settings |

All except the last apply after a restart.

## Check the mail

1. The page Administration > Status says whether mail is on, and how many mails wait.
2. Sign out and click "Forgot your password?". Enter your user name. The mail should be there within a minute, with a link that begins with your
   address.
3. Buy something [with a test card](Stripe.md#try-it). There should be one mail to the buyer and one to `SellerEmail`.

## What usually goes wrong with mail

| What you see | Why, and what to do |
|---|---|
| The number of waiting mails grows, and the log says that the login was refused | Wrong user or password. Many providers need an app password |
| The log says that the sender was refused | `FromEmail` has to be an address that this login may use |
| No answer from the server | The port is wrong, or a firewall is in between. Many hosting companies block port 25 |
| Mails arrive in the spam folder | The domain of the sender does not say that this server may send for it. Ask whoever looks after the domain for the entries SPF, DKIM and DMARC |
| Buyers get mails, and you get none | `ShopSettings:SellerEmail` is empty |
| An order asks for attention because of a mail | It could not be sent for 3 days. The address is often mistyped. Look at the order and reach the buyer another way |
| Orders from before have no mail | Mails are written only while a mail server is set. They do not go out later |
| The links lead nowhere | `HttpSettings:PublicUrl` is not the address that people use |

## In detail

### The steps of a picture

| Step | Rule | If it does not fit |
|---|---|---|
| 1 | The page makes the picture smaller, to at most 2560 pixels on the longer side | |
| 2 | A product has at most 8 pictures | 409 `PictureLimitReached` |
| 3 | The request has at most 10 MB | 413 `PictureTooLarge` |
| 4 | The content is JPEG, PNG or WebP with one picture, whatever the name says, and at most 8 million pixels | 400 `PictureNotAPicture`, `PictureTooManyPixels` |
| 5 | A server opens 2 pictures at the same time. 6 more wait, each for up to 10 seconds | 429 `PictureBusy` |
| 6 | It writes three WebP files, 320, 800 and 1600 pixels wide and never larger than the picture that came in, without EXIF, GPS and other hidden data | |
| 7 | The files are saved, then the row in the database | 503 `FileStoreUnavailable` |

Step 4 looks only at the beginning of the file. A small file can hold a picture that fills the memory of a server, and it is refused before it is
opened.

Uploads are written to the folder for temporary files first, so the account that runs LetsShop has to be able to write there.

### How a picture gets to the browser

`GET /api/pictures/{id}/{size}` needs no login. The answer tells the browser to keep the picture for a year. This is safe, because a stored file never
changes: a new picture has a new address. Do not rename or delete files by hand, because the database names them.

An order keeps no picture. Its page shows the one that the product has now.

### The logo

The logo is a file in the same store. An administrator changes it on the page Administration > Settings.

### When the file store is away

The shop goes on selling, without pictures, see [When something is away](Architecture.md#when-something-is-away). `/health/ready` still answers 200
and names the store as `Degraded`.

### Encryption of the mail

| Value | What it does |
|---|---|
| `Auto` | Port 465: encrypted from the start. Other ports: begins without and switches to encryption. Only when no `SmtpUser` is set does it also send to a server that offers no encryption |
| `StartTls` | Begins without encryption and switches to it before anything is sent. No mail if the server does not offer it |
| `Tls` | Encrypted from the start, usually on port 465 |
| `None` | No encryption. The login and the mails can be read on the way. Only for a server in the same private network |

### How a mail goes out

A mail about an order is saved together with the change that it reports, and it is sent again until it gets through or 3 days are over.
[Mails](Architecture.md#mails) has the times. So a mail server that is away for an hour costs nothing but the hour.

Mails have a text part and a simple HTML part. The links for contact, terms, returns and privacy are at the end when they are set. No mail holds
anything about a card.

### The links for accounts

| Link | Works for |
|---|---|
| Set a new password | 1 hour, once. All sessions of the account end |
| Confirm the address | 3 days, once |

They use `PublicUrl` and never the address from a request, which can be forged. Such a mail is the only one that does not wait in the database, because
whoever can read the database could use the link. The shop sends it at once and keeps it in memory until then. When the mail server is away, the mail is
lost, and the person asks for another one.

The link in a mail about an order opens the page of the order, and that page asks for the sign-in. So somebody who gets such a mail by mistake sees
what is in the mail, and nothing more.
