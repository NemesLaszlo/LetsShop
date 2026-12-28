# Architecture

LetsShop is one application. It serves the pages, answers the requests of the browser and does the work in the background. It needs no other program
to start: the data goes into a file, the pictures into a folder. For a larger shop you give it a database server, Redis and a file store, and let
several copies of it run side by side.

- [The parts](#the-parts)
- [The data](#the-data)
- [What is stored where](#what-is-stored-where)
- [One server and several](#one-server-and-several)
- [When something is away](#when-something-is-away)
- [In detail](#in-detail)

## The parts

![The parts of LetsShop and what they use](diagrams/architecture.png)

The pages are an Angular application that runs in the browser. They talk to the backend, which is built with ASP.NET Core on .NET 10. The backend is
one program made of parts, and each part has its own folder below `Backend/`:

| Part | What it does | Folder |
|---|---|---|
| Payments | everything with Stripe: payments, webhook, refunds, disputes, the demo payment | `Services.Payments` |
| Orders | addresses, delivery methods, checkout, orders and their history, stock | `Services.Orders` |
| Basket | baskets of guests and customers | `Services.Basket` |
| Catalog | products, brands, types, pictures | `Services.Catalog` |
| Email | the outbox and the texts of the mails | `Services.Email` |
| File storage | the way to the store for pictures | `Services.FileStorage` |
| App | health checks, the job that cleans up, the claims of the jobs | `Services.App` |
| Demo data | a catalog, a customer and orders to try the shop with | `Services.DemoData` |
| Database | the tables of all parts, and how they are created | `Database` |
| Common | what all parts share: errors, money, settings | `Common` |
| Host | puts the parts together and starts them | `LetsShop` |

Accounts and administration come from [CommonLibraries](https://github.com/NemesLaszlo/CommonLibraries), a set of libraries that LetsShop shares
with other applications. They bring the sign-in, the users, the audit, the log files, the status and the settings page.

**Who uses whom.** The arrows go one way: Payments uses Orders, Orders uses Basket, Basket uses Catalog. The catalog knows nothing about payments.
This keeps a change in one part from spreading to the others.

Sometimes a call has to go the other way. When a customer cancels an order, Stripe must be asked first, and only Payments can do that. For this,
`Common` has a contract, a list of methods without code. Orders calls the contract, and Payments fills it with code.

**Only one part talks to Stripe.** The browser sends the card to Stripe itself, and everything else about money goes through Payments.

## The data

![The tables and how they belong together](diagrams/data-model.png)

The fork of a line is at the side that can have many. An order has many items, and an item belongs to one order. A dashed line is not enforced by
the database: orders outlive the account that made them.

The order is in the middle, and it does not depend on the rest. It holds a copy of the name, the address, the delivery method and the prices, so it
stays readable when products, prices and accounts change. A product that was once ordered is never deleted, only switched off.

Every table is listed [below](#tables).

## What is stored where

| What | Where | Without a setting |
|---|---|---|
| Products, baskets, orders, payments, refunds, accounts, sessions, mails to send | database | SQLite, the file `database.db` |
| Pictures of products and the logo | file store | the folder `FileStorage` |
| Copies of the catalog, for speed | cache | the memory of the server |
| Log files | log folder | the folder `Logs` |
| Settings | `appsettings.json` and environment variables; some can be changed on the settings page and are then in the database | the values in the file |
| Card data | only at Stripe | |

In a container, the file and the two folders are in the volume `/app/data`.

Files are never in the database. It has only their names in the store. Every file goes through the application, so nobody reads the store directly.

The browser keeps little: a cookie for the session, a cookie for the basket of a guest, and the first three steps of a checkout until the tab is
closed.

**What to save.** The [database](Databases.md#what-to-save), the [file store](Files-and-Mail.md#what-to-save) and your settings. The cache fills
itself again.

## One server and several

One server is enough for a small shop, and it is how LetsShop starts without any settings. Several servers help when one is not fast enough, or when
the shop has to go on while one of them is updated or fails.

![Several servers and what they share](diagrams/several-servers.png)

A load balancer stands in front and gives each request to any server. No customer is tied to one of them, because no server keeps something the
others do not know. For this they have to share:

| Shared | Why |
|---|---|
| Database: PostgreSQL, SQL Server or MySQL | It holds everything that counts. SQLite is a file for one server. |
| Redis | A changed price then shows on every server at once. With a cache in the memory of each server, the others would show the old one for up to a minute. |
| File store: a shared folder, S3, Azure and others | A picture that one server took has to be there for all. |
| Log folder, recommended | The page "Log files" then shows the files of every server, and each one needs a file name of its own. Without it, each server shows its own. |

The log names at the start what does not work with a second server: as a note, and on Kubernetes as a warning. How to set this up is on
[Several servers](Several-Servers.md).

### Why nothing happens twice

Two servers can do the same thing at the same moment. The webhook of a payment reaches one of them while the browser of the customer asks the other.
LetsShop does not try to prevent that. It makes the second one harmless.

Every change that counts says what it expects: "make this order paid, if it is still unpaid". The database handles such changes one after the other.
The first finds an unpaid order and changes it. The second finds a paid one, changes nothing and stops there. So the stock is taken once, the mail
is written once, and money moves once.

## When something is away

| Away | What still works | What does not | Afterwards |
|---|---|---|---|
| Stripe | catalog, basket, accounts, administration, placing an order | paying, refunds, canceling an order that has a payment | jobs catch up with payments and refunds |
| Mail server | everything else; the pages show each state | mails | waiting mails are sent, if it is back within 3 days |
| File store | everything without pictures | pictures and uploads, with 503 `FileStoreUnavailable` | nothing to do |
| Redis | everything; the catalog reads the database instead, which takes a little longer | the cache | the cache fills itself again |
| Database | nothing | everything | Stripe repeats its webhooks, and jobs find the rest |
| One of several servers | everything, on the others | requests that were running on it | another server finishes what was left |

A load balancer asks `/health/ready` whether it can send requests to a server. The answer is 200 as long as the database answers. When the cache or
the file store is away, the answer says so but stays 200. All servers would report it at the same time, and then none would be left.

`/health/live` only says that the program runs.

## In detail

### Start

The host starts in this order: read the settings, build the parts, check the settings, update the tables, load the changed settings, start the jobs,
take requests. When settings contradict each other, it stops with one sentence that names the setting.

When several servers start at once, one of them takes a lock and updates the tables. The others wait and then find nothing to do.

### Contracts between the parts

These are in `Common/`, because the part that calls must not depend on the part that answers.

| Contract | For |
|---|---|
| `IOrderPaymentService` | closing an unpaid order, which asks Stripe first |
| `IOrderAttentionService` | setting the text for attention on an order; setting a text that is still open does nothing |
| `IPaymentModeService` | whether payments go through Stripe, are simulated or not set up |
| `IShopMailService` | writing a mail into the outbox |
| `IShopAuditService` | writing an entry into the audit |
| `IAccountNameService` | the name for the id of an account, or nothing when it is gone |
| `ICleanUpService` | the part of the clean-up that belongs to each feature |
| `ICrashPointService` | for tests: a place at which a test can stop a server; it does nothing otherwise |

### Jobs

A job is work that the shop does by itself at fixed times. The timer runs on every server. Before a run, a server claims it with an update of its
row in `JobRun`, and only the one that changed the row works.

| Job | Every | What it does |
|---|---|---|
| `PaymentUpkeep` | 1 minute | events that failed, unpaid orders whose time is over, refunds on their way |
| `StripeEventList` | 15 minutes | reads Stripe's list of events and handles what is missing |
| `SendEmails` | 10 seconds | sends waiting mails |
| `CleanUp` | 6 hours | deletes baskets 30 days after their last use, sent mails after 30 days, mails that were given up on 30 days after they were written, events of Stripe after 35 days, and baskets and addresses whose account is gone |

The claim saves work, but nothing depends on it. If two servers run the same job at once, the result is the same. If a server dies during a run, the
next run does what is left.

### Mails

A mail is a row in `OutboxEmails`, written in the same transaction as the change it reports. If the change fails, there is no mail. If it is saved,
the mail waits in the table until it is sent, also when the server stops. A server claims a mail for 5 minutes before it sends it. If it dies in
that time, another one takes over. When a server dies after sending and before it could note that, the mail is sent once more.

A mail that cannot be sent is tried again after 1, 2, 4, 8, 16 and 32 minutes and then every 60 minutes. Three days after it was written the shop
gives up, removes the text of the mail and writes a warning into the log. When the mail was for the buyer of an order, that order asks for
[attention](Payments.md#orders-that-need-attention).

While no mail server is set, no mails are written. They do not pile up and go out later.

### Cache

The cache holds pages of products, single products, brands, types and delivery methods for 60 seconds. These are the same for every visitor. Search
results, baskets, the checkout and the pages of the administration come from the database.

When Redis does not answer, no page fails. The shop reads the database for that request and writes a warning into the log, at most once a minute on
each server.

When somebody changes the catalog, the whole cache counts as old from that moment. An order does not do this, so the stock on the list can
be a minute behind.

### Tables

| Table | Holds | Belongs to |
|---|---|---|
| `Brands`, `ProductTypes` | names; no name twice, upper and lower case count as the same | |
| `Products` | name, description, price, stock, active or not | `Brands`, `ProductTypes` |
| `ProductPictures` | position, size, key of the file | `Products` |
| `Baskets` | account, or the hash of a guest's cookie; last use | |
| `BasketItems` | product, quantity | `Baskets`, `Products` |
| `Addresses` | saved addresses, one of them the default | |
| `DeliveryMethods` | name, time, price, position, active or not | |
| `Orders` | the order, see the picture above | |
| `OrderItems` | product, quantity, and name, brand, type and price as they were | `Orders`, `Products` |
| `OrderEvents` | the history: what happened, when, by whom, a note | `Orders` |
| `Refunds` | amount, state, source, reason, id at Stripe | `Orders` |
| `Disputes` | amount, state, reason, last day for an answer, id at Stripe | `Orders` |
| `StripeEvents` | id, type and times of an event, whether it is handled; not its content | |
| `Counters` | the last order number, and how far the list of events was read | |
| `OutboxEmails` | mails that wait; the text is removed when a mail is sent or given up on | |
| `JobRun` | when each job was last claimed | |

CommonLibraries adds tables for accounts (`Account`, `AccountLogin`, `AccountPermission`, `AccountSession`, `AccountToken`, `AccountState`,
`AccountProtectionKey`, `AccountAttempt`) and for administration (`AuditEntries`, `ApiErrors`, `StoredSettings`).

Ids are version 7 UUIDs, which sort by the time they were made. Times are UTC. Amounts are whole numbers in the smallest unit of the currency. A
hash is a value that can be calculated from a secret but not turned back into it, so somebody who reads the table cannot use a guest's basket.

### Rules for four databases

SQLite, PostgreSQL, SQL Server and MySQL behave differently in small things. These rules keep the shop the same on all of them:

- What decides is the number of rows that an update has changed. The code never reads a value, thinks about it and writes it back.
- Transactions use the isolation level `ReadCommitted`: they see what others have saved, and nothing that is still open.
- A transaction that changes an existing order starts with the row of that order. A second one waits there, and the two cannot wait for each other
  without end.
- Rules such as "stock is never below zero" and "never more refunded than paid" are also in the database. MySQL checks them from version 8.0.16 on.
- Search ignores upper and lower case, but not accents. In a sorted list, accented letters come after "z", on every database.
- SQLite lets one write happen at a time. That is enough for one server.
