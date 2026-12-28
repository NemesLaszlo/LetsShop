# Backend

ASP.NET Core on .NET 10. The rules of the repository are in `../AGENTS.md`; this file has the patterns of the code. All commands run in `Backend/`.

```bash
git submodule update --init                    # once, after cloning
dotnet run --project LetsShop                  # http://localhost:5200, in Development with /swagger
dotnet build LetsShop.slnx -c Release          # 0 warnings in our projects
dotnet test LetsShop.slnx -c Release
dotnet format LetsShop.slnx --verify-no-changes --exclude submodules/
```

The tests with the category `Live` need real servers; `LetsShop.Tests/Live/compose.yaml` starts them and tells how to run the tests.

## Projects

| Project | What |
|---|---|
| `LetsShop/` | The host. `Program.cs` puts the parts together, `Controllers/` has `/api/app`, and `Startup/` has what only the start needs: what to run (`StartupInfo`, `InitFlag`), the checks of the settings (`SettingsCheck`), the answers to errors (`ErrorAnswers`), the description of the API (`OpenApiSetup`), the hint for multi-node installations (`MultiNodeAdvice`) and the reason of a failed start (`StartFailure`) |
| `Common/` | What every feature uses: error codes, permissions, the settings of the shop, currencies, reading of settings, and contracts between features. No project of ours below it |
| `Database/` | `AppDb` with all tables, a class and a folder of migrations for each engine |
| `Services.App/` | The application itself: `IAppService` (start time, instance, version, database, folder), `IAppInitService` (what is done once at the start), health checks, claims of scheduled jobs, the job that cleans up, the audit |
| `Services.FileStorage/` | `IFileStore`: files in a folder or in one of six other stores, with the packages of [Cloud.File.Storage.Manager](https://github.com/NemesLaszlo/Cloud.File.Storage.Manager) |
| `Services.Email/` | `IEmailSender`: mail over SMTP. The mails that wait, the job that sends them, and the texts of those about orders |
| `Services.Catalog/` | Products, their stock and pictures, brands and types |
| `Services.Baskets/` | The baskets of accounts and visitors |
| `Services.Orders/` | Addresses, delivery methods, the checkout, orders with their history and refunds |
| `Services.Payments/` | Whether and how the shop takes payments, Stripe, the simulated payment, refunds, disputes, the overview |
| `Services.DemoData/` | Invented products, a customer and orders |
| `LetsShop.StripeStandIn/` | A program for tests that behaves like Stripe. It is never published |
| `submodules/` | CommonLibraries. Never edit it here |

Catalog, Baskets, Orders, Payments and DemoData stand on each other in this order. A feature uses those before it and never one behind it: what
Orders need from Payments is an interface in `Common/Services/Payments/`, which Payments implements.

## Folders of a project

The namespace is the folder. One class in a file.

| Folder | What |
|---|---|
| the project itself | `Startup.cs` and `I<Name>DbContext.cs`, nothing else |
| `Controllers/` | One for each area, `<Area>Controller.cs`; those for administrators `Admin<Area>Controller.cs` |
| `Models/<Area>/` | The tables, with their enums next to them |
| `Models/<Area>/DTOs/` | What goes over the wire |
| `Services/<Area>/` | The work, `I<Name>Service.cs` next to `<Name>Service.cs`. A file `<Area>Registration.cs` registers it, and `Startup.cs` calls that |
| `Settings/`, `Jobs/` | Classes of `appsettings.json`, and scheduled jobs |

A project with one area leaves the area out. Contracts between features are in `Common/`, in folders with the same names. A folder never has the
name of a class or a library that its project uses: inside the namespace, `Stripe` or `Basket` would then mean the folder.

## A new feature

1. Create the project: a folder `Services.<Name>/` with a copy of `Services.App/Services.App.csproj`, then
   `dotnet sln LetsShop.slnx add Services.<Name>`. The build settings and the namespace come from `Directory.Build.props`.
2. Reference it twice, with `dotnet add <project> reference Services.<Name>`: from `Database`, which has its tables, and from `LetsShop`, which starts it.
3. Write in it, in the [folders](#folders-of-a-project) above, the tables, `I<Name>DbContext : IDbContext` with a `DbSet` for each, and `Startup.cs` with
   `Add<Name><TDb>() where TDb : I<Name>DbContext`, which registers `AddScoped<I<Name>DbContext>(s => s.GetRequiredService<TDb>())`.
   The build tells MVC about the controllers.
4. Add the interface and its tables to `Database/AppDb.cs`, and one line to `LetsShop/Program.cs`.
5. Run `dotnet build`, which `dotnet ef` needs after a new project. Then create the migrations for all four engines, see
   [A changed table](#a-changed-table).
6. New settings: a comment above each value in `LetsShop/appsettings.json`, and a check that `LetsShop/Startup/SettingsCheck.cs` calls.
   `ReadSection` finds wrong forms, `CheckJob` also a wrong schedule. How a comment looks is under [Settings](#settings).
7. Tests in `LetsShop.Tests/`, see [Tests](#tests). Each endpoint gets a line in `Api/EndpointTests.cs`, a public one also in
   [Public endpoints](#public-endpoints). Then write [the API](#the-api) again.

## Patterns

- **Tables** derive from `DbModel<T>` and set their lengths and indexes themselves. The key is a `Guid`, `= Guid.CreateVersion7()`, with
  `builder.Property(e => e.Id).ValueGeneratedNever()`: otherwise EF Core takes a new row that is found through a relation for an old one.
- **Checks in the database:** `builder.ToTable(t => t.HasCheckConstraint("CK_Products_Stock", "[Stock] >= 0"))`, with the columns in `[ ]` on all
  engines: `AppDb` writes the marks of each one. They are the last line of defense, and a request should never get that far.
- **Enums** are stored by name. Give the column a length; a test compares it with the names.
- **Times** are UTC. `AppDb` cuts them to microseconds and gives them back as UTC, so browsers get a `Z`.
- **DTOs** are named `<Entity>DTO`, `Create<Entity>DTO`, `Query<Entity>DTO`. Entities never leave a controller. Copy with `Convert` of CommonLibraries or by hand.
- **Permissions:** an endpoint names the one it needs, `[Authorize(nameof(Permission.OrderAdmin))]`, or has `[AllowAnonymous]`. `Permission` says what
  each allows and how to add one, `PermissionTree` which ones include others. Never ask for a role.
- **Limits for callers:** `[EnableRateLimiting(RateLimits.NewOrder)]` on what costs something: goods, a request to Stripe, a row for a visitor.
  `LetsShop/RequestLimits.cs` has the numbers.
- **Errors:** `throw Errors.NotFound("There is no such product.")`. Every error has the same body, also a 404 for an unknown address below `/api`.
  A new code goes to the end of `ErrorCode`.
- **Unique rows:** save them with `db.TrySaveAsync(isTaken, ...)`, outside a transaction. False means that somebody else has the row. It looks for that
  row, because each engine reports a refused insert differently, and tries again when there is none: MySQL also ends inserts that only wait for each
  other. A refused insert is not logged as an error (`AppDbFactory`).
- **Two transactions that wait for each other:** the database ends one of them, and that one can do all of its work again. `ex.IsDeadlock()` and
  `ex.IsForeignKeyViolation()` recognize it on every engine. A `catch (DbException)` does not: EF Core puts a deadlock into an
  `InvalidOperationException`. `CatalogNameService.DeleteAsync` shows it for a transaction, `db.SaveDespiteDeadlocksAsync(...)` does it for one save.
- **Text from people:** `[PlainText]` next to the length refuses characters such as the one with the number 0, which PostgreSQL does not store.
- **Texts that the database orders or searches:** a column of its own in lower case with `UseCollation(ExactCollation)`, as `Product.SearchName` in
  `AppDb`. With the usual collations, each engine has its own order, and some of them find "cafe" in "Café".
- **Changes that two servers can make at once:** `ExecuteUpdateAsync` with the old state in the condition, then check the number of rows.
  A rule about several rows, such as eight pictures for a product, first changes the row they belong to: others then wait until the commit.
- **Order of the locks:** a transaction takes the rows that it needs in this order, so that no two transactions wait for each other: the basket, an
  order that exists, the products by their ids, the counter of the order numbers, then the rows that it adds. A new order is one of those, because
  nobody else can have it yet. Whoever needs only one of them, such as the stock step of an administrator, fits in anyway. Several products only
  through `ProductStock`, which sorts them.
- **Transactions:** `await using var transaction = await db.BeginAsync(cancelToken)`. It is the same on every engine: a request that has waited for a row
  goes on with what is there then.
- **Changing an order that exists:** put the old state into the condition of the update. When a rule needs more than that, begin with
  `db.LockOrderAsync(orderId, ...)`, which makes all others wait who change this order, and look after it.
- **The state of an order** is changed by `IOrderStateService` and nobody else. Each change has the old state in its condition, and only the request that
  has changed the row writes the history, the mails and the audit and gives the goods back. So they come back once, whoever cancels at the same moment.
- **Canceling an order:** call `IOrderPaymentService.CloseUnpaidAsync`, never `IOrderStateService.CancelAsync`. The payment is asked first, because the
  customer may just have paid. `ExpiredOrderService` does it when the time to pay is over, and tries again after an hour when it could not.
- **What a person has to look at:** `IOrderAttentionService.SetAsync(orderId, text, ...)`. The text stays on the order until an administrator clears it with a
  note, and the seller gets a mail. The same text is written once while it is open. No customer sees it, so it can say what is wrong.
- **Changing a basket:** a transaction begins with `db.UseAsync(basketId, ...)`, which makes all other changes of this basket wait. It comes before the
  rows of products and orders, see above. False means that the basket is gone: look for it again. The saved addresses of an account use the same row,
  because an account has no other one here.
- **Whose basket:** `IBasketService` takes the account, or null for a visitor, whose key it reads from the cookie. The first request after the login
  adds the visitor's basket to that of the account (`IBasketMergeService`), so the login knows nothing about it. Only the hash of the key is in the table.
- **Placing an order:** `CheckoutService` looks for an order of this checkout, before and after each refusal, so a request that is sent twice gets the
  same order. `OrderPlacementService` is the transaction: the row of the basket lets one checkout of an account through at a time, prices come from
  the database, and `TakeStockAsync` has the price and the stock in its condition. Nothing slow is in it, and nobody asks Stripe there.
- **What every visitor sees** comes through `ICatalogCacheService.GetAsync` and is at most 60 seconds old. Whoever changes the catalog calls `ClearAsync`
  after the commit. Pages of administrators, baskets and the checkout read the database. The shop also works while the cache is away.
- **What administrators change** gets a line with `IShopAuditService.Add`, before the last `SaveChangesAsync` of the transaction. A request that changes
  nothing writes none.
- **Scheduled jobs:** an `IHostedJob` of CommonLibraries runs on every server. Its `Run` calls `IJobRunService.RunOnceAsync`, which lets one server
  work in each interval. Only a job whose rows have a claim of their own, such as the mails, does without. The first claim makes the row of the job. A run whose server dies is not repeated, so a job looks for everything that is left, not for "since the last run".
- **Old rows:** register an `ICleanUpService`. The job `CleanUp` calls all of them four times a day.
- **Files:** `IFileStore.SaveAsync` returns the key for the database. A stored file never changes. Files that go together, such as the sizes of
  a picture, get a folder of their own and names from the caller; `DeleteFolderAsync` deletes them all, also when it is repeated. Controllers check who may see it and then
  `return await this.SendFileAsync(files, key, contentType, cancelToken)`. The content type is found out by us, never taken from the uploader.
  When the store does not answer, `IFileStore` throws the error 503 `FileStoreUnavailable`, also for a delete.
- **Files without a row:** the store cannot take part in a transaction. So a `PictureCleanUp` names the folder before an upload begins, and the
  transaction that adds the picture deletes it. Removing a picture adds one. The clean-up deletes the folders that are left, so nobody has to look for them.
- **Pictures** go through `IPictureProcessor` before they are stored. It paints them anew, so nothing hidden in a file reaches the store. They are for
  everybody and never change, so `SendPublicFileAsync` lets browsers keep them for a year.
- **Settings of the shop:** take `IOptionsMonitor<ShopSettings>` and read `CurrentValue` each time, never once at the start: administrators
  will be able to change some of them while the shop runs. The file itself is read only at the start. The rules for a value are attributes on its property.
- **Trying again:** `Retries.WaitAfter(failed)` has the waits for everything that another server refused.
- **Payments:** only `IPaymentModeService` knows whether there are keys. Ask it, not the settings.
- **Money:** a whole number in the smallest unit, `long`. `Money.DigitsOf(currency)` says where the decimal point goes,
  and `Money.Format` writes an amount for people.
- **Mail about an order:** call `IShopMailService` in the transaction of the change; without one it throws. The mail waits in `OutboxEmails` until the job
  `SendEmails` sends it, so a change that is rolled back sends none. A new text is a method there, written once with `MailText`, which makes the text
  and the HTML of it. Links come from `MailLinks`, never from the request. The mails to the seller hold nothing about the customer.
- **Other mail:** a mail with a link that signs in or sets a password never waits in the database, where others could read it. Send it at once with
  `IEmailSender`. `IsEnabled` is false without a mail server, and every page that needs mail has another way then.
- **Readiness:** `AddReadyCheck` only for what a server can do nothing without, which is the database. Everything else that servers share is
  added with `AddOptionalReadyCheck`: if it took a server out, it would take all of them out at once.
- **Comments** say why, and what goes wrong otherwise. A warning in the log says what is wrong, what can happen and what to do.
- **`Program.cs`** has three methods. `Main` reads the command line and decides what to run. `createApp` registers the services, each with one short
  line above it. `initApp` does what comes before the first request, and adds the middleware. Which parts run is said by the flags of `StartupInfo`: a command
  needs none of them. A helper that only the start needs is a class in `Startup/`.
- **Start:** a failure before the first request ends in one line, `The application cannot start: ...`, and the exit code 1. The stack trace is in the log
  at the level `Debug`. What is done once at the start belongs in `AppInitService`, unless it belongs to a project above `Services.App`.
- **Time** comes from `TimeProvider`, so tests can move it.

## Settings

`appsettings.json` is the guide for administrators: they can set everything up without any other page.

- Above a section: what it is for. Above a value, in one to three lines: what it does, what it accepts, and an example when the form is not obvious.
- A choice has the line `Options:` and then every value on a line of its own, `// - Redis: what it does and when to take it`, with `(default)` behind one
  of them.
- `NOTE:` is for a condition, `WARNING:` for something that breaks or is unsafe. Where to find a value in the portal of a provider is in the wiki.
- What a multi-node installation needs is said at the value: the same on every node, shared by all nodes, or one for each node.
- The order: `ConnectionStrings`, `CacheSettings`, `FileStorage`, `HttpSettings`, `Swagger`, `Serilog`, `UseDetailedExceptions`, and then the features.
- A relative path starts at the folder of the application, wherever it is started from.
- A settings class of ours has a line in the test `Every_property_of_a_settings_class_is_in_the_file`.
- Choices are names, not numbers. Secrets are empty. The class of the settings repeats the default and the unit.
- The file has the form that an update writes: no empty lines, one value or entry in each line. Tests check this, the comments and the choices.

## A changed table

Each engine has migrations of its own. Give them the same name:

```bash
dotnet tool restore
for engine in Sqlite Postgres SqlServer MySql; do
  dotnet ef migrations add <Name> --context ${engine}Db --output-dir Migrations/$engine --project Database
done
```

A test fails when an engine has no migration for the latest tables.

The application migrates its database at the start. The same and more by command, with the settings of the application or with `--db-type` and
`--db-connection-string`; `--help` behind each command explains it:

```bash
dotnet run --project LetsShop -- database migrations list      # which ones are applied
dotnet run --project LetsShop -- database migrations migrate   # to the latest, or to --name; also back
dotnet run --project LetsShop -- database migrations script    # the SQL, for somebody who has to approve it
dotnet run --project LetsShop -- database copy                 # to another database, also of another engine
dotnet run --project LetsShop -- database clear                # deletes all rows
dotnet run --project LetsShop -- database populate             # random rows for load tests
```

`populate` makes random numbers, which the checks of the shop refuse, so it ends with an error here. For a full shop, use the demo data. `clear`
also deletes the counters of the orders. The next start makes them again, so restart the shop after it.

## The API

`openapi.json` describes it, and the frontend makes its types from that file. After a change of a controller or a DTO:

```bash
LETSSHOP_WRITE_OPENAPI=1 dotnet test LetsShop.slnx --filter FullyQualifiedName~OpenApiTests
```

Without the variable, the same test fails when the file is old.

## Tests

- `Infrastructure/TestApp` is one server in the process of the test, on SQLite. Most tests need no more.
- `Harness/ApiCalls` sends requests: `client.CallAsync<T>(method, path, body)` for one that has to succeed, and `client.TryAsync(...)`, which returns
  `200` or `409 NameTaken`.
- `Harness/TestShop` is a shop on any engine with as many servers as a test starts, for what two of them do at once.
  `[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]` runs a class on all four engines.
- `TestLogin.SignIn(client, accountId, Permission.OrderAdmin)` signs somebody in.
- `Harness/TestMails` writes mails and sends them to `SmtpStandIn`, a mail server in the process of the test.
- `Baskets/TestBrowser` is a browser with the key of a basket. `BasketTests.atOnceAsync` shows how two requests meet at the same moment without luck:
  the test holds the row until all of them wait for it.
- `Orders/OrderShop` is a shop with two servers and stand-ins for payments, names and the clock, and `Orders/TestBuyer` a customer with a basket.
  `OrderShop.WhileAsync` lets requests run into a change that is not committed yet.
- `Harness/TestRows` has valid rows, and `Harness/StandIns/` a stand-in for each contract in `Common/`.
- `await shop.CrashPoints.DieAtAsync(point, () => client.CallAsync(...))` lets a server die where the code calls `ICrashPointService.ReachedAsync(point)`.
  Another server then goes on. The dead request fails in the end, and this is the only way to send one that does not count against the test.
  `DoAt(point, action)` lets something happen there instead, while the transaction is open. `TestCrashPoints.BeforeTransaction` and `BeforeCommit` are
  in every transaction, without a call in the code.
- `Orders/AdminOrderSpeedTests` measures the lists of the administrators with 100,000 orders. It runs only with `LETSSHOP_SPEED_TESTS=1`.
- A key in a test is an obvious fake, such as `sk_test_fake`. Never a real one, not even for test mode.

## Public endpoints

Every controller needs a login (`MapControllers().RequireAuthorization()`). These do not, and a test compares this list with the application:

| Address | Why |
|---|---|
| `/api/app` | Name, version, currency, countries and links of the shop, and the publishable key: the pages need them before the login |
| `/api/products`, `/api/products/{id:guid}` | The shop window |
| `/api/brands`, `/api/product-types` | The filter of the shop window |
| `/api/pictures/{id:guid}/{size:int}` | The pictures of the products |
| `/api/delivery-methods` | Visitors see what shipping costs before they make an account |
| `/api/basket`, `/api/basket/items`, `/api/basket/items/{productId:guid}` | A visitor fills a basket before the login. It belongs to a cookie, and changing it has a limit for each address |
| `/api/webhooks/stripe` | Stripe has no account here. Its signature is checked instead |
| `/health/live` | For the platform: the process answers |
| `/health/ready` | For the platform: 200 while the database answers. A cache or file store that is away is `Degraded` in the body, and still 200. 503 during a shutdown. It names no reason; that is in the log |
| `/api/{**rest}` | The error for an unknown address |
| `/health/{**rest}` | The same |

With a built frontend in `LetsShop/wwwroot/Frontend`, its files and its page for unknown paths are public too. `/openapi` and `/swagger` exist
only with `Swagger:Enabled`, which is on in Development.
