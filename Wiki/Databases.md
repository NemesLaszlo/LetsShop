# Databases

The database holds everything that counts in the shop: products and stock, baskets, orders, payments, accounts and the mails that wait. Only the
pictures are elsewhere, see [Files and mail](Files-and-Mail.md). LetsShop starts with a file of its own and needs no database server. For more, it
works with PostgreSQL, SQL Server and MySQL.

- [Which one to take](#which-one-to-take)
- [Settings](#settings)
- [Set up a database server](#set-up-a-database-server)
- [Check that it works](#check-that-it-works)
- [What usually goes wrong](#what-usually-goes-wrong)
- [What to save](#what-to-save)
- [In detail](#in-detail)

## Which one to take

| | Take it when |
|---|---|
| **SQLite** (default) | LetsShop runs on one server. The database is one file, `database.db`, and nothing has to be installed |
| **PostgreSQL** | you want several servers, or have no database server yet and want one. It is free |
| **SQL Server** or Azure SQL | you have it already |
| **MySQL** | you have it already, version 8.0.16 or newer |

SQLite is enough for a small shop. It lets one write happen at a time, so with many orders at the same moment a database server is the better choice.
You can begin with SQLite and [move later](Command-Line.md#move-to-another-database), also when there are orders already.

Keep the SQLite file on a disk of the computer. On a network share it breaks sooner or later.

## Settings

| Setting | Type | Default | Description |
|---|---|---|---|
| `ConnectionStrings:InternalDbType` | choice | `Sqlite` | `Sqlite`, `MsSql`, `Postgres` or `MySql` |
| `ConnectionStrings:InternalDb` | text | `Data Source=database.db` | Where the database is, and the login. A secret, because the password is in it |
| `ConnectionStrings:Schema` | text | empty | Only PostgreSQL and SQL Server: the schema, a kind of folder for tables. Empty: the usual one, `public` or `dbo` |
| `ConnectionStrings:MySqlServerVersion` | text | `8.4.0` | Only MySQL: the version of the server |

The connection string looks different for each type:

| Type | Connection string |
|---|---|
| `Sqlite` | `Data Source=database.db`. A relative path starts at the folder of LetsShop. In a container, the default is `data/database.db`, in the volume `/app/data` |
| `Postgres` | `Host=localhost;Port=5432;Database=letsshop;Username=...;Password=...` |
| `MsSql` | `Server=localhost,1433;Database=letsshop;User Id=...;Password=...` |
| `MySql` | `Server=localhost;Port=3306;Database=letsshop;User ID=...;Password=...` |

As environment variables:

```
ConnectionStrings__InternalDbType=Postgres
ConnectionStrings__InternalDb=Host=db.example.com;Port=5432;Database=letsshop;Username=letsshop;Password=...
```

They apply after a restart. The data does not move by itself when you change them.

**The currency is not in this list, and still belongs here.** Prices are stored as numbers without a currency. Choose `ShopSettings:Currency` before
the first order, see [Prices and shipping](Orders-and-Stock.md#prices-and-shipping).

## Set up a database server

Do this yourself, or ask whoever looks after the server:

1. Create an empty database, for example `letsshop`. For MySQL, with the character set `utf8mb4`, otherwise it cannot store every name.
2. Create a user for LetsShop only, who may read, write, and create and change tables in this database.
3. Let the computer with LetsShop reach the server, and no others. The names and addresses of your customers are in there.
4. Enter the settings and start LetsShop. It creates its tables.

If the user may not create tables, let somebody else run the SQL that
[`database migrations script`](Command-Line.md#sql-for-somebody-else) shows.

## Check that it works

- Open `/health/ready` behind your address, for example `https://letsshop.example.com/health/ready`. The status 200 means that the database answers.
- The page Administration > Status names the kind of database.
- Restart LetsShop and look at a product or an order from before. In a container, this shows that the data is on a volume and not in the container.

## What usually goes wrong

LetsShop checks the settings before it starts. Its sentences begin with the name of a setting:

| What you see | Why, and what to do |
|---|---|
| `which has no schemas, but ConnectionStrings:Schema is set` | SQLite and MySQL have none. Leave `Schema` empty |
| `but ConnectionStrings:InternalDb cannot be read` | It has the form of another database. Compare it with the examples above |
| `but ConnectionStrings:InternalDb still names a file of SQLite` | The type is set, and the connection string is still the one that LetsShop ships with |
| `The application cannot start:` and a sentence about a connection or a login | The database does not answer or refuses the login. The sentence is what the database says |
| The shop is empty after an update of the container | `/app/data` was no volume, so it was deleted with the old container |
| The shop is empty after you have changed the settings | It is another database. The old one still has the data |

## What to save

A backup is a copy that you can go back to. For the database it is the most important one, because orders cannot be typed in again:

| | How |
|---|---|
| SQLite | stop LetsShop and copy `database.db`, with the files next to it that begin with the same name |
| A database server | with its own tool, such as `pg_dump` for PostgreSQL |

Make it at the same time as that of the [pictures](Files-and-Mail.md#what-to-save). Keep the copy on another computer, and try once whether you can go
back to it. It holds names and addresses, so protect it like the original.

**After going back to an old copy,** the shop does not know the orders that came later. Stripe still has their payments, and nobody else tells you
that somebody has paid and waits for a parcel. Compare the payments in the Stripe Dashboard with your orders from the day of the copy on.

## In detail

### What is in it

[Architecture](Architecture.md#the-data) has a picture of the data and a [list of the tables](Architecture.md#tables). How long things stay:

| What | Kept |
|---|---|
| Orders, with their items, history, refunds and disputes | for good. No button and no job deletes an order |
| Accounts and saved addresses | until the person or an administrator deletes the account |
| Baskets | 30 days after the last use |
| Events of Stripe, without their content | 35 days |
| Mails | the text until the mail is sent, the rest 30 days |

What happens to the orders of a deleted account is on [Orders and stock](Orders-and-Stock.md#deleting-an-account), and why they stay is on
[Security](Security.md#what-the-shop-keeps-about-a-customer).

### Updates

When a new version needs other tables, LetsShop changes them at the start. With several servers, one does it and the others wait. Make a backup before
an update, because an older version may not work with the new tables.

### Several servers

SQLite is a file for one server. Several servers need one of the other three, see [One server and several](Architecture.md#one-server-and-several).

### When the database is away

LetsShop cannot work without it. `/health/ready` answers 503, so a proxy stops sending visitors to this server. When the database is back, LetsShop
goes on without a restart. Payments that came in the meantime are not lost, see
[When something is away](Architecture.md#when-something-is-away).

### The same on four databases

Two orders for the last item, two refunds at the same moment: the database decides, and it has to decide the same way on all four.
[Rules for four databases](Architecture.md#rules-for-four-databases) says how. So `database copy` can take the data from one kind to another as it is.
