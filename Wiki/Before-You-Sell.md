# Before you sell

A new shop is empty and takes no money. This page is a list for the person who opens it: what to decide, what to enter, and how to go through one
whole order before the first customer does.

![The eight steps from an empty shop to the first customer](diagrams/before-you-sell.png)

**This page is no legal and no tax advice.** It says what LetsShop does and what it does not do. What the law asks of you depends on where you are,
where your customers are and what you sell. Ask a lawyer and a tax adviser.

**Look at the license first.** LetsShop has the [PolyForm Noncommercial License](https://polyformproject.org/licenses/noncommercial/1.0.0). It
allows use for any purpose that is not commercial, for example by a charity. If you want to earn money with your shop, ask the author for another
license. The file `LICENSE` in the repository names the author.

- [1. Texts and links](#1-texts-and-links)
- [2. Currency and countries](#2-currency-and-countries)
- [3. Delivery and products](#3-delivery-and-products)
- [4. Mails](#4-mails)
- [5. Stripe in test mode](#5-stripe-in-test-mode)
- [6. One order, from the first click to the refund](#6-one-order-from-the-first-click-to-the-refund)
- [7. Stripe live](#7-stripe-live)
- [8. Open the shop](#8-open-the-shop)
- [In detail](#in-detail)
- [Sources](#sources)

You need the permission "Administrator" for the settings, and access to the server for the currency and for Stripe. [Permissions](Permissions.md)
says who can do the rest.

## 1. Texts and links

Customers want to know who sells to them, and in many countries the law asks for it too. LetsShop has no pages for such texts. You write them, put
them on a website of yours, and enter the links on the page Administration > Settings:

| Link | What belongs there |
|---|---|
| Contact | your company with its name and address, and how to reach you. It can also be an email address, written as `mailto:` |
| Terms | the terms under which you sell |
| Returns | whether and how long customers can send goods back, who pays for it, and when they get their money |
| Privacy | which data you keep and why, who else gets it, and whom to ask |

Each link that you set is in the footer, above the button "Place order and pay" and in the mails. The name of the shop and the logo are on the same
page.

**Privacy.** Two lists help you write the text: [what the shop keeps about a customer](Security.md#what-the-shop-keeps-about-a-customer) and [what
Stripe gets](Payments.md#what-stripe-gets-and-what-the-shop-keeps). Orders stay for good, with name and address, also [after the account is
deleted](Orders-and-Stock.md#deleting-an-account). Your mail server gets data as well, and so does the sign-in with Microsoft or Google if you
switch it on.

**Returns.** LetsShop has no button with which a customer withdraws from a purchase, and no form for a return. The customer writes to you, and you
[pay the money back](Payments.md#refunds) on the page of the order. If you sell to consumers in the European Union, ask your lawyer about this in
particular. EU rules that apply since June 19, 2026 require a withdrawal function in online shops where customers have the right to withdraw.

**Taxes.** The price of a product is what the customer pays. LetsShop does nothing else about taxes:

| LetsShop does not | So you |
|---|---|
| calculate a tax or show a tax line | put the tax into the price, which is the same for every country |
| know tax numbers or customers who pay no tax | cannot give anybody another price |
| write invoices | write them elsewhere, if you have to. The mail about a paid order is not an invoice |
| report or pay anything to a tax office | do that with your bookkeeping |

Stripe sells a service for taxes. LetsShop does not use it, so switching it on in the Dashboard changes nothing in the shop.

## 2. Currency and countries

**The currency is final with the first order, and a test order counts.** With another currency than that of its orders, the shop does not start. So
choose it now, with `ShopSettings:Currency` on the server. As shipped it is `usd`, the US dollar. The other fourteen are
[below](#settings-of-this-page).

If your bank account has another currency, Stripe converts the money. Look up what that costs before you decide.

**The countries** are those you ship to. As shipped, it is only the United States. Choose the ones for which you know the shipping cost, customs and
taxes. You can change them at any time under Administration > Settings.

## 3. Delivery and products

1. **Delivery methods.** Create at least one under Shop > Delivery methods, with a name, a time such as "2 to 4 days" and a price. **The price is
   the same for every country and every weight.** If shipping abroad costs you more, raise the price for all or leave that country out.
2. **Products.** Create the brands and types first, then the products, each with a description, pictures and the final price. Write down what the
   picture does not show, such as the size. Customers who get something else than they expected send it back.
3. **Stock.** Enter how many you have when you create a product. Later you add or take away on its page. Nobody can order a product without stock.

## 4. Mails

[Set up a mail server](Files-and-Mail.md#set-up-the-mail-server). The shop works without one, but then no buyer hears that an order was paid or
shipped.

Then enter your own address as the email of the seller under Administration > Settings. It gets a mail for every paid order and for every order that
needs attention. **If it is empty, the shop tells nobody.**

## 5. Stripe in test mode

Follow [Set up test mode](Stripe.md#set-up-test-mode). At the end, the page Administration > Status shows test mode and that the webhook secret is
set. Take care with the [payment methods](Stripe.md#payment-methods). Vouchers and bank transfers stay off.

## 6. One order, from the first click to the refund

Now be your own customer. Open a private window and register with a second email address of yours. In the other window you stay signed in as
administrator.

**Test orders cannot be deleted.** They stay in the list, marked as test orders, and the numbers of later orders go on from there. If you do not
want that, do this step in a second installation with a database of its own.

| | What you do | What you should see |
|---|---|---|
| 1 | Put a product into the basket, then sign in. | The product is still in the basket. |
| 2 | Enter an address and choose a delivery method. | The total contains the price of the delivery. |
| 3 | Look at the step "Review". | Your links are above the button, and each opens the right page. |
| 4 | Click "Place order and pay". | The payment form. The stock of the product is one lower. |
| 5 | Pay with the card `4000 0000 0000 0002`. | The card is declined, and you can try again. |
| 6 | Pay with the card `4242 4242 4242 4242`. | The order is `Paid`. The buyer gets a mail, and so do you. |
| 7 | As administrator, ship the order with a tracking number. | The order is `Shipped`. The buyer gets a mail with the number. |
| 8 | Mark it as delivered. | The order is `Delivered`. |
| 9 | Pay a part back, with a reason. | The refund succeeds, and the buyer gets a mail. The order is still `Delivered`. |
| 10 | Pay back the rest. | The order is `Refunded`. The stock is as before. When goods really come back, you add them by hand. |
| 11 | Order again, and close the window before you pay. | After about 30 minutes the order is `Canceled`, the stock is back, and the buyer gets a mail. |
| 12 | Read all the mails, also on a phone. | The name of the shop, the amounts and the links are right. |

Then look at the webhook, as [Try it](Stripe.md#try-it) says. If something is different, [What usually goes
wrong](Stripe.md#what-usually-goes-wrong) has the usual reasons.

Go through a [failed refund and a dispute](Stripe.md#more-test-cards) once too. A real dispute has a last day for the answer, and that is a bad time
to learn it.

## 7. Stripe live

Follow [Going live](Stripe.md#going-live). Stripe verifies your business first, so do not leave this for the last day.

Do not pay with your own card to test it, because Stripe forbids that. The last step of that list checks live mode without a payment.

## 8. Open the shop

Before you give anybody the address:

- [ ] The shop has an address with HTTPS, and you went through [what you have to do](Security.md#what-you-have-to-do) for its security.
- [ ] A second person can [stand in as administrator](Permissions.md#the-first-administrator-and-the-last-one).
- [ ] You restored a backup once, and did not only make one. It needs the database, the pictures and the settings.
- [ ] The page Administration > Status shows live mode, and that the webhook secret is set.
- [ ] The stock is what is on your shelf, not what is left from the test.
- [ ] Products that you made for the test are switched off.
- [ ] You know who looks at the orders every day, and who answers a dispute at Stripe.

Then watch the first orders. Does each become `Paid` within a minute, and does the mail arrive? Does the first payout reach your bank account? You
see payouts only at Stripe, not in the shop.

## In detail

### The list in the shop

The page Shop > Overview has a list "Before you can sell". It checks what a program can check:

| Line | Done when | |
|---|---|---|
| Payments | the shop has the keys of Stripe, or the demo payment is on | needed |
| Products | an active product is in stock | needed |
| Delivery methods | one is active | needed |
| Mail | a mail server is set | recommended |
| Links | contact, terms, privacy and returns are set | recommended |

The list goes away when the first three are done. **Test keys are enough for that,** so an empty list does not mean that the shop takes real money.
It also does not know whether your texts are right.

### Settings of this page

| Setting | Default | Accepted |
|---|---|---|
| `ShopSettings:Currency` | `usd` | `usd`, `eur`, `gbp`, `chf`, `cad`, `aud`, `nzd`, `sek`, `nok`, `dkk`, `pln`, `czk`, `huf`, `ron`, `jpy` |
| `ShopSettings:Countries` | `US` | codes of two letters, separated by commas, such as `US,CA` |
| `ShopSettings:ReservationMinutes` | `30` | 5 to 120. How long an unpaid order holds its goods |
| `ShopSettings:SellerEmail` | empty | an email address |
| `ShopSettings:ReturnsUrl` | empty | an address that begins with `https:` or `mailto:` |

The currency can be changed only on the server, the others also on the page Administration > Settings.

### What else the shop does not do

- It has no discounts and no gift cards.
- It does not record which version of your terms a customer saw.
- It does not show Stripe's fees. They are in the Dashboard.
- It does not record money that you pay back outside Stripe. Write a note on the order.

## Sources

- Stripe, read on December 28, 2026: [what the website of a shop should show](https://docs.stripe.com/get-started/checklist/website), [no real cards
  for tests](https://docs.stripe.com/testing), [currencies](https://docs.stripe.com/currencies), [taxes](https://docs.stripe.com/tax)
- European Union: [Directive (EU) 2023/2673](https://eur-lex.europa.eu/eli/dir/2023/2673/oj), which adds the withdrawal function as Article 11a to
  Directive 2011/83/EU
- License: [PolyForm Noncommercial 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0)
