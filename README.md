# PathDrift

Two ASP.NET Core (.NET 10) services. **PathDrift.CsvImport** reads path drift CSV files and streams every point over gRPC to **PathDrift.Viewer**, which shows each file and path in a live-updating Blazor table and a 2D plot.

~~~
Data/*.csv ──> PathDrift.CsvImport ──gRPC (client stream)──> PathDrift.Viewer ──> Blazor UI (table + 2D plot)
   (primary: reads and sends)                        (secondary: receives, stores, displays)
~~~

## Running it

**Prerequisites:** Windows 11 x64 and the .NET 10 SDK (`global.json` pins it). The services talk over HTTPS, so trust the .NET development certificate once:

~~~powershell
dotnet dev-certs https --trust
~~~

**Quickest:** from the repo root, run

~~~powershell
.\run.ps1               # builds once, starts both services in their own windows, opens the browser
.\run.ps1 -SenderFirst  # starts the importer first, to watch it retry until the viewer is up
~~~

If PowerShell blocks the script, run `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` once.

**Manually**, in two terminals:

~~~powershell
dotnet run --project src/PathDrift.Viewer --launch-profile https   # https://localhost:7120
dotnet run --project src/PathDrift.CsvImport                       # http://localhost:5283
~~~

Then open https://localhost:7120. The importer sends everything in `src/PathDrift.CsvImport/Data` on startup. To re-import after adding or changing a file:

~~~powershell
Invoke-RestMethod -Method Post http://localhost:5283/import
~~~

**Tests:** `dotnet test` (30 tests). **Style check:** `dotnet format PathDrift.slnx --verify-no-changes`.

## Solution layout

| Project | Role |
| --- | --- |
| `src/PathDrift.Contracts` | The gRPC contract (`Protos/path_ingest.proto`). The only thing the services share. |
| `src/PathDrift.CsvImport` | Primary service: parses CSVs and streams them to the viewer. Folders: `Parsing`, `Importing`, and `Resilience` (a reusable retry policy). |
| `src/PathDrift.Viewer` | Secondary service: gRPC server plus Blazor Server UI in one process. |
| `tests/PathDrift.Tests` | MSTest unit and in-memory integration tests. |

Shared build settings live in `Directory.Build.props`, and every NuGet version lives in `Directory.Packages.props`.

## How it works

- **Contract.** `PathIngest.SendPoints` is a *client-streaming* RPC: the importer streams one file's points in one call, then gets back the number received, so it can verify that nothing was lost. Each point carries its source file name, path ID, index, position (mm) and rotation (degrees).
- **Importer.** `PathDriftCsvParser` reads line by line as an `IAsyncEnumerable`, so files are never held in memory and points go straight onto the stream. `PathImporter` sends one call per file. `StartupImportService` runs it at startup through `UnavailableRetryPolicy`, which retries with exponential backoff only while the viewer is unavailable (other errors would just fail the same way again), so the services can start in any order. `POST /import` re-runs it on demand.
- **Viewer.** `PathIngestService` validates each message and maps it to a non-null `ReceivedPoint`, then commits the whole file at once to the singleton `IPathStore`. The store is keyed by source file, so re-importing a file replaces it rather than duplicating it. The store raises `Changed`, and open pages re-render. The home page shows a tab per file and path, with a 2D plot (`PathPlot`) and a table (`PathPointsTable`).

## Error handling

| Situation | Behaviour |
| --- | --- |
| Malformed CSV row | That file is rejected with the line number and reason. Other files still import. |
| Viewer not running | Startup import retries with backoff. `POST /import` returns 503. |
| Viewer hangs | Each call has a deadline (`Import:CallTimeout`). `POST /import` returns 504. |
| Invalid point (missing fields, mixed sources in one call) | The viewer rejects the call with `InvalidArgument` and stores nothing from it. |
| Stream fails part-way | The call is cancelled and the viewer discards the partial file. |
| Missing or invalid configuration | The app refuses to start, with a validation message. |
| Shutdown or client disconnect | Cancellation tokens flow from the endpoint or host through parsing and gRPC. |

## Configuration (`src/PathDrift.CsvImport/appsettings.json`)

| Key | Default | Meaning |
| --- | --- | --- |
| `Receiver:Address` | `https://localhost:7120` | Viewer's gRPC address. Override with the environment variable `Receiver__Address`. |
| `Import:DataDirectory` | `Data` | Folder scanned for `*.csv`, relative to the app. |
| `Import:MaxAttempts` | `6` | Startup import attempts while the viewer is unavailable. |
| `Import:InitialRetryDelay` | `00:00:01` | First retry delay. It doubles each time. |
| `Import:CallTimeout` | `00:00:30` | Deadline for sending one file. |

## Assumptions

- **CSV format:** comma-separated with a header row, columns found by name (so order and extra columns don't matter), `.` as the decimal separator whatever the machine's locale, and no quoted values or commas inside values (the sample has none, and full CSV quoting would need a third-party library or a lot more code).
- **Every point must arrive,** so a bad row fails its whole file rather than being skipped silently.
- **"Decimal" values are sent as `double`.** Protobuf has no decimal type, and a double's 15 to 17 significant digits exceed the data's ~10.
- **Uncertainty columns are not sent** (the brief marks them as not needed, and they are all zero in the sample). They can be added later as a new protobuf field without breaking clients.
- **A file is the unit of import.** Its file name identifies the source, and the same path ID in two files (for example repeated runs) is kept separately.
- **Points are stored in memory** and lost when the viewer restarts.
- **The 2D plot uses X and Y at equal scale on both axes,** so the shape isn't distorted. Rotations are sent and shown in the table but not plotted.
- Indexes are used for ordering. Gaps and duplicates are not treated as errors.

## Testing

- **Unit tests:** CSV parsing (including the failure paths, cancellation and locale), plot projection maths, store behaviour, and the retry policy (retries, gives up, never retries other errors, and stops waiting when cancelled).
- **In-memory integration tests:** the real viewer hosted with `WebApplicationFactory` and called with a real gRPC client, covering validation and the importer end to end with temporary CSV files. No mocking library is used.
- **Style:** `dotnet format PathDrift.slnx --verify-no-changes` passes against the Microsoft conventions in `.editorconfig`.

## What I'd do with more time

- **Pan and zoom the plot**, so you can explore a long path and inspect small regions closely.
- **Measure and display drift**: compare each point with the path's intended line (for example, a best fit through the scan), then show the deviation per point and summary figures such as maximum and RMS drift, with a labelled plot that makes the sub-millimetre drift visible.
- Watch the data folder (`FileSystemWatcher`) to import changes live. It needs debouncing, and must wait until a file is fully written.
- Tell the viewer when a file is deleted, so its tab is removed.
- Persist received points (`IPathStore` is the seam for a database).
- A configurable bad-row policy (fail the file, or skip rows and report them).
- CI to build and test every push, virtualise the table for large files, and containerise both services.

## Use of AI

I used **Claude (Anthropic)** throughout, as a pair-programming tutor. Coming from Unity, I used it to explain gRPC, protobuf, HTTP/2 and Blazor concepts, to propose designs to discuss, to draft code, and to help debug problems (an untrusted dev certificate, a duplicate-type build error caused by the template's two copies of `ping.proto`, and Windows file ownership blocking a folder move).

I made sure I was familiar with every change before committing it. Whenever I didn't know what something was or why it was there, I asked until it made sense, and I built, ran and tested each step myself.

The product and design decisions were mine. I suggested having the importer send automatically once the viewer is up, rather than a button on the page, which also keeps the dependency one-way from importer to viewer. I decided to support multiple CSV files, with a selectable tab per file and path instead of a Path column. And I set the build order: a working end-to-end slice before any restructuring.

Things I changed in what it produced:

- It first suggested restructuring the template before anything worked. I chose to build a thin end-to-end slice first (one point from CSV to table) and restructure once it worked.
- Its first contract comment said the uncertainty columns were "deliberately not sent" without saying why. I questioned it, and the comment was rewritten to give the reason.
- It described the sample data as one point measured repeatedly. When I plotted it, it was clearly a real path (out from home, a scan along Y, then back), so that description was wrong and was corrected.

No prompt or instruction files (such as `CLAUDE.md`) were created.
