# Payments

LetsShop takes payments through [Stripe](https://stripe.com), a company that moves money from the customer's card or wallet to the seller. This page
explains how a payment goes, what happens when something fails on the way, and what the team does about refunds, disputes and orders that need
attention. "The team" is everybody with the permission "Manage orders", see [Permissions](Permissions.md).

To connect the shop with a Stripe account, read [Stripe](Stripe.md). Orders, stock and shipping are on [Orders and stock](Orders-and-Stock.md).

- [How a payment goes](#how-a-payment-goes)
- [Why the shop never trusts the browser](#why-the-shop-never-trusts-the-browser)
- [When something goes wrong](#when-something-goes-wrong)
- [Refunds](#refunds)
- [Disputes](#disputes)
- [Orders that need attention](#orders-that-need-attention)
- [The demo payment](#the-demo-payment)
- [In detail](#in-detail)

## How a payment goes

![A payment from the button to the paid order](diagrams/payment-sequence.png)

1. **The order comes first.** The customer clicks "Place order and pay". The shop saves the order as unpaid, gives it a number and holds its goods.
   From now on the amount of this order never changes.
2. **The shop starts a payment.** It tells Stripe the amount, the currency and the order. Stripe answers with a secret that is good for this one
   payment only.
3. **The customer pays.** The payment form on the page belongs to Stripe. The card number goes from the browser straight to Stripe, and the shop
   never sees it. Stripe asks the customer's bank for an authorization, which means that the bank agrees to pay this amount. Some banks first want
   the customer to approve the payment, for example in the bank's app.
4. **The shop hears that something happened.** The browser says "please look", and Stripe sends a webhook. A webhook is a message from one server to
   another: Stripe calls an address of the shop whenever a payment, a refund or a dispute changes.
5. **The shop asks Stripe.** Neither message counts as proof. The shop asks Stripe for the state of the payment. When Stripe says that it succeeded,
   with exactly the amount and the currency of the order, the order becomes paid.

The buyer then gets a mail with the order, and the seller a mail that there is something to ship.

The bank's yes and the payment are one step here. The shop never reserves money on a card to collect it later.

## Why the shop never trusts the browser

Everything a browser sends can be changed by the person who sits in front of it. If the page could tell the shop "this is paid" or "this costs
1.00", somebody would do exactly that. So the browser has no way to say either:

- It sends products and quantities. The shop looks up the prices in its own database and calculates the total.
- It sends the total it has shown, and the shop only compares. When a price has changed since the page was loaded, the customer sees the new total
  and decides again.
- "Please look" is all it can say about a payment. The answer always comes from Stripe.

A webhook is treated the same way. Stripe signs each one, and the shop refuses a message whose signature is wrong. A real one still only means "look
now". Messages can be late, come twice or arrive in the wrong order, so the shop does what Stripe says at the moment it asks, not what the message
says.

## When something goes wrong

![Four hints lead to one question, and the answer decides](diagrams/payment-signals.png)

Four different things make the shop look, and any one of them is enough. All of them ask the same question and do the same with the answer, so it
does no harm when two or three happen for one payment.

### The customer closes the browser

After paying, the browser is no longer needed. The webhook tells the shop, and the order becomes paid. The customer finds the mail, and the order in
the list of orders.

Before paying, nothing is lost either. The order waits under "Orders" with its payment form until its time is over.

### The webhook is late, comes twice or never comes

| What happens | What the shop does |
|---|---|
| Late | The browser that comes back has usually made the shop look already. The late webhook then changes nothing. |
| Twice | The shop knows the id of each message and answers the second one with "done already". |
| The shop was away | Stripe sends a webhook again for up to 3 days. |
| Never | Every 15 minutes the shop reads Stripe's own list of events and handles what it missed. It also asks about each unpaid order when its time is over. |

So a paid order is found without any webhook. It only takes longer.

### The card is declined

The order stays unpaid and shows the reason that Stripe gives. The customer can try again or take another card, as long as the time of the order is
not over. After ten failed tries the shop cancels the order and gives the goods back to the stock. People who test stolen cards try many of them,
and this stops them.

### The bank needs days

Some ways to pay, such as a bank debit, take days until the money is certain. The order then waits, keeps its goods, and is not canceled by the
shop. If the bank says no in the end, the customer can pay the order again for a short time, or it runs out.

### The time is over at the moment the customer pays

The shop first cancels the payment at Stripe and only then its own order. Stripe lets one of the two win, the payment or the cancellation, and the
order follows. If the customer was faster, the order is paid.

### A payment arrives after the order was canceled

This is rare, but it can happen, for example with a voucher that somebody pays a day later. The goods may be sold to somebody else by then, so the
shop does not bring the order back to life. It pays the whole amount back and marks the order for the team. The customer gets a mail when
the refund has succeeded. To avoid such cases, leave [vouchers and bank transfers](Stripe.md#payment-methods) switched off in the Stripe
Dashboard.

### The amount is not that of the order

Stripe always gets the amount and the currency from the order, so this should not happen. If Stripe still reports another amount, the shop does not
treat the order as paid, and the order asks for attention once. It can be canceled like any unpaid order, and at the latest it is when its time is
over. Its goods then come back. The buyer gets no mail that the order was not paid in time, because they did pay.

The shop never sends this money back by itself, because it cannot know what went wrong. Somebody with access to the Stripe Dashboard looks at the
payment and pays it back there.

### Stripe does not answer

Nobody can pay while Stripe is away, and refunds wait. The shop cancels no order that already has a payment at Stripe, because the customer may have
paid. When Stripe is back, the shop goes on by itself.

## Refunds

A refund pays money back to the card or account that it came from. The team can pay back an order in full or in part, also in several steps,
on the page of the order. It takes an amount and a reason. The reason stays inside the shop, and the customer does not see it.

![Where refunds come from and how they end](diagrams/refund.png)

The amount is counted on the order before anything is sent to Stripe. This is why two people who refund the same order at the same moment
can never pay back more than the customer has paid: the second one is refused when there is not enough left. The request to Stripe carries a key of
its own, so it pays back once even when the shop has to send it again. How that works is under [Idempotency keys](#idempotency-keys).

| State of a refund | What it means |
|---|---|
| `Pending` | On its way. The shop asks Stripe about it every minute. |
| `Succeeded` | Stripe has paid it back. The buyer gets a mail. The bank can take 5 to 10 business days to show the money. |
| `Failed` | The bank did not take it, for example because the account is closed. The amount no longer counts as paid back, and the order needs attention. |

What else to know:

- An order whose money is all paid back becomes `Refunded` and can no longer be shipped. After a part refund it keeps its state.
- A refund does not change the stock. When the goods come back, add them with the stock step on the page of the product.
- **Refunds in the Stripe Dashboard,** the website where you manage your Stripe account, count too. The shop hears about them and adds them to the
  order. The buyer gets the same mail. If you can choose, refund in the shop. The order then shows who did it and why.
- An unpaid order has nothing to refund. Cancel it instead.

## Disputes

In a dispute, also called a chargeback, the customer goes to their bank and says that the payment was wrong: the goods never came, or somebody else
used the card. The bank takes the money back from the seller and asks for an explanation. Sometimes it sends an inquiry first. That is only a
question, and no money has moved yet.

![What a dispute means at the bank, in the shop and for you](diagrams/dispute.png)

You answer in the Stripe Dashboard, not in the shop. The first time the shop hears of an open dispute or inquiry, the order asks for attention. The
text names the last day for an answer, and the order has a link to the payment. When an inquiry becomes a dispute, the order asks again, with the
last day that holds now. **When nobody answers in time, the dispute is usually lost.**

While a dispute or an inquiry is open, Stripe says whether the payment can still be refunded. If not, the shop refuses a refund too. Otherwise the
customer could get the money twice, from the bank and from you. During an inquiry a refund is often still possible, and paying back in full can
settle it.

- **Lost:** the shop counts the amount as lost. When nothing is left of the total, the order becomes `Refunded`, although you paid nothing back
  yourself.
- **Won:** you keep the money. If the dispute had been lost before, the amount counts again, an order that had become `Refunded` returns to the
  state it had, and it asks for attention, because you may still have to ship it.
- **Prevented:** Stripe can settle a dispute before it becomes a formal one, by paying the customer back. There is nothing to answer, but the order
  asks for attention once, so that you look at the refund in the Dashboard. When Stripe reports that refund to the shop, it counts like any refund
  from the Dashboard. When Stripe reports none, the shop still shows the money as there, although it is gone.

Sometimes the shop hears of a dispute only when it is already over. If it was won, or if it was an inquiry that is closed, the shop only adds a line
to the history of the order. If it was lost, the order asks for attention, without a last day.

## Orders that need attention

Most things settle themselves. When a person has to look, the shop writes a short text on the order. The overview counts these orders, the list of
orders can show only them, and the seller gets a mail when an address for it is set. The page of the order shows every text that is still open, and
the list shows the newest. When you are done, clear them and write a note about what you did. Clearing closes all open texts of the order together.
The note stays in the history of the order.

A text that you cleared does not come back, not even after "Sync". Only something new on the order writes a new text and a new mail. So clear the
texts when everything they name is settled, not when you have read them.

| It is about | What happened | What to do |
|---|---|---|
| A refund failed | The bank sent the money back, or Stripe refused the refund. The money is with you again. An order that was `Refunded` is back in the state it had. | Ask the customer how they want to get it. Then try a new refund, or pay them another way, and write a note. For a canceled order, make the new refund in the Stripe Dashboard. |
| A late payment was paid back | The customer paid after the order was canceled. The shop has started the refund. | Usually nothing. Check that the refund has succeeded. The customer may ask why there is no order. |
| A payment has a wrong amount | Stripe received another amount or currency than the order has. The shop does not treat the order as paid. This should not happen. | Do not ship. The text names what Stripe received. Pay it back in the Stripe Dashboard, because the shop never does that itself, and talk to the customer. Cancel the order, or let its time run out, and its goods come back. The buyer gets no mail about any of this from the shop. This refund does not show on the order, so write a note. Clear the text only when the refund has succeeded. |
| Stripe does not know the payment | The shop now has the keys of another Stripe account than the one that started the payment. The order is canceled and its goods are back in stock. | Check the keys. Look for the payment in the old account. If the customer has paid there, pay it back there. |
| A refund from the Dashboard does not fit | Somebody refunded in the Dashboard, and with it more would have gone back than the order has left. The shop did not count it. | Compare the refunds and disputes in the Dashboard with those on the order. "Sync" reads them again and counts the refund if it fits now. |
| A dispute was opened, or is already lost | See [Disputes](#disputes). | Answer in the Stripe Dashboard before the day in the text. Without a day it is too late for an answer. |
| A dispute was prevented | Stripe has settled it by paying the customer back. | Look at the refund in the Stripe Dashboard and compare it with the refunds on the order. If it is missing on the order, the shop still counts that money as there. Do not pay it back a second time, do not ship goods that are no longer paid, and write a note. |
| A lost dispute was won | The amount counts as yours again. An order that was `Refunded` is back in the state it had. | Check whether the goods still have to be shipped. |
| A mail to the buyer could not be sent | The shop tried for 3 days and gave up. The text names the subject of the mail. | Check the mail server and the email address on the order. Tell the buyer yourself what the mail would have said. |

"Sync" on the page of an order asks Stripe for the payment, the refunds and the disputes and brings the order up to date. It is always safe to
click.

## The demo payment

To try the shop without a Stripe account, there is a simulated payment. The payment step then has two buttons, "Pay (demo)" and "Decline (demo)". No
money moves, and every page and every mail says so.

It works only in development and in the Docker demo. A shop that is installed for real refuses to start with it. When Stripe keys are set, Stripe is
used and the demo payment is ignored, and an order that Stripe knows can never be marked as paid this way. "Decline" counts as a failed try, so the
tenth one closes the order. Refunds of demo orders succeed at once, and there are no disputes.

Without keys and without the demo payment, the shop still runs. Catalog, basket and accounts work, and the checkout says that payments are not set
up.

## In detail

The names in this part are those of the API, the database and the Stripe documentation.

### Modes

The page Administration > Status shows which mode the shop is in.

| Mode | When | Checkout |
|---|---|---|
| `NotConfigured` | no Stripe keys, demo payment off | `POST /api/orders` answers 409 `PaymentsNotConfigured` and saves nothing; the webhook answers 404 |
| `Demo` | no Stripe keys, demo payment on | `POST /api/orders/{id}/demo-payment` with `Succeed` or `Decline`; in every other mode it answers 404 |
| `Stripe`, test | test keys | the real form with Stripe's test cards; no money moves; without a webhook secret the webhook answers 404 |
| `Stripe`, live | live keys and the webhook secret | real money |

Which settings lead to which mode, and which combinations stop the start, is on [Stripe](Stripe.md).

### What Stripe gets and what the shop keeps

Stripe calls a payment a PaymentIntent. The shop creates one for each order:

| Field | Value |
|---|---|
| `amount`, `currency` | the total of the order in the smallest unit, so 129.00 USD is `12900` |
| `automatic_payment_methods.enabled` | `true`; you choose the ways to pay in the Stripe Dashboard |
| `description` | `Order <number>` |
| `metadata` | `orderId`, `orderNumber` |
| `shipping` | name and address |
| `statement_descriptor_suffix` | `NO <number>`, the end of the text on the bank statement |

The server does not send the list of products or the email address.

The browser sends Stripe more, because the payment form belongs to Stripe:

- the card or whatever the customer pays with,
- the billing details: name, email and address. The page fills them in with the shipping name and address and the email of the order, so nobody
  types them twice. The form shows the fields that a way to pay needs, and the customer can change them there.

The shop stores the id of the PaymentIntent and nothing about the card. The secret of the payment, `client_secret`, is passed to the browser and
never stored or logged. Stripe's script is loaded only on a page with the payment form.

### Starting or continuing a payment

`POST /api/orders/{id}/payment` answers with the client secret. The order has to belong to the caller, be `PendingPayment`, have time left and have
fewer than ten failed tries.

- No PaymentIntent yet: the shop creates one and saves its id, only if the order is still unpaid and has none.
- There is one: the shop reads it from Stripe and uses it again, also after a declined card. So an order never has two payments that a customer
  could pay.

| Answer | Meaning |
|---|---|
| 409 `PaymentInProgress` | the bank is working on it |
| 409 `OrderWrongStatus` | the order is paid, canceled or out of time, or ten tries have failed |
| 409 `AmountTooSmall` | the total is below Stripe's smallest amount, 0.50 USD or its counterpart; the order is canceled |
| 409 `OrderOfOtherMode` | see [Test and live orders](#test-and-live-orders) |
| 503 `PaymentUnavailable` | Stripe does not answer |

### What Stripe says and what the shop does

The webhook, the returning browser (`POST /api/orders/{id}/payment/refresh`), the jobs and "Sync" all end in one method,
`PaymentSyncService.ApplyAsync`. It reads the PaymentIntent from Stripe:

| State at Stripe | What the shop does |
|---|---|
| `succeeded`, amount and currency as in the order | `PendingPayment` becomes `Paid`, with the history entry and the mails in the same transaction |
| `succeeded`, another amount or currency | not paid, whatever state the order has; attention, only once for an order, with the amount and currency that Stripe received; no refund by the shop |
| `succeeded`, amount and currency as in the order, but the order is `Canceled` | pays it back, see [Refunds, step by step](#refunds-step-by-step); attention; the order stays `Canceled` |
| `processing` | the order waits, keeps its goods and is never canceled by the shop |
| `requires_payment_method` with an error | saves Stripe's text for the customer; counts the failed try once for each charge; with the tenth it closes the order |
| `canceled` | closes the order |
| the metadata names another order | nothing, because another system uses the same Stripe account |

A transaction is a group of changes that the database saves together or not at all. Running the method twice changes nothing the second time.

### Closing an unpaid order

An order is closed in this sequence, whoever asks for it:

1. Read the PaymentIntent and cancel it at Stripe, unless it is `processing`, `succeeded` or already `canceled`.
2. If the payment has succeeded or a bank is working on it, apply that answer and stop. The customer was faster. A payment with another amount or
   currency does not stop the closing. It sets attention, and the order is closed all the same, without the mail that it was not paid in time.
3. Set the order to `Canceled` only if it is still `PendingPayment` and still has the same PaymentIntent. The stock comes back in the same
   transaction.

The order keeps the reason:

| `CancelReason` | Meaning | Reason given to Stripe |
|---|---|---|
| `Customer` | the customer canceled it or went "Back" | `requested_by_customer` |
| `Administrator` | the team canceled it | none |
| `Expired` | its time was over | `abandoned` |
| `NewCheckout` | the customer started a new checkout | `duplicate` |
| `TooManyTries` | ten tries failed | none |
| `StripeCanceled` | the payment was already canceled at Stripe | |
| `PaymentUnknown` | Stripe does not know the payment | |
| `AmountTooSmall` | the total is below Stripe's smallest amount | |

An order that is still unpaid after this look, because a bank is working or Stripe did not answer, is looked at again after 60 minutes.

### The webhook

The address is `POST /api/webhooks/stripe`. It needs no login, because the signature of Stripe protects it.

| Case | Answer |
|---|---|
| handled, or handled before | 200 |
| an event of a type the shop does not use, or of a payment that no order has | 200, nothing is stored |
| wrong signature, or signed more than 5 minutes ago | 400, a line in the log file |
| a "thin" event, or an event of the other mode (test or live) | 400, a warning in the log file |
| no Stripe keys or no webhook secret is set | 404 |
| the shop could not handle it | 500, so Stripe sends it again; it also appears on the page "API errors" |

Stripe repeats a webhook that failed for up to 3 days, and in test mode only three times. The shop also tries again by itself, after 1, 2, 4, 8, 16
and 32 minutes and then every 60 minutes, until the event is handled or deleted. A body can be up to 1 MB. The shop stores the id, the type, the
object and the times of an event, never its content, because the content can hold names and addresses. Events are deleted 35 days after they
arrived.

The shop uses these twelve types:

- `payment_intent.succeeded`, `payment_intent.processing`, `payment_intent.payment_failed`, `payment_intent.canceled`
- `refund.created`, `refund.updated`, `refund.failed`
- `charge.dispute.created`, `charge.dispute.updated`, `charge.dispute.closed`, `charge.dispute.funds_withdrawn`, `charge.dispute.funds_reinstated`

A refund or dispute can be reported before the payment itself. For an order that is `PendingPayment` or `Canceled`, the shop therefore applies the
payment first.

Test keys work without a webhook secret. The shop then hears of payments from the browser that comes back, from its look at orders whose time is
over, and from Stripe's list of events. Live keys need the secret, and the shop does not start without it.

The clock of the server matters. When it is more than 5 minutes off, every webhook is refused. Payments then arrive through the list of events.

### Jobs

| Job | Every | What it does |
|---|---|---|
| `PaymentUpkeep` | 1 minute | handles stored events that failed before; closes unpaid orders whose time is over; sends refunds that Stripe has not got yet and asks about those on their way |
| `StripeEventList` | 15 minutes | reads the list of events from Stripe, from the last point it reached minus 20 minutes, at most 30 days back, and handles what is missing |

In a run each order, event and refund is handled on its own, so one that fails does not stop the others.

### Idempotency keys

A request can get lost, or only its answer. The shop then has to ask again, and Stripe must not do the work twice. For this Stripe takes an
idempotency key, a name for the request: two requests with the same key count as one, and the second gets the answer of the first.

| Request | Key |
|---|---|
| create the PaymentIntent | `order-<orderId>` |
| create a refund | `refund-<refundId>` |

Both ids are saved before the request goes out, so another server can repeat it after a crash. Stripe keeps a key for at least 24 hours. Before the
shop repeats a refund, it first looks for it at Stripe by `metadata.refundId`.

### Refunds, step by step

1. In one transaction, the amount is added to `RefundedAmount` of the order and a `Refund` row is written as `Pending`. The condition is part of the
   update: the order is `Paid`, `Shipped` or `Delivered`, refunds are not blocked, and `RefundedAmount + LostAmount` stays within `Total`. The
   database refuses more as well.
2. The refund goes to Stripe with its key.
3. Stripe's word changes the row, whether it comes as the answer, as an event or through the job. `Succeeded` writes the mail. `Failed` takes the
   amount off the order again and sets attention, also when the refund had succeeded before. A `Failed` refund never changes again.

| Answer | Meaning |
|---|---|
| 409 `RefundTooHigh` | more than is left; the answer names what is left in `refundable` |
| 409 `RefundDisputed` | refunds are blocked by a dispute |
| 409 `OrderWrongStatus` | the order is not paid, or is already refunded |
| 409 `OrderOfOtherMode` | see [Test and live orders](#test-and-live-orders) |

**A late payment** with the right amount and currency gets one refund, and its id is the id of the order. A second one cannot exist, even when
webhook, browser and job see the payment at the same moment. It covers what is left after refunds that somebody already made in the Dashboard. If
this one fails, the shop does not send another.

**A refund from the Dashboard** has no `metadata.refundId`. The shop adds it with the source `Dashboard`, also on a `Canceled` order and also while
refunds are blocked, because this money has left already. When it has succeeded, the buyer gets the mail. A refund of a payment that never counted,
because its amount or currency was wrong, is ignored. A refund that does not fit into what is left gets no row. The order asks for attention once,
and a later event or "Sync" counts the refund when it fits.

Where a refund came from is in its `Source`: `Admin`, `LatePayment` or `Dashboard`.

### States of a dispute

| At Stripe | In the shop |
|---|---|
| `warning_needs_response`, `warning_under_review` | inquiry |
| `warning_closed` | the inquiry is closed |
| `won` | won |
| `lost` | lost |
| `prevented` | closed; counts nothing by itself, see below |
| every other word, also a new one | open |

- Refunds are blocked while an open dispute or inquiry has `is_charge_refundable = false` at Stripe.
- A lost dispute adds its amount to `LostAmount`, at most what is left of the total. In another currency than the order it counts as all that is
  left.
- A `prevented` dispute changes no amount. It sets attention once. Only a refund that Stripe reports changes `RefundedAmount`, with the source
  `Dashboard`.
- A dispute that is won after it was lost takes its amount off `LostAmount` and sets attention.
- A new dispute and each new state write `DisputeChanged` into the history. A dispute that is already `won` or `warning_closed` when the shop first
  hears of it writes nothing else.
- Attention for a dispute is set when the shop first sees it open, `lost` or `prevented`, when an inquiry becomes a dispute, when an open one
  becomes `prevented`, and when a lost one is won.
- The fee for a dispute and Stripe's other fees are not in the shop. You find them in the Stripe Dashboard.

### Test and live orders

An order remembers whether its payment was made with test or live keys.

- A test order in a shop with live keys is marked "Test". It cannot be refunded. If it is unpaid, it is canceled without asking Stripe.
- An order with real money in a shop with test keys, or without keys, cannot be paid, canceled or refunded until the live keys are back. Its goods
  stay held.

Finish open payments and refunds before you change to another Stripe account. The shop cannot reach the old ones afterwards.

### When a server stops in the middle

| Moment | What is left | Who finishes it |
|---|---|---|
| after the PaymentIntent was created, before its id was saved | a payment that nobody can pay, because nobody has its secret | the next try gets the same one through the key |
| after the customer paid | an unpaid order | the webhook, the job or the list of events |
| after an event was stored | an event that is not handled | `PaymentUpkeep` |
| after the cancellation at Stripe | an order that is still unpaid | the next look sees `canceled` and closes it |
| after a refund was counted | a `Pending` refund without an id of Stripe | `PaymentUpkeep` looks for it at Stripe, then sends it with the same key |

Two servers that do the same thing at the same moment do not double it. Each change has the old state in its condition, so the database lets only
one of them through. More about this is on [Architecture](Architecture.md#why-nothing-happens-twice).

### Values that are fixed

| Value | |
|---|---|
| Failed tries until an order is closed | 10 |
| Greatest age of a webhook's signature | 5 minutes |
| Next look at an order that is still unpaid | 60 minutes |
| Waiting time between tries for an event | 1, 2, 4, 8, 16, 32 minutes, then 60 minutes each time |
| Events are kept | 35 days |
| Largest total of an order | 99,999,999 in the smallest unit, so 999,999.99 USD |

How long an unpaid order holds its goods is a setting, 30 minutes as shipped. It is on [Settings](Settings.md).
