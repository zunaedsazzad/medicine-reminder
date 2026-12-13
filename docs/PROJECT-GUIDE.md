# MedicineReminder — Project Guide

A map of this project for someone new to .NET. Written 2026-09-29, after the
restructure and the first database models landed.

**Contents**

1. [The mental model](#1-the-mental-model)
2. [Project structure, file by file](#2-project-structure-file-by-file)
3. [.NET ideas you will keep bumping into](#3-net-ideas-you-will-keep-bumping-into)
4. [The database design](#4-the-database-design)
5. [Where the database file actually lives](#5-where-the-database-file-actually-lives)
6. [How to look inside your tables](#6-how-to-look-inside-your-tables)
7. [Command cheat sheet](#7-command-cheat-sheet)
8. [Known gaps and traps](#8-known-gaps-and-traps)

---

## 1. The mental model

### What .NET MAUI is

You write **one** C# codebase. MAUI compiles it into a real Android app, and
could also produce iOS/Windows/Mac apps from the same code. Right now this
project only targets Android.

> **Analogy.** MAUI is a translator who speaks Android, iOS and Windows. You
> brief the translator once, in C#, and they deliver your message to each
> platform in that platform's own language. `Platforms/` is where you slip the
> translator a platform-specific note when the generic message isn't enough.

### What *this* app is, specifically

Unusual setup, worth being clear-eyed about: **your entire user interface is a
web page.** `Resources/Raw/landing.html` is a complete, self-contained
HTML/CSS/JS app — the Bangla text, the layout, the speak-aloud buttons, the
animations, all of it. The C# side currently does exactly one thing: open a
`WebView` (an embedded browser with no address bar) and point it at that file.

```
┌─────────────────────────────────────┐
│  Android app (C# / MAUI)            │
│  ┌───────────────────────────────┐  │
│  │  WebView                      │  │
│  │  ┌─────────────────────────┐  │  │
│  │  │  landing.html           │  │  │
│  │  │  ← your actual UI       │  │  │
│  │  └─────────────────────────┘  │  │
│  └───────────────────────────────┘  │
│                                     │
│  SQLite database  ← NOT connected   │
│                     to the HTML yet │
└─────────────────────────────────────┘
```

That last line is the single most important fact about the project today. The
database exists and works. The UI exists and works. **They have never spoken to
each other.** The medicine list you see on screen still comes from a hardcoded
JavaScript object inside the HTML.

---

## 2. Project structure, file by file

```
MedicineReminder/
│
├── MedicineReminder.sln          ← the binder
├── MedicineReminder.csproj       ← the recipe
├── .gitignore
│
├── MauiProgram.cs                ← ignition + wiring panel
├── App.xaml / App.xaml.cs        ← app-wide styles, creates the window
├── AppShell.xaml / .cs           ← navigation skeleton
│
├── Models/                       ← shape of your data
│   ├── Medicine.cs
│   ├── DoseSchedule.cs
│   ├── DoseLog.cs
│   ├── Shift.cs
│   └── DoseStatus.cs
│
├── Data/                         ← talking to the database
│   ├── AppDbContext.cs
│   └── DatabaseBootstrapper.cs
│
├── Services/                     ← (empty) business logic goes here
├── Views/                        ← screens
│   └── MainPage.xaml / .cs
│
├── Resources/                    ← things compiled INTO the app
│   ├── Raw/landing.html          ← your UI. ships in the APK
│   ├── Fonts/, Images/
│   ├── Colors.xaml, Styles.xaml
│   └── appicon.svg
│
├── Platforms/Android/            ← Android-only plumbing
│   ├── AndroidManifest.xml       ← permissions, app metadata
│   ├── MainActivity.cs           ← Android's entry point
│   └── MainApplication.cs
│
├── design/                       ← reference only, NOT shipped
├── docs/                         ← this file
├── scripts/pull-db.sh            ← copy the DB off the device (§6)
│
├── bin/  obj/                    ← generated. never edit, never commit
└── .idea/                        ← Rider's settings. ignored by git
```

### The two files that confuse everyone first

**`MedicineReminder.csproj`** — the project file. If you've used Node, this is
your `package.json` *plus* your build config, written in XML.

> **Analogy.** A recipe card. The top half (`<PropertyGroup>`) is the settings —
> oven temperature, serving size, which country's measurements to use. The
> bottom half (`<ItemGroup>`) is the ingredients list — which NuGet packages to
> fetch, which images to embed.

The lines that matter most in yours:

| Line | Meaning |
|---|---|
| `<TargetFramework>net10.0-android</TargetFramework>` | Build for .NET 10, Android only |
| `<Nullable>enable</Nullable>` | Warn me before a null crashes the app |
| `<ImplicitUsings>enable</ImplicitUsings>` | Auto-import common namespaces so files stay short |
| `<ApplicationId>com.companyname.medicinereminder</ApplicationId>` | Android's unique app ID. **You should change this** before publishing |
| `<MauiAsset Include="Resources\Raw\**" .../>` | Everything under `Resources/Raw/` gets packed into the APK |
| `<PackageReference ... />` | A NuGet dependency (NuGet ≈ npm) |

**`MedicineReminder.sln`** — the solution file. A container listing which
projects belong together.

> **Analogy.** A ring binder. Right now it holds one document (your app). Later
> you might add a second — a test project, say — and the binder keeps them
> together so `dotnet build` handles both at once.

You will basically never edit `.sln` by hand.

### `MauiProgram.cs` — the most important file in the app

This runs once, at launch, before anything is on screen.

> **Analogy.** The manager who opens the restaurant each morning: turns the
> lights on, stocks the pantry, unlocks the door. Nothing can happen until this
> finishes.

Reading [`MauiProgram.cs`](../MauiProgram.cs) top to bottom:

```csharp
var builder = MauiApp.CreateBuilder();       // get an empty app under construction
builder.UseMauiApp<App>()                    // "App is the root class"
       .ConfigureFonts(...);                 // register font files by nickname

builder.Services.AddDbContextFactory<AppDbContext>(...);  // stock the pantry
builder.Services.AddTransient<MainPage>();                // stock the pantry

var app = builder.Build();                   // construction done, lock it in
DatabaseBootstrapper.InitializeAsync(...)    // create DB tables if missing
    .GetAwaiter().GetResult();
return app;                                  // hand the finished app to Android
```

`builder.Services` is the **dependency injection container** — see §3.

### `App.xaml` / `AppShell.xaml` / `Views/MainPage.xaml`

Three layers, outermost first:

| File | Role | Analogy |
|---|---|---|
| `App.xaml` | App-wide colors & styles; creates the window | The building |
| `AppShell.xaml` | Navigation structure (tabs, flyout menu, routes) | The hallways and doors |
| `Views/MainPage.xaml` | One actual screen | A room |

Your `AppShell` currently declares exactly one route pointing at `MainPage`, and
`Shell.FlyoutBehavior="Disabled"` turns off the hamburger menu. When you add a
second screen (an "add medicine" form), it gets registered here.

### `bin/` and `obj/`

Generated by the compiler. `obj/` is scratch work; `bin/` holds the finished
`.apk`.

> **Analogy.** `obj/` is the sawdust and offcuts on the workshop floor. `bin/`
> is the finished furniture. You sweep the floor without a second thought — and
> in fact, deleting both folders is the standard fix when a build goes weird.

Both are in `.gitignore`. **Never commit them, never edit them.**

---

## 3. .NET ideas you will keep bumping into

### Namespaces

```csharp
namespace MedicineReminder.Models;
```

> **Analogy.** A postal address for your code. Two classes can both be called
> `Medicine` as long as they live at different addresses.

The convention — not enforced, but universally expected — is that the namespace
mirrors the folder path. `Models/Medicine.cs` → `MedicineReminder.Models`. When
you move a file between folders, **update its namespace to match**, and fix the
`using` lines in files that referenced it.

`using MedicineReminder.Models;` at the top of a file means "when I write
`Medicine`, look in that namespace." It's an import.

### `partial` classes — why XAML comes in pairs

Every screen is two files:

- `MainPage.xaml` — what it looks like (XML)
- `MainPage.xaml.cs` — what it does (C#), called the **code-behind**

Both declare `public partial class MainPage`. `partial` means "this class is
split across multiple files; compiler, staple them together."

> **Analogy.** A form printed on two sheets. Sheet one is the layout, sheet two
> is the logic. `partial` is the staple.

The compiler auto-generates a *third*, hidden piece from your XAML, containing
`InitializeComponent()` — the method that actually builds the UI objects. That's
why every code-behind constructor calls it first, and why deleting that call
gives you a blank screen.

### Dependency injection

> **Analogy.** A well-stocked pantry. Instead of each chef going out to buy
> their own tomatoes, someone stocks the pantry at opening time and every chef
> just takes what they need. Chefs don't know or care where tomatoes come from —
> which means you can swap the supplier without retraining the kitchen.

In `MauiProgram.cs` you **stock** the pantry:

```csharp
builder.Services.AddDbContextFactory<AppDbContext>(...);
builder.Services.AddTransient<MainPage>();
```

Elsewhere you **take** from it, by listing what you need as constructor
parameters. Nobody calls `new MainPage(...)` by hand — MAUI looks at the
constructor, sees the parameter, grabs it from the container, and passes it in:

```csharp
public partial class MainPage : ContentPage
{
    readonly IDbContextFactory<AppDbContext> _dbFactory;

    public MainPage(IDbContextFactory<AppDbContext> dbFactory)  // ← auto-supplied
    {
        InitializeComponent();
        _dbFactory = dbFactory;
    }
}
```

The three stocking verbs:

| Method | Meaning | Analogy |
|---|---|---|
| `AddSingleton<T>` | One instance, shared app-wide, forever | The single espresso machine |
| `AddTransient<T>` | A brand-new one every time | A fresh napkin per customer |
| `AddScoped<T>` | One per "scope" | Mostly a web-server idea; rarely useful in mobile |

### `async` / `await`

Anything that touches disk, network or database is `async`, so the UI doesn't
freeze while it waits.

> **Analogy.** Ordering at a café. Synchronous = standing frozen at the counter
> until your coffee is ready, blocking the queue. Asynchronous = taking a buzzer
> and sitting down; the barista buzzes you when it's done, and the queue keeps
> moving.

Three rules that cover 95% of cases:

1. If a method calls something with `await`, it must be marked `async`.
2. An `async` method returns `Task` (nothing) or `Task<T>` (a value) instead of
   `void` / `T`.
3. Convention: name them `DoThingAsync`.

`.GetAwaiter().GetResult()` — which you'll see in `MauiProgram.cs` — is the
opposite: it *forcibly waits*, freezing the thread. It's normally a mistake, but
it's correct there because app startup genuinely must finish before the UI
appears.

### `null!` and `?`

With `<Nullable>enable</Nullable>`, the compiler tracks which things can be null:

```csharp
public string Name { get; set; } = string.Empty;  // never null
public string? DoseText { get; set; }             // ? = might be null
public Medicine Medicine { get; set; } = null!;   // ! = "trust me"
```

`null!` is you overriding the compiler. In `DoseSchedule.Medicine` it's
justified: the property really is null the instant you construct the object, but
EF Core fills it in before you ever read it. The `!` says "I know it looks null,
I've checked, stop warning me."

> Use `!` sparingly. Each one is a promise you've made to the compiler that it
> can no longer verify.

---

## 4. The database design

### What EF Core is

C# thinks in **objects**. SQLite thinks in **tables and rows**. Entity Framework
Core sits between them.

> **Analogy.** An interpreter at a meeting between two people with no common
> language. You say `db.Medicines.Where(m => !m.IsArchived).ToListAsync()`; the
> interpreter turns it into `SELECT * FROM Medicines WHERE IsArchived = 0`,
> collects the rows, and hands you back C# objects.

Two pieces in this project:

- **Entities** — `Models/*.cs`. Plain C# classes; one class ↔ one table.
- **DbContext** — [`Data/AppDbContext.cs`](../Data/AppDbContext.cs). The session
  you open to run queries.

> **Analogy for DbContext.** A librarian. You walk up, ask for what you need, get
> it, and leave. You don't move into the library. Contexts are meant to be
> short-lived — open, use, dispose.

### Why three tables instead of one

This is the central design decision, so it's worth understanding rather than
accepting.

Your HTML prototype has a flat list:

```javascript
morning: [ { id: 'metformin-am', name: 'মেটফরমিন ৫০০', status: 'taken' } ],
night:   [ { id: 'metformin-pm', name: 'মেটফরমিন ৫০০', status: 'pending' } ]
```

Two bugs are baked into that shape:

1. **মেটফরমিন appears twice**, as if it were two different drugs. Rename it and
   you must remember to rename both. Stop taking it and you must delete both.
2. **`status: 'taken'` has no date.** Taken *when*? It was true yesterday
   morning. Tomorrow it must reset. A field on the medicine itself can never
   express "taken on the 29th but not the 30th" — and the moment you want a
   history ("did I take my pills last week?"), the data simply isn't there.

So the data splits three ways:

> **Analogy: a phone alarm clock.**
>
> | Table | Alarm equivalent |
> |---|---|
> | **Medicine** | The ringtone — one file, named once |
> | **DoseSchedule** | An alarm set for 8:30am, repeating daily |
> | **DoseLog** | "On Tuesday I hit dismiss at 8:34" |
>
> One ringtone can be used by several alarms. Each alarm generates a new diary
> entry every day it fires. Nobody would store "I dismissed it" *on the ringtone
> file* — that's exactly the mistake the flat prototype makes.

```
Medicine  ──1:many──▶  DoseSchedule  ──1:many──▶  DoseLog
"what drug"            "when to take it"          "what happened, on which day"

মেটফরমিন ৫০০    ┬──▶  08:30, সকাল       ──▶  29 Sep → Taken
                │                            30 Sep → Taken
                └──▶  21:00, রাত        ──▶  29 Sep → Missed
```

Now: renaming মেটফরমিন is one edit. Stopping it deletes one row. And "taken" is
attached to a *date*, where it belongs.

### The tables

**`Medicines`** — [Medicine.cs](../Models/Medicine.cs)

| Column | Type | Notes |
|---|---|---|
| `Id` | int | Primary key, auto-assigned by SQLite |
| `Name` | string | `"ওমিপ্রাজল ২০"` |
| `DoseText` | string? | `"১টি ট্যাবলেট, খাবারের পরে"` — display only |
| `StartDate` | DateOnly | First day it applies |
| `EndDate` | DateOnly? | `null` = ongoing |
| `IsArchived` | bool | Hide without deleting, so history survives |
| `CreatedAt` | DateTimeOffset | |

**`DoseSchedules`** — [DoseSchedule.cs](../Models/DoseSchedule.cs)

| Column | Type | Notes |
|---|---|---|
| `Id` | int | |
| `MedicineId` | int | Foreign key → `Medicines.Id` |
| `TimeOfDay` | TimeOnly | `08:30`. A clock time with no date |
| `Shift` | enum | Morning / Noon / Night — which section it's listed under |
| `IsReminderEnabled` | bool | |

**`DoseLogs`** — [DoseLog.cs](../Models/DoseLog.cs)

| Column | Type | Notes |
|---|---|---|
| `Id` | int | |
| `DoseScheduleId` | int | Foreign key → `DoseSchedules.Id` |
| `Date` | DateOnly | The day the dose was **scheduled** for |
| `Status` | enum | Taken / Skipped / Missed |
| `RecordedAt` | DateTimeOffset | The moment the user actually tapped |

### The deliberately missing `Pending`

[`DoseStatus`](../Models/DoseStatus.cs) has no `Pending` value. A dose is
pending when **no log row exists for it**.

> **Analogy.** Your diary doesn't contain an entry for every hour saying "nothing
> happened yet." You write an entry when something happens. Blank means nothing
> happened.

The alternative — writing a `Pending` row for every medicine every morning —
means a background job, rows for days the user never opened the app, and a
guaranteed mess if the phone's clock changes. Absence is cleaner.

The tradeoff: "is this dose pending?" becomes a *computed* question (no log +
time hasn't passed) rather than a stored field. That logic belongs in
`Services/` when you write it.

### Two safety rules in the DbContext

Set in [`AppDbContext.OnModelCreating`](../Data/AppDbContext.cs):

**Unique index on `(DoseScheduleId, Date)`.** One log per dose per day, enforced
by the database itself. Double-tap নিয়েছি and the second insert is rejected.

> **Analogy.** A guest list where each name can be crossed off once. The
> bouncer refuses a second crossing-off — you don't have to remember to check.

**Cascade delete.** Deleting a medicine deletes its schedules, which deletes
their logs. Correct here because a schedule is meaningless without its medicine.

> **Analogy.** Demolishing a building takes its rooms with it. There's no such
> thing as a room that outlives the building.

### Verified behaviour

All of the above was tested against real SQLite on 2026-09-29 (in a throwaway
console app, since this project can't run on Linux desktop):

```
--- আজকের ওষুধ ---
[Morning]  08:30  মেটফরমিন ৫০০      taken
[Noon]     14:00  প্যারাসিটামল ৫০০   pending
[Night]    21:00  মেটফরমিন ৫০০      pending

Duplicate log rejected? yes
After deleting মেটফরমিন — schedules left: 1, logs left: 0
```

One medicine, two shifts, per-day status. Exactly the prototype's layout, from
properly structured data.

---

## 5. Where the database file actually lives

### The code that decides

[`Data/DatabaseBootstrapper.cs`](../Data/DatabaseBootstrapper.cs):

```csharp
public static string DatabasePath =>
    Path.Combine(FileSystem.AppDataDirectory, "medicinereminder.db3");
```

`FileSystem.AppDataDirectory` is a MAUI helper that resolves to the right
per-platform folder. On Android that is the app's **private internal storage**.

### The actual path on the device

Verified on the Pixel_8 emulator, 2026-09-29:

```
/data/user/0/com.companyname.medicinereminder/files/medicinereminder.db3
```

You'll also see `/data/data/com.companyname.medicinereminder/files/...` — on a
single-user device these are the same location (`/data/data` is the legacy name;
`/data/user/0` is the multi-user-aware one). Either works with `adb`.

Listing that folder on a real run shows **three** files, not one:

```
-rw------- medicinereminder.db3        4096   ← the database proper
-rw------- medicinereminder.db3-wal   32992   ← pending writes (see §6)
-rw------- medicinereminder.db3-shm   32768   ← shared-memory index
```

That `-wal` sidecar is the single biggest gotcha when you try to inspect the
database — §6 covers why.

This run also confirmed the thing worth confirming: **EF Core initialises
successfully on Android.** The three tables were created by the app itself at
first launch, not by the desktop test.

The `com.companyname.medicinereminder` part is your `<ApplicationId>` from the
csproj. **Change that and the path changes** — and Android treats it as a
completely different app, so the old database becomes unreachable.

### Why there, and what it means

> **Analogy.** A locked drawer in your own office, versus a shelf in the
> building lobby. Internal storage is the locked drawer.

| Property | Consequence |
|---|---|
| Private to your app | No other app can read it. No permissions needed to use it |
| Survives app updates | Users keep their medicine list when you ship v2 |
| **Deleted on uninstall** | And on "Clear Storage" in Android settings |
| Not user-visible | Won't show up in a file manager or Google Drive backup by default |

That third row is the one to plan for. There is no backup today — uninstall the
app and every medicine and every day of history is gone. Worth adding an
export-to-file feature before real people depend on this.

### On other platforms

Not relevant yet (you're Android-only), but for reference:

| Platform | `FileSystem.AppDataDirectory` |
|---|---|
| Android | `/data/user/0/<package>/files` |
| iOS | `.../Library/` inside the app sandbox |
| Windows | `C:\Users\<you>\AppData\Local\Packages\<id>\LocalState` |

---

## 6. How to look inside your tables

Everything in this section was run against your actual Pixel_8 emulator on
2026-09-29, so the commands are known-good rather than plausible.

### Two traps that waste an afternoon

Most tutorials on this are out of date. Both of these will bite you:

**Trap 1 — there is no `sqlite3` on the device.**

```
$ adb shell run-as com.companyname.medicinereminder sqlite3 ...
run-as: exec failed for sqlite3: No such file or directory
```

Older Android builds shipped a `sqlite3` binary you could run over `adb shell`.
Modern ones (your emulator is Android 17) do not. Every blog post telling you to
do this is describing a device you don't have. **You must copy the database to
your laptop and query it there.**

Confusingly, there *is* a `sqlite3` at `~/Android/Sdk/platform-tools/sqlite3` —
but that one runs on **your Linux machine**, not on the phone.

**Trap 2 — copying just the `.db3` file gives you an empty database.**

SQLite runs in **WAL mode** (Write-Ahead Logging). Instead of writing changes
straight into the main file, it appends them to a sidecar `-wal` file and folds
them in later. Look at the real sizes on your device:

```
medicinereminder.db3        4096 bytes   ← almost empty!
medicinereminder.db3-wal   32992 bytes   ← your actual tables are in here
medicinereminder.db3-shm   32768 bytes   ← shared-memory index
```

So the obvious command silently lies to you:

```bash
# pulled only the .db3 ...
$ sqlite3 naive.db3 ".tables"
                    # ← nothing. no tables. but no error either.
```

> **Analogy.** A restaurant where orders are jotted on a notepad by the till and
> only copied into the ledger at closing time. Photocopy the ledger at 3pm and
> it looks like nobody ate all day. You need the notepad too.

**You must copy all three files together.**

### Method 1 — the script (recommended)

Because of the above, there's a script in the repo that does it correctly:

```bash
./scripts/pull-db.sh
```

```
  pulled medicinereminder.db3         4096 bytes
  pulled medicinereminder.db3-wal    32992 bytes
  pulled medicinereminder.db3-shm    32768 bytes

Wrote ./medicinereminder.db3
```

Then query it on your machine:

```bash
sqlite3 medicinereminder.db3 ".tables"
# DoseLogs  DoseSchedules  Medicines

sqlite3 medicinereminder.db3 -header -column "SELECT * FROM Medicines;"
sqlite3 medicinereminder.db3 ".schema DoseLogs"
```

It needs a **Debug** build installed. `run-as` refuses to touch Release builds —
an Android security feature, not a bug.

### Method 2 — by hand, if you want to know what the script does

```bash
export PATH="$PATH:$HOME/Android/Sdk/platform-tools"   # add to ~/.bashrc
P=com.companyname.medicinereminder

adb devices        # confirm something is attached

for ext in "" "-wal" "-shm"; do
  adb exec-out "run-as $P cat /data/user/0/$P/files/medicinereminder.db3$ext" \
      > "medicinereminder.db3$ext"
done
```

Three details that matter:

- **`run-as`** runs the command as your app's own user account — the only
  account allowed into that folder. Plain `adb pull` fails outright:
  ```
  adb: error: failed to stat remote object '...': Permission denied
  ```
- **`exec-out`, not `shell`.** `adb shell` can mangle binary data in transit;
  `exec-out` is a clean binary pipe. On a database file that corruption is
  silent until something fails to parse.
- **The `for` loop** is what handles the WAL problem from Trap 2.

### Method 3 — a GUI, if you'd rather click than type SQL

```bash
sudo apt install sqlitebrowser
./scripts/pull-db.sh
sqlitebrowser medicinereminder.db3
```

**DB Browser for SQLite** gives you a spreadsheet view of each table, a
"Database Structure" tree, and a query tab. Good for browsing; the CLI is faster
for a specific question.

Remember it's a **copy** — edits don't travel back to the phone.

### Method 4 — skip the device entirely

For checking a model change, don't rebuild an APK. Compile the same model files
into a throwaway console app that targets plain `net10.0` and runs on Linux
directly — seconds instead of minutes.

```bash
mkdir /tmp/dbtest && cd /tmp/dbtest && dotnet new console
```

Then edit its `.csproj` to link your real files rather than copying them:

```xml
<PropertyGroup>
  <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
</PropertyGroup>
<ItemGroup>
  <Compile Include="Program.cs" />
  <Compile Include="/home/zunaed/Desktop/aaa/MedicineReminder/Models/*.cs" />
  <Compile Include="/home/zunaed/Desktop/aaa/MedicineReminder/Data/AppDbContext.cs" />
</ItemGroup>
<ItemGroup>
  <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.12" />
</ItemGroup>
```

Note it links `AppDbContext.cs` but **not** `DatabaseBootstrapper.cs` — that one
uses MAUI's `FileSystem`, which doesn't exist outside a MAUI app. This is
exactly how the models were verified before the app was ever deployed.

### Making EF Core show its SQL

To stop EF feeling like magic, have it print every query it generates. In
`MauiProgram.cs`:

```csharp
options.UseSqlite($"Data Source={DatabaseBootstrapper.DatabasePath}")
       .LogTo(msg => System.Diagnostics.Debug.WriteLine(msg), LogLevel.Information);
```

Then watch with `adb logcat`. Worth switching on for an afternoon — seeing your
LINQ turn into real `SELECT` statements is the fastest way to build intuition
for what EF is doing on your behalf.

---

## 7. Command cheat sheet

```bash
# ── Building ────────────────────────────────────────────────
dotnet build                      # compile
dotnet build -v q --nologo        # quiet: errors and warnings only
dotnet clean                      # delete bin/obj when a build goes weird

# ── Running on the emulator ────────────────────────────────
~/Android/Sdk/emulator/emulator -list-avds        # you have: Pixel_8
~/Android/Sdk/emulator/emulator -avd Pixel_8 &    # boot it (takes ~1 min)
adb devices                       # confirm it appeared
adb wait-for-device               # block until it's up

dotnet build -t:Run               # build + install + launch
dotnet build -t:Install           # build + install, don't launch

# No -f flag needed: this project has exactly one TargetFramework.

# ── Inspecting the running app ─────────────────────────────
./scripts/pull-db.sh              # copy the database to your laptop
adb exec-out screencap -p > shot.png                    # screenshot
adb shell am force-stop com.companyname.medicinereminder
adb uninstall com.companyname.medicinereminder   # wipes the database too

# Launch by name without knowing the activity (MAUI mangles activity names
# into things like crc641d536f0f64c7b50a.MainActivity, so don't guess):
adb shell monkey -p com.companyname.medicinereminder \
    -c android.intent.category.LAUNCHER 1

# ── Logs ────────────────────────────────────────────────────
adb logcat -c                                 # clear old logs first
adb logcat | grep -i medicinereminder         # watch your app
adb logcat *:E                                # errors only, all apps
adb logcat -d | grep -iE "AndroidRuntime|FATAL"   # did it crash?

# Harmless noise you can ignore in logcat:
#   "open_from_bundles: failed to load bundled assembly X.dll"
# That's the runtime trying a fast path, missing, and falling back. Normal.

# ── Packages ────────────────────────────────────────────────
dotnet add package <Name>         # add a NuGet dependency
dotnet list package               # what's installed
dotnet list package --outdated    # what could be updated

# ── Git ─────────────────────────────────────────────────────
git status
git log --oneline
git diff
git revert <commit>               # safely undo a past commit
```

---

## 8. Known gaps and traps

### `EnsureCreated` cannot upgrade a schema

[`DatabaseBootstrapper`](../Data/DatabaseBootstrapper.cs) calls
`EnsureCreatedAsync()`. It creates the tables *if the file doesn't exist* — and
does nothing at all if it does.

**So if you add a property to `Medicine` tomorrow, the existing table will not
gain that column, and the app will crash on the next query.** The fix during
development is to uninstall and reinstall:

```bash
adb uninstall com.companyname.medicinereminder
```

> **Analogy.** `EnsureCreated` builds a house from blueprints, once. It has no
> concept of renovation — it only ever checks whether a house is standing.

Before real users have data worth keeping, switch to **EF Core migrations**,
which keep a numbered logbook of schema changes and can upgrade an existing
database in place. Migrations against an Android-only project are fiddly to set
up, which is exactly why it's deferred.

### The UI and the database are not connected

Stated in §1 but repeating because it's the main thing: `landing.html` still
renders from its hardcoded `MEDICINES` JavaScript object. Nothing you put in
SQLite will appear on screen yet.

You can watch this happen. Run the app and it cheerfully shows ওমিপ্রাজল ২০,
মেটফরমিন ৫০০ and প্যারাসিটামল ৫০০. Then pull the database:

```bash
$ ./scripts/pull-db.sh
$ sqlite3 medicinereminder.db3 "SELECT COUNT(*) FROM Medicines;"
0
```

Three medicines on screen, zero in the database. They are two completely
separate worlds that happen to be shipped in the same APK.

Two ways forward, and it's a real fork:

| Option | What it means | Cost |
|---|---|---|
| **Keep the HTML UI** | C# reads the DB, serialises to JSON, injects it via `WebView.EvaluateJavaScriptAsync`. JS calls back to C# when নিয়েছি is tapped | Your beautiful prototype survives untouched. But you're maintaining a JS↔C# bridge, and native things (notifications, alarms) still need C# anyway |
| **Rebuild in XAML** | The HTML becomes design reference in `design/`; screens become real MAUI controls | Much more .NET to learn, and re-doing work that's already done. But everything after that is easier — no bridge, native perf, real notifications |

Worth deciding before building more features, because it determines whether
`Services/` fills up with JSON-bridge code or with ViewModels.

### No backup

Uninstall = total data loss (§5). An "export to JSON file" feature is cheap
insurance.

### Placeholder app identity

`<ApplicationId>com.companyname.medicinereminder</ApplicationId>` is the
template default. Change it to something yours before publishing — and change it
*early*, since it's also the database path.

### Nothing in `Services/` yet

The folder is empty on purpose. Logic that isn't a data shape and isn't a screen
goes here: "which doses are due today", "mark this one taken", "schedule a
notification". Keeping it out of the code-behind is what stops `MainPage.xaml.cs`
becoming a 2000-line file.
