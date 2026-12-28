# Orders and stock

This page follows an order from the basket to the door: which states it goes through, who changes them, and when goods leave the stock or come back.
How the money moves is on [Payments](Payments.md).

- [From the basket to the order](#from-the-basket-to-the-order)
- [The states of an order](#the-states-of-an-order)
- [When stock is taken and given back](#when-stock-is-taken-and-given-back)
- [Two people and the last item](#two-people-and-the-last-item)
- [Unpaid orders run out](#unpaid-orders-run-out)
- [Prices and shipping](#prices-and-shipping)
- [Deleting an account](#deleting-an-account)
- [In detail](#in-detail)

## From the basket to the order

Anybody can fill a basket, also without an account. A basket only remembers products and quantities. Names, prices and stock are looked up each time
the page opens, so a basket never shows an old price. It also takes nothing from the stock. Somebody else can still buy the goods.

To order, the customer signs in. A basket that was filled before is added to the one of the account. The checkout has four steps:

1. **Address.** Where the order goes, and the email address for this order.
2. **Delivery.** One of the delivery methods, with its price and time.
3. **Review.** Everything once more, and the button "Place order and pay".
4. **Payment.** The payment form.

The button in step 3 makes the order. At this moment the goods leave the stock, the prices are fixed and the basket is emptied. Paying comes after
that, so nobody pays for something that is gone in the meantime.

A customer has one order at a time that waits for payment. Starting a new checkout cancels the unpaid order before it, unless a bank is still
working on its payment. "Back" in the payment step also cancels the order and puts its goods into the basket again.

## The states of an order

![The states of an order and what leads from one to the next](diagrams/order-states.png)

| State | What it means | Who or what leads to it |
|---|---|---|
| `PendingPayment` | The order exists, its goods are held, the money is missing. | the customer, with "Place order and pay" |
| `Paid` | The money is there. Pack it. | Stripe, never a person. In the demo, the button "Pay (demo)". |
| `Shipped` | On its way, with a tracking number if there is one. | the team |
| `Delivered` | It has arrived. | the team |
| `Canceled` | It was not paid, or not with the right amount. The goods are back in stock. | see below |
| `Refunded` | No money is left. All of it was paid back or lost in a [dispute](Payments.md#disputes). | the shop, when the last part is gone |

"The team" is everybody with the permission "Manage orders", see [Permissions](Permissions.md).

Only an unpaid order can be canceled. That happens when

- the customer cancels it, goes "Back" from the payment step or starts a new checkout,
- the team cancels it,
- its time is over,
- the payment failed ten times,
- the payment was canceled at Stripe, or Stripe does not know it,
- the total is smaller than the smallest amount that Stripe takes.

A paid order is not canceled but refunded. A customer cannot delete an order, and nobody can ship an order that is canceled or refunded.

There is no way back except one. When a refund fails after it had succeeded, or a lost dispute is won after all, the money is there again. The order
then returns from `Refunded` to the state it had before and asks for [attention](Payments.md#orders-that-need-attention).

The buyer gets a mail when the order is paid, when it is shipped, when its time is over and when money was paid back. Correcting a tracking number
sends the "shipped" mail again. The other ways to cancel an order send no mail. The mail about the time is also left out when Stripe received
[another amount](Payments.md#the-amount-is-not-that-of-the-order), because the buyer did pay something.

## When stock is taken and given back

| What happens | Stock |
|---|---|
| A product is put into a basket | does not change |
| "Place order and pay" | goes down |
| The order is paid, shipped or delivered | does not change, it went down before |
| An unpaid order is canceled, for any reason | goes up again |
| A paid order is refunded, or lost in a dispute | does not change |
| Somebody with the permission "Manage products" adds or takes away | goes up or down by that number |

A refund does not give goods back, because the shop cannot know whether they came back, and in what condition. When they are on the shelf again,
open the product and add them.

Nobody types a new stock number, only a step such as "add 5". Between opening the page and saving it, somebody may buy one. A typed
number would undo that sale. A step is right in any case.

## Two people and the last item

![Two buyers and the last item](diagrams/stock.png)

One item is left, and two people click "Place order and pay" at the same moment. One gets it. The other sees that it is gone, and their basket stays
as it is. This is so even when the two clicks reach two different servers, because the database decides. It takes one item away only if there still
is one. The stock never goes below zero.

If the first buyer does not pay, the item comes back, and the second can buy it.

## Unpaid orders run out

An unpaid order holds goods that somebody else would buy. So it gets a time, 30 minutes as shipped. The page of the order shows until when it can be
paid.

When the time is over, the shop asks Stripe whether the payment got through after all. If it did, the order is paid. If not, the shop cancels the
payment at Stripe, then the order. A payment with a [wrong amount](Payments.md#the-amount-is-not-that-of-the-order) does not make the order paid, so
it is canceled as well. The goods come back and the customer gets a mail. The shop looks every minute, so it can take a minute longer.

Two cases take more time. While a bank is working on the payment, the order waits, for days if it has to. While Stripe does not answer, an order
with a payment stays as it is.

The number of minutes is a setting from 5 to 120, see [Settings](Settings.md). A change counts for orders made after it.

"Order again" on the page of a canceled order puts its goods into the basket, as far as they are in stock.

## Prices and shipping

- **The server calculates every amount.** The browser shows prices but does not decide them.
- **Prices are final.** The shop knows no taxes and shows no tax line. If you have to charge a tax, include it in the price.
- **One currency.** The whole shop sells in one, and every price is in it. Choose it before the first order. The shop does not start with another
  currency once there is an order.
- **Shipping costs what the delivery method costs.** The price does not depend on weight or on the country. Several methods with different prices
  are possible, also one for free.
- **The shop ships to the countries you choose.** Taking a country off the list does not change existing orders. A customer with an address there
  keeps the address, and the checkout says that the shop does not ship there.
- **An order keeps its own copy** of names, prices, address and delivery method. When you rename a product or change a price, old orders stay as
  they were.

If a price changes while a customer is in the checkout, the shop does not take the order. It shows the new total, and the customer decides.

## Deleting an account

People can delete their own account, and somebody with the permission "Manage users" can delete one too. The basket and the saved addresses go with
it. The orders stay, without the account, because the shop still has to ship them, pay money back or answer a bank.

An order keeps the name, the email address and the shipping address of the buyer, its goods, amounts, state and history, and the id of the payment.
The page says so before the person confirms.

- A paid order is shipped as if nothing had happened. Its mails go to the email address of the order.
- An unpaid order goes on. If the payment still succeeds, it is shipped. If not, its time runs out and the goods come back.
- Somebody who registers again with the same email address gets a new account and does not see the old orders.

Before deleting, "Download my data" on the account page gives everybody a ZIP file with their profile, addresses, basket and orders.

## In detail

The names in this part are those of the API and the database. Paths start with `/api`.

### Placing an order

`POST /orders` takes the email, the address, the delivery method, the total that the page showed (`expectedTotal`) and a `checkoutId`. The browser
makes a new `checkoutId` for each checkout. It is how the shop tells a second click on the same button from a second order.

1. Without payments the answer is `PaymentsNotConfigured`, and nothing is saved.
2. If an order with this `checkoutId` exists, it is the answer, as long as it is unpaid and has this total.
3. An empty basket or a country that the shop does not ship to ends here.
4. Everything else is one transaction, a group of changes that the database saves together or not at all:
   - lock the basket, so a second checkout of the same account waits,
   - check the products, calculate the total and compare it with `expectedTotal`,
   - take each product from the stock,
   - take the next order number, save the order with its items and the first line of its history,
   - save the address if the customer asked for it and has fewer than ten, and remove the ordered items from the basket.

If another unpaid order of the account is found on the way, the transaction ends, that order is closed, with a question to Stripe first, and the
transaction starts again. After three rounds the answer is `CheckoutBusy`.

An item that another tab puts into the basket during the checkout stays in the basket.

An account can save ten addresses. With ten, the page does not offer to save another one. If a request asks for it all the same, the order is
placed, the address is not saved, and there is no error.

| Answer | Meaning |
|---|---|
| 409 `BasketEmpty` | nothing to order; perhaps another tab was faster |
| 409 `ProductUnavailable` | a product was switched off; the answer names it |
| 409 `NotEnoughStock` | the answer names the first product of which there are too few in `productId`, and what is left in `available` |
| 409 `TotalChanged` | a price or the delivery price has changed; the answer has the new total |
| 409 `CountryNotServed` | the shop does not ship to this country now |
| 409 `CheckoutUsed` | the order of this `checkoutId` is no longer unpaid, or has another total |
| 409 `CheckoutBusy` | the older unpaid order could not be closed in three rounds, or goods came back into the stock at this very moment. The next try works |
| 409 `PaymentsNotConfigured` | the shop has no Stripe keys |
| 404 `DeliveryMethodNotFound`, `AddressNotFound` | the choice does not exist, or not for this customer |
| 503 `PaymentUnavailable` | an older unpaid order could not be closed because Stripe does not answer |
| 429 | more than 10 new orders a minute from one account, counted by each server |

### Changes of state

Every change names the old state in its condition, and the database reports whether it changed a row. If two servers try the same change, one of
them changes nothing and does nothing else either.

| From | To | Condition | Together with it |
|---|---|---|---|
| | `PendingPayment` | the stock is enough | stock down, `ReservedUntil`, history |
| `PendingPayment` | `Paid` | Stripe says `succeeded` with the amount and currency of the order, or the demo payment | `PaidAt`, history, mail to buyer and seller |
| `PendingPayment` | `Canceled` | Stripe was asked before, and the PaymentIntent is still the same | stock up, `CancelReason`, history, a mail only when the time was over and Stripe did not receive another amount |
| `Paid` | `Shipped` | `RefundedAmount + LostAmount < Total` | `ShippedAt`, tracking number, history, mail |
| `Shipped` | `Delivered` | | `DeliveredAt`, history |
| `Paid`, `Shipped`, `Delivered` | `Refunded` | succeeded refunds and lost disputes together are the whole total | history |
| `Refunded` | `Delivered`, `Shipped` or `Paid`, by the dates that are set | the money is back | history, attention |

There is no other change. A payment of the right amount that arrives for a `Canceled` order is paid back, and the order stays `Canceled`. The
values of `CancelReason` are under [Closing an unpaid order](Payments.md#closing-an-unpaid-order).

An order whose money is all on its way back cannot be shipped either. A pending refund already counts in `RefundedAmount`, although the state
changes only when the refund has succeeded.

### The history of an order

Each line of the history has a type, a time and an actor: `Customer`, `Administrator`, `Shop` or `Stripe`. Some have a note.
`Administrator` stands for the team.

| Type | When |
|---|---|
| `Created`, `Paid`, `Canceled`, `Shipped`, `Delivered`, `Refunded` | the order came into this state |
| `RefundedUndone` | the order went back from `Refunded` |
| `TrackingCorrected` | the team changed the tracking number |
| `AttentionSet`, `AttentionCleared` | a text for attention was written; all open ones were cleared |
| `DisputeChanged` | a dispute is new or has a new state |
| `Note` | the team wrote a note |

A refund of a part changes no state, so it is not a line here. It is in the list of refunds on the same page.

### Stock

- The update that takes goods is `Stock = Stock - q` where the product is active and `Stock >= q`. If it changes no row for one product, the whole
  order is rolled back.
- Products are updated in the order of their ids. Two orders with the same products then cannot wait for each other without end.
- A rule in the database, `Stock >= 0`, stands behind the code.
- `POST /admin/products/{id}/stock` takes a `change` and a `note`. A step below zero is refused with 409 `StockWouldBeNegative`.
- The list of products can be up to 60 seconds behind, because it comes from a cache. Basket and checkout always read the database.
- With 5 or fewer in stock a product counts as low. Customers then see how many are left, and the overview of the shop counts it.

### Baskets

| | |
|---|---|
| Different products in a basket | at most 50 |
| Quantity of one product | 1 to 99 |
| Kept | 30 days after the last use |
| Basket of a guest | belongs to a cookie, `__Host-letsshop-basket` with HTTPS, `letsshop-basket` without |

Nobody can put more into a basket than there is in stock. When a guest signs in, the quantities are added to the basket of the account, each up
to 99, and the sum can be higher than the stock. The stock can also fall later. In both cases the item says `LessInStock`, and the checkout
refuses the basket until the customer changes the quantity. A product that was switched off says `Unavailable`. If the two baskets have more
than 50 different products together, those that the guest added last are left out.

### Money

Every amount is a whole number in the smallest unit of the currency, from the table to Stripe. 129.00 USD is `12900`, and 1500 JPY is `1500`.
Decimal fractions such as 0.1 are not exact in a computer, and whole numbers are.

`Subtotal` is the sum of unit price times quantity, and `Total` is `Subtotal` plus the delivery price. `Common/OrderMath.cs` is the only place that
adds them up. The total can be at most 99,999,999.

### Order numbers

Numbers count up from 100000. They come from one row in the database, taken in the transaction of the order, so two servers never give the same
number.

### What happens to the rows of a deleted account

| Rows | |
|---|---|
| `Baskets`, `BasketItems`, `Addresses` | deleted |
| `Orders` | stays, its `AccountId` is empty afterwards |
| `OrderItems`, `OrderEvents`, `Refunds`, `Disputes` | stay with the order |

All of it happens in the transaction that deletes the account. For a few seconds another server can still trust the session of the deleted account
and save a basket or an address. A clean-up every 6 hours removes such rows.

The history and the refunds name a person of the team by the id of the account. When that account is deleted, the page shows "a former administrator".
