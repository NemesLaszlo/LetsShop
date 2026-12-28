# Stripe

[Stripe](https://stripe.com) takes the money of your customers and pays it to your bank account. This page connects LetsShop with it: first in test
mode, where no money moves, then for real. What happens during a payment, a refund or a dispute is on [Payments](Payments.md).

**Nobody has tried LetsShop with the real Stripe yet.** What this page says about Stripe comes from Stripe's documentation of December 28, 2026, see
[Sources](#sources). So do every step in test mode first. Stripe also moves its menus now and then. The links lead to the page itself.

- [What you need](#what-you-need)
- [The three values](#the-three-values)
- [Set up test mode](#set-up-test-mode)
- [Payment methods](#payment-methods)
- [Try it](#try-it)
- [Try it on your own computer](#try-it-on-your-own-computer)
- [Going live](#going-live)
- [Exchange a key](#exchange-a-key)
- [What usually goes wrong](#what-usually-goes-wrong)
- [In detail](#in-detail)
- [Sources](#sources)

## What you need

- **An account at Stripe.** [Create one](https://dashboard.stripe.com/register) with an email address. That is enough for test mode. For real money,
  Stripe also wants to know who you are and which bank account it pays to.
- **A second step for the sign-in,** such as a passkey. You switch it on in your [personal details](https://dashboard.stripe.com/settings/user).
  Whoever gets into this account can get at your money.
- **The right to change the settings of LetsShop** on its server, and to restart it.

The website of Stripe where you do all this is called the **Dashboard**. LetsShop never needs your password for it.

**Test mode and live mode.** Everything at Stripe exists twice: in live mode with real money, and in test mode with invented cards. Each has keys
and payments of its own, and neither sees those of the other. Stripe calls the place for tests a **sandbox**. The Dashboard shows in a banner at the
top when you are in one.

## The three values

![Which value the browser, the server and the webhook use](diagrams/stripe-keys.png)

| Value | Begins with | What it is for | Who may see it |
|---|---|---|---|
| Publishable key | `pk_test_` or `pk_live_` | The browser of the customer opens Stripe's payment form with it. | everybody |
| Secret key | `rk_` or `sk_`, then `test_` or `live_` | The server starts payments with it, asks how they went, and pays money back. | only the server |
| Signing secret of the webhook | `whsec_` | A [webhook](Payments.md#how-a-payment-goes) is a message from Stripe to the shop. The server checks with this secret that it really comes from Stripe. | only the server |

**Treat the last two like the key to your cash box.** Do not send them by email or chat, and never put them into a file that goes into a repository.
Stripe never asks you for them.

## Set up test mode

Do this in one sandbox from beginning to end. The keys of one sandbox do not fit the webhook of another.

1. **Open a sandbox.** In the Dashboard, click the name of your account, then **Switch to sandbox**. Take the one that is there or create one with a
   name such as "LetsShop".
2. **Choose the payment methods** on the page [Payment methods](https://dashboard.stripe.com/settings/payment_methods). What to leave off, and why,
   is [below](#payment-methods).
3. **Copy the publishable key** from the page [API keys](https://dashboard.stripe.com/apikeys).
4. **Create the secret key** on the same page with **Create secret key**. Choose custom permissions and give it only the four in this table.
   Everything else stays on "None". Such a key begins with `rk_`. Stripe used to call it a restricted key, and some of its pages still do.

   | Permission | Level | What the shop does with it |
   |---|---|---|
   | PaymentIntents | Write | starts, reads and cancels payments |
   | Charges | Write | pays money back and reads refunds, which have no permission of their own |
   | Disputes | Read | reads what a customer's bank objects to |
   | Events | Read | looks for messages that did not arrive |

   A key with full access, `sk_`, works too. With the smaller one, a thief can do less.
5. **Create the webhook** on the page [Webhooks](https://dashboard.stripe.com/webhooks). Stripe has to reach the shop over the internet for this. If
   it cannot, go to [Try it on your own computer](#try-it-on-your-own-computer).

   | Question | Answer |
   |---|---|
   | Whose events | **Your account** |
   | Payload format | **Snapshot**. Stripe recommends "Thin", but the shop refuses thin events |
   | API version | any. The shop reads only ids and times from an event |
   | Events | the twelve that are listed under [The webhook](Payments.md#the-webhook) |
   | Destination type | **Webhook endpoint** |
   | Endpoint URL | `https://shop.example.com/api/webhooks/stripe` with your own address |

   Then click **Reveal secret** and copy the value that begins with `whsec_`.
6. **Give LetsShop the three values,** best as environment variables or from the secret store of your platform:

   ```
   StripeSettings__SecretKey=rk_...
   StripeSettings__PublishableKey=pk_...
   StripeSettings__WebhookSecret=whsec_...
   ```

   On Kubernetes they go into a Secret, and its name into `stripe.secretName`. The file `Docker/helm/letsshop/values.yaml` has the commands. The
   chart always wants all three, also in test mode.
7. **Restart LetsShop.** It reads the keys only when it starts. If one is missing or has the wrong form, it does not start and [says
   why](#when-the-shop-does-not-start).

The page Administration > Status now shows test mode and that the webhook secret is set. Next, [try it](#try-it).

## Payment methods

LetsShop has no list of its own. It offers what is switched on in the Dashboard and fits the currency and the country. An order holds its goods for
30 minutes as shipped, and at most for 120. So the question is the same each time: is the money certain within minutes?

| Payment method | Advice | Why |
|---|---|---|
| Cards | on | The answer comes at once. |
| Apple Pay, Google Pay | on, if you like | They pay with a card, so the answer comes at once. They need [one more step](#apple-pay-and-google-pay). |
| Vouchers: Boleto, Konbini, Multibanco, OXXO | **off** | The customer gets a code and pays in a store or at a bank, often days later. As Stripe sets them, a code is good for 3 to 7 days. By then the shop has canceled the order, and it has to pay the money back. |
| Bank transfers | **off** | The customer sends the money whenever they like, and can send too much or too little. |
| Bank debits, such as ACH, SEPA or Bacs | off, unless you know them | The money is certain only after several business days, and the goods are held until then. Stripe also says that some of them favor the customer in a dispute. |
| Everything else | read Stripe's page about it first | Look for "Payment confirmation timing". |

Link, Stripe's own wallet, does not appear in the form, because the shop switches it off there.

**Look at this page again from time to time.** Stripe can switch on further payment methods after telling you.

### Apple Pay and Google Pay

Stripe has to know the address of your shop first. On the page [Payment method
domains](https://dashboard.stripe.com/settings/payment_method_domains), click **Add a new domain** and enter it, for example `shop.example.com`.
`example.com` and `www.example.com` count as other domains. Do this in the sandbox and again in live mode.

The buttons need HTTPS, and a device with a card in its wallet.

## Try it

Order something in your shop and pay with one of Stripe's test cards. Any date in the future and any three digits as CVC will do.

| Card | What happens | What the shop should do |
|---|---|---|
| `4242 4242 4242 4242` | the payment succeeds | the order is `Paid` |
| `4000 0000 0000 0002` | the bank says no | the order stays unpaid and shows the reason. Now pay it with the first card |
| `4000 0025 0000 3155` | the bank wants an approval | a window asks for it, then the order is `Paid` |

Then see whether the webhook works. Open it on the page [Webhooks](https://dashboard.stripe.com/webhooks) and choose **Event deliveries**. Every
delivery should have the status 200.

[Before you sell](Before-You-Sell.md#6-one-order-from-the-first-click-to-the-refund) goes through a whole order, up to the refund. Cards for refunds
that fail and for disputes are [below](#more-test-cards).

**Never test with a real card.** A sandbox does not take one, and in live mode the contract with Stripe forbids it, even with your own.

## Try it on your own computer

Stripe cannot reach a shop that runs only on your computer. The **Stripe CLI** helps, a small program for the command line. It gets the events from
Stripe and passes them on.

1. [Install it](https://docs.stripe.com/cli/install) and sign in with `stripe login`. Choose the sandbox of your keys. In versions newer than
   1.50.0, an administrator of the Stripe account has to allow this first, on the page [MCP and CLI
   access](https://dashboard.stripe.com/settings/mcp-and-cli-access).
2. Start passing on events, and leave the window open. If your shop has another port than 5200, change it:

   ```
   stripe listen --all-snapshot --forward-to http://localhost:5200/api/webhooks/stripe
   ```

3. It prints a signing secret that begins with `whsec_`. **It is not the one from the Dashboard.** It stays the same when you run the command again.
4. Open a second window, set the three values there and start the shop from it. This is the line for one of them, the other two go the same way:

   | Command line | |
   |---|---|
   | PowerShell | `$env:StripeSettings__WebhookSecret = "whsec_..."` |
   | Linux, macOS, Git Bash | `export StripeSettings__WebhookSecret=whsec_...` |

5. Order something and pay with a test card. The first window shows each event with the answer of the shop, `200`.

The shop ignores events that it does not need, so `--all-snapshot` does no harm. `stripe trigger` is of little use here, because it makes payments
that belong to no order.

In test mode you can also leave the webhook out. A payment is then found when the browser comes back, and otherwise [a little
later](Payments.md#the-webhook-is-late-comes-twice-or-never-comes).

## Going live

![The way from test mode to live mode](diagrams/stripe-test-to-live.png)

What you set up in a sandbox does not come along. You do it again in live mode.

1. **Verify your business** on the page [Verify your business](https://dashboard.stripe.com/account/onboarding), and enter the bank account for the
   payouts. **Choose the country with care.** Once the account is active, it cannot be changed. Stripe does not take every business, see its list of
   [restricted businesses](https://stripe.com/legal/restricted-businesses).
2. **Choose the text on the bank statement** under [Business details](https://dashboard.stripe.com/settings/business-details). Customers who do not
   recognize a payment go to their bank. Enter the short form too, 2 to 10 characters with at least one letter. For a card, Stripe puts it in front
   of the number that LetsShop sends, and the result looks like `MYSHOP* NO 1001`.
3. **Switch on mails about disputes** under [Communication preferences](https://dashboard.stripe.com/settings/communication-preferences). Everybody
   at Stripe chooses this for themselves. Whoever answers disputes needs a sign-in of their own there, not yours.
4. **Leave the sandbox** and do these again: the payment methods, the domain for Apple Pay and Google Pay, and the webhook with the same twelve
   events and the format **Snapshot**.
5. **Create the live secret key** with the same four permissions. **Stripe shows it only once,** so put it straight into your secret store. The live
   publishable key is already there.
6. **Exchange all three values at once** and restart. With one test key among live ones, the shop does not start. The same goes for live keys
   without a webhook secret.
7. **Look at Administration > Status.** It has to say live mode.
8. **Check it without paying.** Order something, go as far as the payment form, then cancel the order. The shop cancels the payment at Stripe, and
   Stripe reports that through the new webhook. Under **Event deliveries** there should be a `payment_intent.canceled` with the status 200.

What happens to the orders from test mode is under [Test and live orders](Payments.md#test-and-live-orders).

## Exchange a key

Exchange a secret key when somebody who knew it leaves, and at once when a stranger may have seen it.

**The secret key**

1. On the page [API keys](https://dashboard.stripe.com/apikeys), open the menu with the three dots next to the key and click **Rotate key**.
2. Choose how long the old one still works, up to 7 days. One day is plenty. **If somebody has stolen the key, choose "Now".** The shop then takes
   no payments until it has the new one.
3. Copy the new key, give it to LetsShop and restart every server.
4. Click "Sync" on the page of a paid order. If that works, the shop can use the new key.
5. In the menu of the old key, **View request logs** shows whether something still uses it.

**The signing secret of the webhook**

1. Open the webhook on the page [Webhooks](https://dashboard.stripe.com/webhooks) and choose **Roll secret** in its menu.
2. Keep the old one for a day, at most for 7. During this time Stripe signs with both, so no message is lost.
3. Copy the new secret, give it to LetsShop and restart every server.

**The publishable key** is no secret. It does not expire, and there is no reason to exchange it.

New keys of the **same** account change nothing for your orders. [Another Stripe account](Payments.md#test-and-live-orders) does.

## What usually goes wrong

### When the shop does not start

It writes "The application cannot start:" and one of these sentences. None of them shows a key.

| Sentence | What to do |
|---|---|
| `StripeSettings:SecretKey has to begin with sk_test_ or sk_live_ or rk_test_ or rk_live_ and must not contain spaces or line breaks.` | Often there is a line break at the end, from a file, or two values are mixed up. The keys of an organization, `sk_org_`, do not work. The other two values have a sentence like this too. |
| `StripeSettings:SecretKey is a live key, but StripeSettings:PublishableKey is a test key. Both have to be of the same mode.` | Take both from live mode or both from the same sandbox. |
| `StripeSettings:SecretKey is set, but StripeSettings:PublishableKey is empty.` | Add the missing one. The sentence also exists the other way round. |
| `StripeSettings:SecretKey is a live key, but StripeSettings:WebhookSecret is empty.` | Create the webhook in live mode and add its secret. |
| `StripeSettings:WebhookSecret is set, but StripeSettings:SecretKey and StripeSettings:PublishableKey are empty.` | Add the keys, or remove the secret. |
| `ShopSettings:DemoPayment is true, but the environment is "Production", and it is only for Development and Demo.` | Set `ShopSettings:DemoPayment` to `false`. |

### When customers cannot pay

| What you see | Why, and what to do |
|---|---|
| "Payments are not set up yet" | The shop has no keys. Compare the names of the settings, with two underscores, and restart. |
| "The payment service does not answer. Nothing was charged. Try again in a few minutes." | The server cannot reach Stripe. See whether a firewall blocks `https://api.stripe.com`, and whether Stripe reports a problem. |
| "The total is too small to be paid by card." | See [Smallest amounts](#smallest-amounts). |
| "This order was placed with other payment settings, so its payment cannot be changed." | The order is from test mode and the shop is live now, or the other way round. |
| There is no payment form, or it shows an error | The two keys may be from different accounts or sandboxes. The shop does not notice that at the start. Also try it without an ad blocker, and look whether somebody changed the header `Content-Security-Policy`. |
| A payment method is missing | It is switched off in this mode, or it does not fit the currency. For Apple Pay and Google Pay, see [above](#apple-pay-and-google-pay). |

If payments work and refunds do not, the key may lack a permission. In the Dashboard, open **View request logs** in the menu of the key and look for
a request with the status 403. Add what is missing with **Edit key**.

### When the webhook fails

**Event deliveries** in the Dashboard shows how the shop answered. Orders still become paid, only
[later](Payments.md#the-webhook-is-late-comes-twice-or-never-comes).

| Status | Why, and what to do |
|---|---|
| 400 | The secret is not the one of this webhook. The one of the Stripe CLI looks the same. |
| 400, and the secret is right | The format is "Thin", so create the webhook again with "Snapshot". Or the clock of the server is more than 5 minutes off. Or a proxy changes the request on its way. |
| 404 | The webhook secret or the keys are not set, or the address has a typing error. |
| 301, 302 or another 3xx | Stripe does not follow a redirect. Enter the final address, with `https`, and with or without `www`. |
| 401 or 403 | Something in front of the shop asks for a sign-in. Let `/api/webhooks/stripe` through. |
| 500 | The shop could not handle the event. The reason is on the page Administration > API errors. |
| Unable to connect, TLS error | The internet does not reach the shop, or its certificate is not valid. |

After the repair, you can send an event again with **Resend**. You do not have to, because the shop finds what it missed.

## In detail

### Settings

| Setting | Type | Default | Description |
|---|---|---|---|
| `StripeSettings:SecretKey` | text | empty | `sk_` or `rk_`. A secret |
| `StripeSettings:PublishableKey` | text | empty | `pk_`, of the same mode |
| `StripeSettings:WebhookSecret` | text | empty | `whsec_`. Required with live keys. A secret |
| `StripeSettings:ApiUrl` | address | empty | For automatic tests only, a program that plays Stripe. Refused with a live key |
| `ShopSettings:DemoPayment` | true or false | `false` | [Simulated payments](Payments.md#the-demo-payment). Ignored when there are keys |

They count after a restart. None of them is on the page Administration > Settings, and the page Status shows no part of a key.

| Secret key and publishable key | Webhook secret | `DemoPayment` | Mode |
|---|---|---|---|
| empty | empty | `false` | `NotConfigured` |
| empty | empty | `true` | `Demo`, only in the environments Development and Demo |
| test | empty or set | any | `Stripe`, test. Without the secret, the log has a warning |
| live | set | any | `Stripe`, live |

What each mode does is under [Modes](Payments.md#modes). In the environment Production, `DemoPayment` stops the start even when there are keys.

### Permissions of the secret key

Stripe's reference has these names. You can type them into the search field when you create or edit the key.

| Permission | Requests of the shop |
|---|---|
| `payment_intent_write` | create, read and cancel a PaymentIntent |
| `charge_write` | create, read and list refunds |
| `dispute_read` | read a dispute |
| `event_read` | list events. The key also has to read what an event is about, which the other three allow |

"Write" includes "Read". The reference puts refunds under charges, but does not list the request that creates one. So pay an order back in test mode
before you rely on this key.

If your server has a fixed IP address, you can also bind the live key to it with an [access
policy](https://dashboard.stripe.com/api-access-policies). A thief can then not use it from elsewhere.

### Sandboxes

An account can have five. Some accounts also have an older one that Stripe calls the test mode sandbox. **It shares some settings with live mode,**
so a change there can change the real shop. Take another one.

Stripe sends no mails to customers from a sandbox. LetsShop does send its own, so use your own address in test orders.

### More test cards

| Card | What happens |
|---|---|
| `4000 0000 0000 7726` | a refund is `Pending` first and succeeds later |
| `4000 0000 0000 5126` | a refund succeeds and fails some minutes later. The order then [needs attention](Payments.md#orders-that-need-attention) |
| `4061 2199 4639 3810` | shortly after the payment, the customer's bank opens a dispute |
| `4000 0000 0000 1976` | the bank only asks, which is an inquiry |

To end a dispute, answer it in the Dashboard. At the last step of the form, **Select test outcome** lets you choose whether you win or lose.

### Smallest amounts

Stripe refuses payments below these amounts. If your bank account has another currency than the shop, the smallest amount of that currency counts,
converted.

| Currency | Smallest | Currency | Smallest | Currency | Smallest |
|---|---|---|---|---|---|
| `usd` | 0.50 | `aud` | 0.50 | `pln` | 2.00 |
| `eur` | 0.50 | `nzd` | 0.50 | `czk` | 15.00 |
| `gbp` | 0.30 | `sek` | 3.00 | `huf` | 175.00 |
| `chf` | 0.50 | `nok` | 3.00 | `ron` | 2.00 |
| `cad` | 0.50 | `dkk` | 2.50 | `jpy` | 50 |

### How long a voucher is good

As Stripe sets them: Boleto 3 days, Konbini 3 days, OXXO 5 days, Multibanco 7 days. The shop does not change these times.

## Sources

All read on December 28, 2026.

- Account: [set up your account](https://docs.stripe.com/get-started/account/set-up), [account
  checklist](https://docs.stripe.com/get-started/account/checklist), [statement
  descriptors](https://docs.stripe.com/get-started/account/statement-descriptors)
- Test mode: [manage sandboxes](https://docs.stripe.com/sandboxes/dashboard/manage), [how sandboxes
  differ](https://docs.stripe.com/testing-use-cases), [test cards](https://docs.stripe.com/testing)
- Keys: [API keys](https://docs.stripe.com/keys), [restricted keys](https://docs.stripe.com/keys/restricted-api-keys), [permissions
  reference](https://docs.stripe.com/keys/permissions-reference)
- Webhook: [create a webhook](https://docs.stripe.com/webhooks), [manage webhooks](https://docs.stripe.com/events/manage-webhook-endpoints), [how
  events work](https://docs.stripe.com/events/how-events-work)
- Stripe CLI: [login](https://docs.stripe.com/cli/login), [listen](https://docs.stripe.com/cli/listen)
- Payment methods: [overview](https://docs.stripe.com/payments/payment-methods/overview), [choose them in the
  Dashboard](https://docs.stripe.com/payments/payment-methods/integration-options),
  [domains](https://docs.stripe.com/payments/payment-methods/pmd-registration), [Apple Pay and Google Pay on a
  device](https://docs.stripe.com/testing/wallets), [bank debits](https://docs.stripe.com/payments/bank-debits), [bank
  transfers](https://docs.stripe.com/payments/bank-transfers), [Boleto](https://docs.stripe.com/payments/boleto),
  [Konbini](https://docs.stripe.com/payments/konbini), [Multibanco](https://docs.stripe.com/payments/multibanco),
  [OXXO](https://docs.stripe.com/payments/oxxo)
- Amounts and going live: [currencies](https://docs.stripe.com/currencies), [go-live
  checklist](https://docs.stripe.com/get-started/checklist/go-live)
