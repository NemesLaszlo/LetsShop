# Frontend

The Angular application of LetsShop: Angular 22, Angular Material, TypeScript 6 in strict mode. The rules of the repository are in
[../AGENTS.md](../AGENTS.md). This file says how the code here is written.

## Commands

Node `^24.15` or `>=26`. Run them in this folder.

| Command                                | What                                                                                                                                                      |
| -------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `npm ci`                               | installs the packages of the lock file                                                                                                                    |
| `npm start`                            | development server on http://localhost:4220; `/api` goes to http://localhost:5200 (`proxy.conf.json`). Another port: `npm start -- --port 4230`           |
| `npm run start:server`                 | the same with the data of the server on http://localhost:5200 instead of the demo data. For a build: `npm run build -- --configuration production,server` |
| `npm run build`                        | production build in `dist/`; it must not print a warning                                                                                                  |
| `npm run api`                          | writes the client in `src/app/services/api/generated/` from `../Backend/openapi.json`                                                                     |
| `npm run api:check`                    | the same, and fails when that changed anything                                                                                                            |
| `npm test`                             | unit tests (Vitest, `src/**/*.spec.ts`)                                                                                                                   |
| `npm run lint`, `npm run format:check` | ESLint without a single warning, Prettier (`npm run format` writes)                                                                                       |
| `npm run e2e`                          | Playwright against `dist/`, so **build first**. It uses port 4221; the variable `PORT` changes it for a second run at the same time                       |
| `npm run screenshots`                  | every page in light and dark; the folder is in `SCREENSHOTS`, default `test-results/screenshots`                                                          |

Playwright needs its browser once: `npx playwright install chromium`.

## Where things are

The application is moving to a layout with one folder for each component. The shop and what it uses are there already:

| Folder in `src/app/` | What                                                                                                                     |
| -------------------- | ------------------------------------------------------------------------------------------------------------------------ |
| `components/<area>/` | the pages of an area. Its main page lies directly in it, every other component in a folder of its own                    |
| `components/common/` | components that more than one area uses                                                                                  |
| `services/api/`      | `ApiService`, which sends, and a class with the calls of each area. `generated/` is the client that `npm run api` writes |
| `services/api/demo/` | the demo classes, `demo.providers.ts`, which names them, and in `data/` what they answer with                            |
| `services/app/`      | the state of the whole application                                                                                       |
| `services/<name>/`   | everything else that holds state or does work                                                                            |
| `pipes/`, `helpers/` | pipes; plain functions, named after what they do                                                                         |
| `constants/`         | addresses, texts and lists                                                                                               |
| `scss/`              | `colors.scss` with all colors, `dialog.scss` with the look of dialogs and sheets                                         |

The rest is still in the old layout and moves area by area:

| Folder in `src/app/` | What                                                                                                                                 |
| -------------------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| `api/`               | for each area an abstract class with its types, its class for the server in `server/`, its demo class in `demo/`, and `providers.ts` |
| `core/`              | one of each: name of the application, session, permissions, guards, errors, Stripe's script, theme                                   |
| `layout/`            | the frame with bar, drawer and footer, the frame of the administration, the frame of the pages without a login                       |
| `shared/`            | parts that more than one feature uses                                                                                                |
| `features/`          | the pages, one folder for each feature, with its `routes.ts`                                                                         |

A new component has its HTML and its styles in files of their own: `<name>.component.ts`, `.html`, `.scss`. `ng generate` makes these names.
Between folders, import with the alias, such as `@components/` or `@services/`; inside a folder with `./`. ESLint keeps the borders: an area
does not import from another one, and only `services/api/` uses the generated client and the demo data.

Each area has its own demo data and its own browser tests, so that several people can work at the same time. The
folders of `features/admin/` are features of their own in this sense:

| Feature                                      | Pages                                          | Demo data in `api/demo/`      | Browser tests in `e2e/`                                    |
| -------------------------------------------- | ---------------------------------------------- | ----------------------------- | ---------------------------------------------------------- |
| `components/shop/`                           | list, product                                  | in `services/api/demo/`       | `shop/`                                                    |
| `basket/`                                    | basket                                         | `basket.ts`                   | `basket/`                                                  |
| `checkout/`                                  | checkout, payment                              | `checkout.ts`                 | `checkout/`                                                |
| `orders/`                                    | own orders, one order                          | `orders.ts`                   | `orders/`                                                  |
| `account/`                                   | login, registration, account                   | `account.ts`, `own-data.ts`   | `account/account.spec.ts`                                  |
| `account/addresses/`                         | the addresses on the account page              | `addresses.ts`                | `account/addresses.spec.ts`                                |
| `admin/overview/`                            | overview                                       | `admin/overview.ts`           | `admin/overview.spec.ts`                                   |
| `admin/orders/`, `admin/money/`              | orders; refunds and disputes                   | `admin/orders.ts`             | `admin/orders.spec.ts`, `admin/money.spec.ts`              |
| `admin/products/`, `admin/brands-and-types/` | products; brands and types                     | `admin/catalog.ts`            | `admin/products.spec.ts`, `admin/brands-and-types.spec.ts` |
| `admin/delivery-methods/`                    | delivery methods                               | `admin/delivery-methods.ts`   | `admin/delivery-methods.spec.ts`                           |
| `admin/users/`                               | users                                          | `admin/users.ts`, `people.ts` | `account/users.spec.ts`                                    |
| `admin/administration/`                      | audit, API errors, log files, status, settings | none yet                      | `administration/`                                          |

The name, the logo and the start page are in `core/app-info.ts` and nowhere else, except the `<title>` in `index.html`.
`src/app/scss/colors.scss` has the colors, `src/styles.scss` the Material theme and the few global classes.

## Patterns

- Standalone components with `inject()`, `input()`, `output()` and signals. There is no zone.js: a value that the page shows is a signal.
- Data for a page comes from `rxResource`. A `hasValue()` check comes before every `value()`, which throws after an error.
  `lastValue(resource)` keeps the old list on the page while the next one loads.
- Every page has a `title` in its route and one `<h1>`, which is there from the start, because the focus goes to it. A page with a name of
  its own, such as a product, calls `PageTitleService.set`. Filters, page numbers and tabs live in the address, so that a reload and the back
  button work. `components/shop/shop-filter.ts` shows how a list does it: one function reads the address and takes nonsense as the default,
  another one writes a change and goes back to the first page.
- Addresses come from `constants/links.ts` when more than one place leads there. A test checks that each has a route.
- What the frame has to know about a page is in the `data` of its route (`PageData` in `core/current-page.ts`): the pages above it for the
  breadcrumbs, and whether the search is hidden.
- Forms are Signal Forms: `form(model, rules, { submission: submission(send) })` with `[formRoot]`. `submission` puts the errors of
  the server at their fields and the others into `<app-form-error>`. Afterwards the same values can be sent again.
- Pages see one kind of error, `AppError` (`core/http/app-error.ts`). The interceptor makes it out of every failed request and ends the
  session after a 401. Show it with `<app-page-status>` or `ToastService.failed(error)`; do not write `catch` blocks that show their own text.
  The texts are in `core/http/error-texts.ts`, one for each `ErrorCode` of the server; the compiler asks for a missing one.
- A click that changes something is one `async` method: ask, send, tell, reload. A signal such as `isAdding` ignores a second click until
  the answer is there. Forms do not need it. The basket page still uses `OneAtATime`.
- When a button disappears with what it did, such as "Remove", the page calls `PageFocusService.focusPage()`. Otherwise the keyboard starts again
  at the top of the document.
- Ids that the browser makes come from `newId()`. `crypto.randomUUID` is missing without HTTPS.
- Only `Session` leads somewhere after the end of a session: to the shop after signing out and after deleting the account, to the login
  when the server ends it. Return addresses go through `safeReturnUrl`, so that a link cannot lead to another site.

### Money

An amount is a whole number in the smallest unit of the currency, everywhere: 1099 is $10.99, and 1099 is ¥1,099. The server says which
currency the shop has and how many digits it has (0, 2 or 3).

- Show it with the pipe `money`. Read what somebody typed with `<app-money-field>` and the rule `amount`.
- Never divide by 100 and never use `parseFloat`. `MoneyService.parse` works on the text, so nothing is rounded.
- The server adds up a basket and an order. The pages show its numbers and do not calculate a total.

### Payments

`<app-payment-form [order] [(busy)] (changed)>` in `shared/payment-form/` is the only place where somebody pays. The last step of the
checkout and the page of an unpaid order use it. It shows the form of Stripe, two buttons while payments are simulated, or why the order
cannot be paid now.

- **The browser never says "paid".** After every try the form calls `refreshPayment`, the server asks Stripe, and the page shows the order
  that comes back. What Stripe's script answers, and what the address says after a return from a bank, does not count.
- Without an answer of the server, the form is gone and "Check again" is there, so nobody pays twice. `busy` stays true meanwhile; a page
  then does not offer to cancel the order.
- `OrderWrongStatus`, `PaymentInProgress` and `AmountTooSmall` mean that the order has changed. The form loads it again.
- `StripeLoader` loads the script from js.stripe.com, and only this form uses it. A browser test fails when another page asks for the
  script. Nothing else imports `@stripe/stripe-js` for more than its types.
- After a return from a bank, the address has a secret of the payment. `OrderPage` takes it out, and `returnUrlOf` keeps it out of the login.

### Checkout

`features/checkout/checkout.ts` holds the steps before the payment. One page shows them all, each at its own address
(`/checkout/delivery`), and nobody can open a step before the ones above it are answered.

- The `checkoutId` is what keeps one order from being placed twice. It stays the same after an error and a reload. There is a new one only when an
  order came back or the server says `CheckoutUsed`. Do not make a new one anywhere else.
- When the server refuses the order, addresses, delivery methods, basket and settings are loaded again, and the page shows what has changed.
- The answers are kept with `keepDraft` (`core/drafts.ts`): in the session storage, for one user, until somebody signs out.
- "Back to the basket" at the payment cancels the order and puts its products back (`OrderAgain`).

### Permissions

The signed-in user has a list of permissions, which already holds those that another one includes. **The tree is only on the server.**
`core/permissions.ts` has the names; `Session.has('OrderAdmin')` asks for one.

| Permission                                                          | Pages and buttons                                       |
| ------------------------------------------------------------------- | ------------------------------------------------------- |
| `CatalogAdmin`                                                      | Products, Brands, Types, Delivery methods               |
| `OrderReader`                                                       | Overview, Orders                                        |
| `OrderAdmin`                                                        | Refunds, Disputes, and the buttons that change an order |
| `UserReader`, `UserAdmin`                                           | Users; the buttons that change an account               |
| `AuditReader`, `ErrorAuditReader`, `LogFilesReader`, `StatusReader` | Audit, API errors, Log files, Status                    |
| `SuperAdmin`                                                        | Settings, and the permissions of others                 |

- A route asks with `canActivate: [needs('OrderReader')]`. Without the permission, the page "You may not open this" is there instead.
- The menu shows only what somebody may open, and "Manage the shop" leads to the first page of it (`AdminMenu` in `layout/admin-menu.ts`).
- A button that needs more than its page is left out with `@if (session.has('OrderAdmin'))`, not disabled.
- This only keeps people from what would not work. The server checks every request.

To add a permission: add the name to `core/permissions.ts` when the server has it, use it in the route and in the entry of
`layout/navigation.ts`, and add it to the table in `features/admin/menu.spec.ts`, which compares the menu with the routes. For the demo,
add it to `tree` in `api/demo/people.ts` and give it to somebody there.

## Add a page

1. Write the component in `components/<area>/`, with one `<h1>`. The pages that are only planned show `StubPage`; replace it in the route.
2. Add its route with a `title` to `app.routes.ts`, or to the `routes.ts` of its folder in `features/` while the area is still there.
3. A page of the administration needs `needs(…)` in its route and an entry in `adminNavigation` with the same permission.
4. An icon that only this feature uses goes to `provideIcons({ … })` in its `routes.ts`, one for everybody to `shared/icons.ts`.
5. Add the page to the list in the browser test of the feature. It is then checked and photographed at all sizes.
6. Run `npm run build`, `npm run e2e` and `npm run screenshots`, and look at the pictures.

## Add an area of data

1. Write `services/api/<name>-api.service.ts`: the types, and a class whose methods return an `Observable`. They send requests of the
   generated client: `this.apiService.send(productsGetRequest({ path: { id } }))`. The functions are in
   `services/api/generated/@angular/common.gen.ts`. Do not write an address or a type of the server by hand.
2. Write `services/api/demo/demo-<name>-api.service.ts`. Its class `implements Pick<ProductsApiService, keyof ProductsApiService>`, so the
   build fails when a call is missing, and answers with `answerData(…)`, so that a test can let it fail.
3. Name the demo class in `services/api/demo/demo.providers.ts`. The server needs no entry.
4. Inject the class of step 1 in the page.

The older areas have an abstract class in `api/`. Their classes for the server are named in `api/providers.ts`, their demo classes in
`demo.providers.ts`, and both of the administration in `api/admin/providers.ts`.

What these classes convert, so that no page has to:

- **Pages.** The server skips a number of items, the pages count from 1: `part(query)` and `toPage(…)` in `convert.ts`.
- **Dates.** They arrive as text and leave as `Date`. The compiler refuses a text where the page expects a date.
- **What is missing.** The description of the API says "may be missing" for every value that can be null. The pages only know null.
- **Errors.** Nothing to do: the interceptor makes the `AppError`.
- **A file to upload** needs `...formDataBodySerializer`, as in `addPicture`. Without it, the generated function sends JSON.

### When the API changes

`npm run api` after a change of `Backend/openapi.json`. The compiler then shows what no longer fits: a field that is gone, a new state of
an order, a new error without a text. `npm run api:check` fails when somebody forgot it.

The `overrides` in `package.json` are for the generator, which asks for versions of three packages with known vulnerabilities. Remove them
when a newer generator does not need them any more.

## Shared parts

| Part                                                                                                          | Use                                                                                                                              |
| ------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------- |
| `<app-product-card [product] [first]>`                                                                        | a product in a list. `first` for those that are visible at once, so that their pictures load first                               |
| `<app-product-picture [pictureId] [alt] [sizes]>`                                                             | a picture in its square, or a drawn box when there is none                                                                       |
| `<app-quantity [name] [value] [max] (changed)>`                                                               | fewer, number, more. It only reports; the page passes the new `value`                                                            |
| `BasketService`                                                                                               | the basket, once for the whole application. `add(product, quantity)` is what every "Add to basket" button does, with its message |
| `<app-order-totals [subtotal] [delivery] [total] [refunded]>`, `<app-order-status [status]>`                  | the sums and the state of an order                                                                                               |
| `<table appCards label="…">` with `cardTable` in `imports`                                                    | a table that becomes cards on a phone. The top of `shared/card-table.ts` shows how                                               |
| `<app-paginator [page] [pageSize] [total]>`                                                                   | changes `?page=` by itself, and is hidden when everything fits on one page                                                       |
| `<app-order-summary [items] [subtotal] [delivery]>`                                                           | products and sums. `folded`: only the total until it is opened. `linked`: names lead to the products                             |
| `OrderAgain.run(order)`                                                                                       | puts the products of an order into the basket and leads there                                                                    |
| `<app-address [address]>`, `<app-address-fields [fields]>`                                                    | an address as on a parcel; its fields, with `addressRules` and `toPostalAddress` in `address-form.ts`                            |
| `<app-notice [tone]>`                                                                                         | a short text in a box, next to what it is about                                                                                  |
| `<mat-radio-button class="choice-row">`                                                                       | a choice with more than one line, as a row that can be pressed anywhere                                                          |
| `matButton="filled"`                                                                                          | the one main action of a view. Others are `outlined` or plain. Add the class `danger` when something is deleted                  |
| `<app-submit-button [busy]="form().submitting()">`                                                            | sends a form; it cannot be pressed twice and keeps the focus. `danger` for deleting                                              |
| `<app-text-field>`, `<app-number-field>`, `<app-money-field>`, `<app-select-field>`, `<app-date-range-field>` | a labeled field with its error text: `label`, `[field]`, and `hint`                                                              |
| `DialogService.confirm({ title, text, confirm, danger })`                                                     | asks before something is lost; resolves to `true` or `false`                                                                     |
| `DialogService.open(Component, formDialog)`                                                                   | opens a dialog, gives its result; ESLint refuses `MatDialog`. `formDialog`: one with fields, fills a phone                       |
| `stayOpenWhile(() => busy())`                                                                                 | in the constructor of a dialog that saves: only a result closes it meanwhile, not even the back button                           |
| `DialogService.openSheet(Component, { label, from, data })`                                                   | something that comes from the edge of the screen, such as the menu or the filters on a phone                                     |
| `ToastService.done(text)`, `ToastService.failed(error)`                                                       | a short message. A success disappears, an error stays until it is closed                                                         |
| `<app-page-status [of]="resource">`                                                                           | loading, offline, not found, no permission and error with "Try again". It shows nothing when there is data                       |
| `<app-empty-state heading text icon>`                                                                         | an empty state, with a button inside when there is something to do                                                               |
| `<app-tab-bar label [tabs] [selected]>`                                                                       | tabs in the query parameter `tab`; `tabOrFirst` reads it                                                                         |
| `<app-avatar [name]>`, `<app-badge [count]>`                                                                  | the first letter of a name; a number that wants attention                                                                        |
| `<button mat-menu-item appChoice [chosen]>`                                                                   | one of several choices in a menu, with a check mark                                                                              |
| `<mat-icon svgIcon="name">`                                                                                   | an icon from the list in `shared/icons.ts`, or from the `routes.ts` of the feature                                               |

The breadcrumbs, the title of the window and the focus after a change of the page belong to the frame. A page does nothing for them.

## Look

- Gray surfaces, orange only for the main action and small marks. No other colors, decoration or banners. The products bring the color.
- Colors come from the tokens `--mat-sys-*` and `--app-*`, never as a value in a component. Each has a light and a dark side.
- Layouts start at 360 pixels and grow with `min-width` at 720, 1000 and 1280 pixels (`services/screen/screen.service.ts` has the same numbers). Nothing
  scrolls sideways.
- Everything that can be pressed is at least 44 x 44 pixels, and nothing needs a mouse over it. The theme does this for the Material parts,
  and the browser tests measure it. Links inside a sentence are the exception.
- A page with something at the bottom edge takes its height from `--app-visible-height`, not from `100dvh`: the on-screen keyboard of a
  phone does not change the latter.
- The main action of a phone page without fields can stay at its lower edge: the class `bottom-bar`, as in the basket. Messages and the focus
  then keep clear of it (`--app-bottom-bar` in `styles.scss`).
- Leave room in narrow parts. Other systems have wider letters, and a text that just fits here is cut off there.
- The provider buttons on the sign-in page follow the rules of Microsoft and Google: their logo (`public/sign-in/`), text and colors.
- An optional field says "(optional)" in its label. Required ones have no mark.
- No controls of the browser: use the shared fields.
- American spelling. Say what happened and what to do next. Pictures are drawn, never photos of people.

## Demo data

`src/environments/environment.ts` loads the demo classes before the start, and the configuration `server` takes `environment.server.ts`, which
has none. They are a file of their own in the build, so the budget of the first download measures only the application. For the pages of the
administration, `DEMO_DATA` in `angular.json` still chooses between `api/demo/admin/` and `api/server/admin/`; that works only while
`package.json` says `"sideEffects": false`. The demo data is the default at the moment, **also in the production build**. The accounts and
the page Users come from the demo data in both cases, because the server does not have them yet.

Any password works for signing in, except `wrong`.
`sessionStorage['letsshop.demo']` changes the behavior (`Scenario` in `services/api/demo/data/scenario.ts`), for example `{"user":"anna","fail":"server"}`,
`{"payments":"Stripe"}`, `{"addresses":10}` or `{"options":{"setupNeeded":true}}`. The browser tests use it through `useScenario` in
`e2e/support/app.ts`.

There is one person for each kind of work, and the user name is the name in lower case:

| Name         | May                                       |
| ------------ | ----------------------------------------- |
| Anna         | buy: a customer with orders and a basket  |
| Mark         | do everything                             |
| Vera         | look after products and delivery methods  |
| Jonas, Priya | change orders; only read them             |
| Tomas        | look after the accounts                   |
| Ines         | read the audit                            |
| Lucas        | read API errors, log files and the status |

The products, brands and pictures are invented. The pictures are drawn in `services/api/demo/data/drawings.ts`.

Rules that the server has to keep:

- The list of products refuses a search outside of 2 to 50 letters and more than 48 on a page. Names are compared in lower case, and products
  of the same price are in the order of their names, also when the highest price comes first.
- `options().setupNeeded`: the sign-in page shows the form for the first administrator instead of the login, and registration is closed.
- The permissions of the signed-in user hold the included ones. Those of an account on the page Users are only what was given.
- An unpaid order holds its goods for 30 minutes. It is canceled then, after ten failed tries, and when the customer places another one.
- The same `checkoutId` gives back its order while that is unpaid and has the same total. Otherwise it is `CheckoutUsed`.
- With `{"payments":"Stripe"}`, only the stand-in of the browser tests can pay (`StripePayment` in `services/api/demo/data/scenario.ts`).
- Every change of the basket answers with the whole basket. After a login, the basket of the visitor is part of that of the account.

## Tests

- A shared part has a unit test, and so has logic with cases. Material parts are used through their harnesses.
- `testPages([...])` checks each page of its list for the heading, errors in the console, sideways scrolling, texts that are cut off,
  accessibility (axe), the size of everything that can be pressed, and room for wider letters, in both themes and at the four sizes:
  360x740, 768x1024 and 1024x768 with touch, 1440x900 with a mouse. `open` shows a menu or a dialog first.
- `e2e/support/checks.spec.ts` proves that each of these checks notices a broken page.
- A page with a form is also tested with `expectReachableWithKeyboard`: the on-screen keyboard leaves half of the screen.
- No test needs the internet, an account or a key. `standInForStripe` answers in place of Stripe. What is typed as the number of the card
  decides how the payment goes (`cards` in `e2e/support/stripe.ts`). The real form in its frame is not tested.
- `picture of …` waits until every picture in the window is there.
- Two rules of axe are switched off while a menu is open (`inMenu` in `e2e/support/pages.ts` says why).
- Look at the screenshots after a visual change. The tests do not see that something is ugly.
