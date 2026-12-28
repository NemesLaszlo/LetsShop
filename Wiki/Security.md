# Security

A shop is open to people whom nobody knows, and it handles money. This page is for the person who runs LetsShop: what they have to do themselves, how
the shop is protected, and what it keeps about its customers. How a payment works is on [Payments](Payments.md).

- [What you have to do](#what-you-have-to-do)
- [What LetsShop does by itself](#what-letsshop-does-by-itself)
- [What a request has to pass](#what-a-request-has-to-pass)
- [Cards and money](#cards-and-money)
- [What the shop keeps about a customer](#what-the-shop-keeps-about-a-customer)
- [Secrets](#secrets)
- [What is written down](#what-is-written-down)
- [Check it](#check-it)
- [In detail](#in-detail)
- [Sources](#sources)

## What you have to do

1. **Create the first administrator before others can reach the shop.** The first visitor of the sign-in page can do it, whoever it is.
2. **Use HTTPS** as soon as anybody but you uses the shop. Without it, everybody on the way can read passwords and addresses. Usually a proxy does
   this, a web server in front of the shop.
3. **Name the proxy** in `HttpSettings:TrustedProxies`, and the address in `HttpSettings:PublicUrl`. On Kubernetes, the chart
   [has values for both](Kubernetes.md#open-it-for-others).
4. **Protect your account at Stripe.** Whoever can sign in there can move money, and LetsShop cannot prevent it. Use [a second
   step](Stripe.md#what-you-need) at the sign-in.
5. **Give few people a permission**, and only what they need. "Manage orders" can pay money back, see [Permissions](Permissions.md#common-setups).
6. **Keep passwords and keys out of files** that others can read, see [Secrets](#secrets).
7. **Keep the database and the file store closed.** Whoever can open the database can read the name and address of every buyer.
8. **Look at orders that need [attention](Payments.md#orders-that-need-attention).** They are the ones where something about the money is not as
   usual.
9. **Tell your customers** in a privacy text what you keep, and link it on the page Administration > Settings.
   [The table below](#what-the-shop-keeps-about-a-customer) is a start.
10. **Install updates**, of LetsShop and of what it runs on, and [make backups](Databases.md#what-to-save).

## What LetsShop does by itself

| Against | Protection |
|---|---|
| Changed prices | the browser sends products and quantities, and the shop calculates every amount itself |
| Orders that only look paid | the shop asks Stripe. Neither the browser nor a message can say that something is paid |
| Paying back twice, or too much | the database refuses it, also when two people click at the same moment |
| Stolen cards that somebody tries out | after ten failed tries the order is closed. Stripe has [checks of its own](https://docs.stripe.com/disputes/prevention/card-testing) |
| Somebody who empties the shelf without paying | one unpaid order for each customer, at most 10 new ones a minute, and the goods come back when the time is over |
| Customers who look for the orders of others | an order or address of somebody else gets the answer 404, as if it did not exist |
| Guessing passwords | limits for each name and each address, on all servers together, see [Sign-in](Sign-In.md#the-limits-for-wrong-passwords) |
| Finding out who is a customer | a wrong name and a wrong password get the same answer, and so does "Forgot your password?" for an address that is unknown. Only the registration says when a user name is taken |
| A stolen database | passwords, sessions and the baskets of visitors are stored as hashes, so nobody can sign in with them. Orders can be read |
| Other websites that use your open session | a change must come from a page of LetsShop itself |
| Scripts in names, addresses or notes | texts are shown as text, and the browser runs only scripts that come from LetsShop and from Stripe |
| Bad files | only pictures are accepted, and each one is painted anew, see [Files and mail](Files-and-Mail.md#the-steps-of-a-picture) |

## What a request has to pass

![A request passes six checks, one after the other, and each stops somebody else](diagrams/request-protection.png)

One lock is never enough, so there are several, and each stops something else. The pages hide what somebody cannot use, but that is only a
convenience. The server checks again at every request.

The last check is the one that matters most in a shop. A signed-in customer passes all the others, and can still send a price of 1.00. LetsShop looks
up prices, stock and payments itself, and when the result is another one, it changes nothing and says so. How permissions work is on
[Permissions](Permissions.md#how-a-request-is-checked).

## Cards and money

**The shop never sees a card.** The payment form is a part of the page that belongs to Stripe, and the card number goes from the browser straight to
Stripe. So there is no card in the database, in a log or in a backup, and nobody can steal one from your server.

What a thief could do instead is change the page, so that it shows a false form. That is why the browser gets a list of the places from which scripts
and forms may come, see [Headers](#headers), and why HTTPS and updates count in a shop that stores no cards.

You still have duties towards the card companies, called PCI DSS. They are smaller when Stripe takes the card. Stripe tells you in its Dashboard what
you have to confirm.

What Stripe gets from the shop and from the browser is on [Payments](Payments.md#what-stripe-gets-and-what-the-shop-keeps). Who may do what with money
is on [Permissions](Permissions.md#who-can-do-what).

## What the shop keeps about a customer

| What | Why | How long |
|---|---|---|
| Account: user name, name, email address, hash of the password | to sign in | until the account is deleted |
| Saved addresses, at most ten | the next order is faster | until the person removes them or deletes the account |
| Basket | to go on later, on another device too | 30 days after the last use |
| Orders: name, email and shipping address, goods, amounts, history, the id of the payment | to deliver, to pay back, to answer a bank, and for your bookkeeping | for good, also without the account |
| Mails about orders | to send them | the text until the mail is sent, the address and the subject 30 days longer |
| Mails with a link for the account | they are not stored | |
| Where somebody is signed in: browser, system and times | the person can end a session | until the session ends |
| Card | | never |

A visitor without an account leaves only a basket, which belongs to a random cookie and to no name.

### When an account is deleted

People can delete their own account, and somebody with the permission "Manage users" can do it too. The account, the saved addresses and the basket
go. **The orders stay,** with name and address. The page says so before the person confirms.

This is on purpose. A parcel may still be on its way, a bank can ask about a payment months later, and in most countries a seller has to keep the
papers of a sale for years. How long, and which of them, is a question for your tax adviser.

LetsShop deletes no orders, neither by itself nor with a button. When your time to keep them is over, somebody has to do it in the database. If a
customer asks what you have about them, "Download my data" on the account page gives it to them.
[Orders and stock](Orders-and-Stock.md#deleting-an-account) has the details.

### Who can read it

- Everybody with the permission "See orders" sees the orders of all customers with their names and addresses.
- Everybody with "See users" sees all accounts with user name and email address.
- Whoever can open the database, a backup or the mailbox of the sender sees what is in there.
- Stripe sees the payment. Microsoft or Google see that somebody signs in, and not what they buy.

The shop loads no pictures, fonts or scripts from other sites, except those of Stripe on a page with the payment form. It has no ads and does not
count visitors.

## Secrets

These settings are secret. `appsettings.json` ships without any of them:

| Setting | |
|---|---|
| `StripeSettings:SecretKey`, `StripeSettings:WebhookSecret` | with them somebody can act as your shop, see [Exchange a key](Stripe.md#exchange-a-key). `PublishableKey` is no secret, every browser gets it |
| `ConnectionStrings:InternalDb` | the password of the database is in it |
| `CacheSettings:RedisCacheSettings:Configuration` | the password of Redis is in it |
| `LoginSettings:OAuthSettings:Microsoft:AppSecret`, `LoginSettings:OAuthSettings:Google:AppSecret` | the password of LetsShop at the provider |
| `LoginSettings:KeyCertificate:Password` | the file with the certificate |
| `EmailSettings:SmtpPassword` | the mail server |
| `FileStorage`, the values marked "secret" on [Files and mail](Files-and-Mail.md#a-store-in-the-cloud) | the file store |

Give them as environment variables or through the secret store of your platform. Whoever can read `appsettings.json` can read what is in it. The
page Administration > Settings does not show them and cannot change them.

If one of them has become known, make a new one where it comes from, put it into the settings, restart LetsShop, and delete the old one.

## What is written down

They help to find out what happened. Each has a permission of its own:

| | What it tells | Kept |
|---|---|---|
| History of an order | what happened to this order, by the customer, the team, the shop and Stripe | as long as the order |
| Audit | who changed what in the shop: products, prices, stock, delivery, orders, refunds, permissions, settings | 365 days |
| API errors | requests that failed, with the account and the path | 90 days |
| Log files | what the program says about itself | 31 files, one for each day. On Kubernetes 5 |

An entry in the audit names an order by its number. It never holds the name or address of a buyer, the text of a note or an id of Stripe. No entry
holds a key, a password or anything about a card. An entry and the change it describes are saved together, or neither of them is.

What a customer does is not in the audit. Ordinary sign-ins are not there either. When somebody reaches the limit for wrong passwords, there is at
most one entry a day for this account.

## Check it

1. Copy the address of one of your orders and open it in a private window. The shop must ask for a sign-in. Then sign in with a second account that
   has no permission. It must say that there is no such order.
2. Open `/admin` with this second account. It must say that you may not open this.
3. Let [Mozilla Observatory](https://developer.mozilla.org/en-US/observatory) or [securityheaders.com](https://securityheaders.com) look at your
   address, if it can be reached from the internet. They show whether the headers below arrive, or whether a proxy removes them.
4. Pay a test order [with a test card](Stripe.md#try-it) after every change of the headers. A wrong one stops the payment form.
5. Enter a wrong password for your account five times. The right one is then refused too, for up to 15 minutes.

## In detail

### Headers

Each answer tells the browser what the pages may do. All of these are on as shipped. The settings begin with `SecurityHeaders:`.

| Header | As shipped | Setting |
|---|---|---|
| `Strict-Transport-Security` | the browser uses only HTTPS for a year. Sent over HTTPS only | `StrictTransportSecurity:Enabled`, `:MaxAge` (`365.00:00:00`), `:IncludeSubdomains` (`false`), `:Preload` (`false`) |
| `Content-Security-Policy` | scripts and connections from LetsShop and Stripe only | `ContentSecurityPolicy:Enabled`, `:Value` |
| `X-Frame-Options` | no other page may show the shop in a frame | `Frame:Enabled`, `:Value` (`Deny`) |
| `X-Content-Type-Options` | the browser does not guess what a file is | `ContentType:Enabled` |
| `Referrer-Policy` | other websites learn only the address of the shop, and not of the page | `ReferrerPolicy:Enabled`, `:Value` (`strict-origin-when-cross-origin`) |
| `Permissions-Policy` | no camera, no microphone, no location. Payments are allowed, for Apple Pay and Google Pay | `PermissionsPolicy:Enabled`, `:Value` |

What the `Content-Security-Policy` allows as shipped, apart from LetsShop itself:

| Part | Allowed | Why |
|---|---|---|
| `script-src` | `https://js.stripe.com`, `https://*.js.stripe.com` | the script of the payment form |
| `frame-src` | the same, and `https://hooks.stripe.com` | the form itself, and banks that ask the buyer to approve a payment |
| `connect-src` | `https://api.stripe.com` | the form talks to Stripe |
| `img-src` | `https://*.stripe.com`, `data:`, `blob:` | pictures of the form, and those that you are about to upload |
| `style-src` | `'unsafe-inline'` | the components of the pages set some styles of their own. Scripts written into a page are not allowed |
| `frame-ancestors` | `'none'` | no other page can put a false layer over the shop |

**Nobody can pay when an address of Stripe is missing here.** After a payment, the address of the page can hold a secret of this payment for a moment.
So do not set `ReferrerPolicy:Value` to `unsafe-url` or `no-referrer-when-downgrade`, which give the full address to other sites.

A browser that has seen `Strict-Transport-Security` does not use HTTP for this address again before the year is over. Switch it off first if the same
name also has to work without HTTPS.

### Requests from other websites

Another website can make your browser call the shop, and there are cases in which the browser sends the cookies along. So LetsShop looks at where a
request comes from. A change must come from its own address (`Sec-Fetch-Site: same-origin`), from `HttpSettings:PublicUrl`, or from a site that you
have named in `HttpSettings:Cors:AllowOrigins`. Everything else is answered with 403. This also counts for the basket of a visitor without an account.

The webhook of Stripe is the one exception. It comes from another place by nature, and its signature is checked instead.

As shipped, no other site is named. LetsShop's own pages need nothing there. A site that you name can use the session of a customer only when
`HttpSettings:Cors:AllowCredentials` is `true` as well, and the value `*` never counts for a change.

### Cookies

| Cookie | For | Lasts |
|---|---|---|
| the session | the sign-in, see [Sessions](Sign-In.md#sessions) | as long as the session |
| `__Host-letsshop-basket`, without HTTPS `letsshop-basket` | the basket of a visitor without an account | 30 days after the last use |

Both hold a random secret. Scripts cannot read them, and with HTTPS they are never sent without. The shop needs both to work and has no others.

### Passwords

LetsShop asks for at least 10 characters and has no rules about digits or signs, because length helps more. Passwords are stored with PBKDF2
(HMAC-SHA512, 220,000 rounds), each with a random addition. For a name that does not exist, the check takes as long as for one that does.

### Limits for requests

| What | At most |
|---|---|
| new orders | 10 a minute for each account |
| starting or refreshing a payment | 30 a minute for each account |
| changes of a basket | 120 a minute for each address |

Each server counts for itself. Above it, the answer is 429 and says when to try again.

### What can be reached without signing in

| Address | Why |
|---|---|
| the pages of the shop and their files | they are the same for everybody and hold no data |
| products, brands, types, delivery methods and pictures | the shop window |
| `/api/basket` and below | a visitor fills a basket first and signs in later |
| `/api/webhooks/stripe` | Stripe has no account here. Its signature is checked |
| `GET /api/app` | name, currency, countries, links, and the publishable key |
| the part of `/api/account` for signing in, registering and new passwords, and the logo | people need it before they are signed in |
| `/health/live`, `/health/ready` | for the proxy and the platform. They say what does not answer, and not why |

`/openapi` and `/swagger` are there only when `Swagger:Enabled` is `true`. As shipped, that is only on the computer of a developer. The simulated
payment and the invented products are possible only in the environments `Development` and `Demo`, which is the demo with Docker: anywhere else, the
shop does not start with `ShopSettings:DemoPayment` or `DemoData:Enabled` on `true`.

### The server

LetsShop needs no rights of an administrator on the computer. Its account has to write into the data folder and into the folder for temporary files,
and nowhere else. The chart for [Kubernetes](Kubernetes.md) sets it up that way.

## Sources

- [Content-Security-Policy](https://developer.mozilla.org/docs/Web/HTTP/Reference/Headers/Content-Security-Policy), at MDN
- [What Stripe needs in it](https://docs.stripe.com/security/guide), with the duties for cards
- [HSTS preload list](https://hstspreload.org), to read before you set `Preload` to `true`
- [Storing passwords](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html), at OWASP, with the number of rounds
