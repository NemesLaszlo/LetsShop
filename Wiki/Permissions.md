# Permissions

Customers need an account to order, and nothing more. The people who run the shop do different work: one looks after the products, one packs the
parcels, one reads the audit. This page says who can do what, and how to give somebody a permission.

- [How it works](#how-it-works)
- [The permissions](#the-permissions)
- [Who can do what](#who-can-do-what)
- [Common setups](#common-setups)
- [Give and take permissions](#give-and-take-permissions)
- [The first administrator, and the last one](#the-first-administrator-and-the-last-one)
- [Check that it works](#check-that-it-works)
- [In detail](#in-detail)

## How it works

![What each permission of LetsShop includes](diagrams/permissions.png)

A permission is the right to do one kind of work, for example to read the audit, the list of who changed what. An account can hold several of them.
An administrator gives them on the page Administration > Users.

**A permission can include others.** An arrow in the picture means "includes". "Manage orders" includes "See orders", so whoever ships orders also
sees them, and nobody has to give both.

**Everybody who is signed in has "Basic access".** Nobody gives it, and nobody can take it away. It is enough for the own basket, addresses and
orders. Looking at products does not even need an account.

**"Administrator" includes all others,** also those that a later version brings. When this wiki says "an administrator", it means somebody who holds
this permission.

## The permissions

Each permission has two names. People see the first one on the page Users. The second one, such as `AuditReader`, is for the API, the database and
the source code.

| Name on the page Users | Permission | Includes | What it allows | Opens in the menu |
|---|---|---|---|---|
| Basic access | `Public` | | sign in, order and pay, the own orders, addresses and account | Shop, Orders, Your account |
| See users | `UserReader` | Basic access | see all accounts with user name and email address, what they may do, and whether they are disabled | Administration > Users |
| Manage users | `UserAdmin` | See users | disable, enable and delete accounts, and make links for a new password. Only for accounts that hold nothing but "Basic access" | buttons on the page Users |
| Audit | `AuditReader` | Basic access | read and export who changed what | Administration > Audit |
| API errors | `ErrorAuditReader` | Basic access | read and export the requests that failed | Administration > API errors |
| Log files | `LogFilesReader` | Basic access | read, search and download the log files | Administration > Log files |
| Status | `StatusReader` | Basic access | see whether the shop, the payments and the mails are working | Administration > Status |
| Manage products | `CatalogAdmin` | Basic access | products with their price, stock and pictures, brands, types and delivery methods | Shop > Products, Brands, Types, Delivery methods |
| See orders | `OrderReader` | Basic access | the overview with "Before you can sell", and all orders with the names and addresses of the customers | Shop > Overview, Orders |
| Manage orders | `OrderAdmin` | See orders | ship, deliver and cancel orders, write notes, clear what needs attention, pay money back, see refunds and disputes | Shop > Refunds, Disputes, and buttons on the page of an order |
| Administrator | `SuperAdmin` | all | everything. Only this one gives and takes permissions and changes the settings | everything, and Administration > Settings |

"Shop" and "Administration" are the two groups in the menu of the people who run the shop.

The menu shows only what you can open. If you have the address of another page, it says "You may not open this". The addresses of the API are
[below](#what-the-addresses-need).

**API errors and log files belong together.** An entry on the page API errors can show the log lines of the same request. They come from the log
files, so they need the permission "Log files" as well.

## Who can do what

Products and orders:

| | Basic access | Manage products | See orders | Manage orders | Administrator |
|---|---|---|---|---|---|
| Order, pay, see the own orders | yes | yes | yes | yes | yes |
| Change products, prices, stock and pictures | | yes | | | yes |
| Change brands, types and delivery methods | | yes | | | yes |
| See the overview and "Before you can sell" | | | yes | yes | yes |
| See the orders of all customers | | | yes | yes | yes |
| Ship, deliver, correct a tracking number, cancel | | | | yes | yes |
| Write a note, clear what needs attention | | | | yes | yes |
| Pay money back, ask Stripe for the newest state | | | | yes | yes |
| See the lists of refunds and disputes | | | | yes | yes |

**A dispute is answered at Stripe,** and that needs an account there. No permission of LetsShop gives access to Stripe. See
[Disputes](Payments.md#disputes).

Accounts and servers:

| | See users | Manage users | Audit | API errors | Log files | Status | Administrator |
|---|---|---|---|---|---|---|---|
| See accounts and their permissions | yes | yes | | | | | yes |
| Disable, enable or delete the account of a customer | | yes | | | | | yes |
| Make a link for a new password of a customer | | yes | | | | | yes |
| Do this to somebody who holds more than "Basic access" | | | | | | | yes |
| Give and take permissions | | | | | | | yes |
| Read and export the audit | | | yes | | | | yes |
| Read and export API errors | | | | yes | | | yes |
| Read and download log files | | | | | yes | | yes |
| See the status | | | | | | yes | yes |
| Change the settings, the name and the logo | | | | | | | yes |

## Common setups

| You want somebody to | Give |
|---|---|
| Pack parcels and enter tracking numbers | Manage orders. It also allows refunds, see below |
| Answer questions of customers about their orders | See orders |
| Look after products and stock | Manage products |
| Run the shop from day to day | Manage products and Manage orders |
| Help customers who cannot sign in | Manage users |
| Only read the audit, for example for a yearly check | Audit |
| Find out why something fails | API errors, Log files and Status |
| Stand in for you | Administrator |

**Shipping and paying back are one permission.** Whoever can enter a tracking number can also start a refund. Every refund is in the audit, with the
person who started it. If you want to separate the two, see [Add a permission of your own](#add-a-permission-of-your-own).

## Give and take permissions

1. The person needs an account first. They register like a customer.
2. Open **Administration > Users**, look for them by name and choose "Permissions".
3. Tick what they need, and save.

Every permission has a row with its name and a sentence about what it allows. When you tick one, those that it includes are ticked too. When you
untick one, those that include it are unticked, because they would give it back.

Only administrators can do this. It counts from the next click of the person, without a new sign-in. The menu may show the old state until they load
the page again.

Give people only what they need. If a password is stolen one day, less can happen with it.

## The first administrator, and the last one

**The first account** of a new installation gets "Administrator", because somebody has to be able to give the first permissions. Until it exists,
the sign-in page shows a form for it, and nobody can register. Whoever opens the page first can fill it in, so do it before others can reach the
site.

**The last administrator stays.** LetsShop refuses to take the permission from them, to disable them or to delete them. Otherwise nobody could give
permissions any more. Have at least two administrators, so that one is left when the other is ill or has forgotten the password.

**If nobody can sign in as administrator any more,** somebody with access to the server runs the command `accounts make-admin` with the user name of
an account. This account is an administrator from then on, see [Command line](Command-Line.md#when-no-administrator-is-left).

## Check that it works

Sign in as the person, or ask them. The administration opens with the first page that they can use, and its menu has only the pages from the table
above. With the demo data there is an account for each kind of work, so you can look at each menu.

## In detail

### How a request is checked

![A request needs a session and the permission of its address; some have a rule of their own](diagrams/permission-check.png)

Each address names the one permission that it needs. Who holds it, directly or through another one, gets in. The menu only hides what somebody
cannot open. The server decides, and it decides again at every request.

| Answer | Meaning |
|---|---|
| 401 | There is no session, or it has ended. The page asks for a sign-in |
| 403 | You are signed in, and you may not do this |

**Rules of their own.** Some addresses also look at the thing. An order that is not paid cannot be shipped, whoever asks, and the answer is 409. An
order of somebody else answers 404 on the pages of the customers, as if it did not exist.

A request that changes something also gets 403 when it comes from a page of another website, whatever the person may do.

### What the addresses need

| Method and path | Permission |
|---|---|
| Products, brands, types, delivery methods and the basket, outside `/api/admin` | none, also without an account |
| `/api/orders`, `/api/addresses`, `/api/customers/me/export` | `Public`, for the own ones |
| Everything below `/api/admin/products`, `/api/admin/pictures`, `/api/admin/brands`, `/api/admin/product-types`, `/api/admin/delivery-methods` | `CatalogAdmin` |
| GET `/api/admin/overview`, `/api/admin/orders`, `/api/admin/orders/{id}` | `OrderReader` |
| POST `/api/admin/orders/{id}/ship`, `/deliver`, `/cancel`, `/notes`; PUT `/api/admin/orders/{id}/tracking` | `OrderAdmin` |
| POST `/api/admin/orders/{id}/refunds`, `/sync` | `OrderAdmin` |
| GET `/api/admin/refunds`, `/api/admin/disputes` | `OrderAdmin` |
| GET `/api/account/users`, `/api/account/permissions` | `UserReader` |
| PUT `/api/account/users/{id}/disabled`, POST `/api/account/users/{id}/reset-link`, DELETE `/api/account/users/{id}` | `UserAdmin` |
| PUT `/api/account/users/{id}/permissions` | `SuperAdmin` |
| GET `/api/administration/audit`, and everything below it | `AuditReader` |
| GET `/api/administration/api-errors`, and everything below it | `ErrorAuditReader` |
| GET `/api/administration/log-files`, and everything below it | `LogFilesReader` |
| GET `/api/administration/status` | `StatusReader` |
| GET, PUT `/api/administration/settings`; PUT, DELETE `/api/administration/settings/logo` | `SuperAdmin` |

GET `/api/account/me` tells the pages what the person holds, with everything that is included. GET `/api/account/permissions` lists all permissions,
each with what it includes. PUT `/api/account/users/{id}/permissions` replaces the whole list of an account. What another one of the list includes
is not stored.

### Whose accounts "Manage users" reaches

Only those that hold nothing but "Basic access". For all others it takes an administrator. Whoever makes a link for a new password can use it and
sign in as that person. With a link for an administrator, somebody with "Manage users" could become one.

### How fast a change applies

The server reads the permissions from the database at every request, so a change counts at the next one, on every server. The shop has no
connections that stay open, so nothing keeps an old state.

### What is written down

The audit has an entry for each permission that was given or taken, with the account that did it. It also has the changes of products, stock and
delivery methods, and what was done with orders and refunds. An entry names an order by its number and never holds the name or the address of a
customer.

### Add a permission of your own

For example `DiscountAdmin`, for somebody who looks after discount codes. It takes three steps in the source code.

1. **The value**, in `Backend/Common/Authorization/Permission.cs`, with a comment that says what it allows. Its place in the enum is its place in
   lists. Nothing else depends on it.

   ```csharp
   /// <summary>The page Discounts: codes that make an order cheaper.</summary>
   DiscountAdmin,
   ```

2. **Its line in the table of what includes what**, in `Backend/Common/Authorization/PermissionTree.cs`. Name only those that it includes directly.
   They can be any of the others. `SuperAdmin` has no line, because it includes the new one by itself.

   ```csharp
   [Permission.DiscountAdmin] = [Permission.Public],
   ```

3. **Its name and its sentence** for the page Users, in `Frontend/src/app/core/permissions.ts`.

   ```ts
   DiscountAdmin: {
     group: 'Shop',
     name: 'Manage discounts',
     text: 'Edit the codes that make an order cheaper.',
   },
   ```

Then name it where it is needed:

```csharp
[Authorize(nameof(Permission.DiscountAdmin))]
```

A page of its own is one more entry in `Frontend/src/app/layout/navigation.ts`, with its permission. Its route names the same one.

The rest follows: the row on the page Users, the check of every request, the answer of GET `/api/account/permissions` and the entries in the audit.
The database needs no migration, because it holds the names as text. A test fails when a permission has no name or no sentence for the page Users.
Another one compares every address with a list of what it needs, so add new addresses there.

**Mistakes stop the start**, each with a sentence that says what to do: a value without a line in the table, permissions that include each other in
a circle, or a line for `SuperAdmin`.

**Renaming or removing one** takes it away from everybody who holds it, because the database still has the old name. A name that LetsShop does not
know gives nothing, and the log has one warning about it. When you rename one, change the stored names in a migration of the same version.
