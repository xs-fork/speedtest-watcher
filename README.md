<p align="center">
  <img src="src/SpeedtestWatcher.Web/wwwroot/img/logo.svg" alt="Speedtest Watcher Logo" width="160" />
</p>

# Speedtest Watcher

[![CI](https://github.com/remotesojourner/speedtest-watcher/actions/workflows/ci.yml/badge.svg?branch=main&event=push)](https://github.com/remotesojourner/speedtest-watcher/actions/workflows/ci.yml)
[![Latest Release](https://img.shields.io/github/v/release/remotesojourner/speedtest-watcher?sort=semver&style=flat&logo=github&label=release)](https://github.com/remotesojourner/speedtest-watcher/releases/latest)
[![Latest Beta](https://img.shields.io/github/v/release/remotesojourner/speedtest-watcher?include_prereleases&sort=date&style=flat&logo=github&label=beta&color=orange)](https://github.com/remotesojourner/speedtest-watcher/releases)
[![License: AGPL v3](https://img.shields.io/badge/license-AGPL--v3-blue?style=flat&logo=gnu)](LICENSE)

A self-hosted Blazor Server app that runs internet speed tests on a schedule and keeps the history, so you can see how your connection really performs over time.

---

## Features

- **Scheduled speed tests** — runs tests on a cron schedule with [Ookla Speedtest](https://www.speedtest.net/apps/cli), [LibreSpeed](https://github.com/librespeed/speedtest-cli), [Cloudflare](https://github.com/code-inflation/cfspeedtest) or your own [iperf3](https://iperf.fr/) server. The command-line tools are downloaded automatically, except iperf3 outside Docker, which you install yourself
  - Server choice for Ookla and LibreSpeed: automatic, random from an allow or deny list, or a single pinned server
  - One-off tests against any Ookla or LibreSpeed server, without changing your saved settings
  - iperf3 tests against a server you run yourself, on your LAN, in a homelab or on a VPS: download, upload, ping, jitter and packet loss, from a list of your servers
- **Health tracking** — every result is judged against the speeds from your internet contract and marked healthy or not, using the targets that were in force when the test ran, so changing them later doesn't rewrite history. An optional faster schedule kicks in while your line is missing those targets
- **Connection monitoring** — a TCP probe to a few internet hosts every 15 seconds records every outage with its start and end, an **Uptime** page with a latency chart between tests and a year of days at a glance, and alerts when the line drops and when it comes back
- **Smart skipping** — skips a test instead of recording a failure when the line is down, or while your public IP is on a skip list (useful while a VPN or backup line is up)
- **Dashboard** — for the period you pick: a tile for download, upload and latency with the average, range and consistency of each, bufferbloat while downloading and while uploading, packet loss, the latest test, how many tests ran and failed, how much data they used, uptime over the same period, an hour-by-hour table, and charts of download, upload, latency and bufferbloat, with the average marked
- **Live history** — results appear as soon as a test finishes, grouped by day and filterable by status, by what started the test, and by whether it met your targets
- **Notifications** — Discord, Telegram, Gotify, ntfy, Pushover, Apprise, webhooks, Healthchecks.io and InfluxDB v2, including alerts when a test misses your targets, is skipped, or meets your targets again
- **Sign-in** — optional OpenID Connect sign-in (Authentik, Authelia, Keycloak, Pocket ID, …), with a read-only mode for people who aren't signed in
- **Your data** — export results as CSV or JSON, import them again, back up your settings, and clean up old results automatically
- **Monitoring** — Prometheus metrics, a ready-made Grafana dashboard, a `/healthz` endpoint for Docker, and a generated link-preview image
- **REST API** — results, statistics, settings and backups for your own scripts, described by an OpenAPI document and a built-in reference page

---

## Screenshots

### Dashboard

![Dashboard showing download, upload and latency averages, bufferbloat, the latest test and a week of charts](docs/screenshots/dashboard.png)

### History

![History showing the latest result with a trend line, and every test grouped by day](docs/screenshots/history.png)

### Uptime

![Uptime showing the connection state, uptime over 24 hours, 7 days and 30 days, a year of outages and the probe answer time](docs/screenshots/uptime.png)

---

## Upcoming Features

Planned, but not built yet. There are no dates.

- **Translations** — the interface in languages other than English. All its text is already kept in resource files, ready to be translated

---

## Prerequisites

| Requirement | Notes |
|---|---|
| Docker + Docker Compose | Recommended deployment method. Images are published for `linux/amd64` and `linux/arm64` |
| Internet access | Needed for the tests themselves, and to download the speed test command-line tools on first start |
| OpenID Connect provider | Optional. Only needed if people should sign in |
| iperf3 | Only for the iperf3 provider when running without Docker (the image includes it). Install it so it's on the `PATH`: `apt install iperf3`, `brew install iperf3` or `winget install ar51an.iPerf3`. You also need an `iperf3 -s` server to test against |

---

## Quick Start (Docker Compose)

1. **Create a `docker-compose.yml`** with the following content:

   ```yaml
   services:
     speedtest-watcher:
       container_name: speedtest-watcher
       restart: unless-stopped
       image: ghcr.io/remotesojourner/speedtest-watcher:latest
       ports:
         - "2003:2003"
       volumes:
         - ./data:/app/data
         - ./bin:/app/bin
   ```

   **Volume notes:**
   - `./data` — stores the SQLite database, the keys that protect sign-in cookies and the cached server lists. Created automatically on first run.
   - `./bin` — stores the downloaded Ookla, LibreSpeed and Cloudflare command-line tools, so they aren't downloaded again when the container is recreated. iperf3 is installed in the image itself, not this folder.

   **Image tags:** `latest` is the newest release, and `X.Y.Z`, `X.Y` and `X` pin one. To try changes before they're released, use `beta` (the newest beta build), `X.Y.Z-beta` (the newest build towards that version) or `X.Y.Z-beta.N` (one exact build). Beta builds may change or break between builds.

2. **Start the stack**

   ```bash
   docker compose up -d
   ```

   The app will be available on port `2003` of the host you deployed it on (e.g. `http://192.168.1.100:2003`).

3. **Complete the welcome steps**

   The first visit walks you through choosing a provider and entering the speeds from your internet contract. If you choose Ookla, you also need to accept Ookla's Terms of Service, EULA and Privacy Policy before Speedtest Watcher can run tests with it; the welcome steps link to all three.

4. **Review the Settings page**

   Tests run every hour by default. Open **Settings** to change the schedule, choose servers, add notifications or require sign-in (see [Configuration](#configuration) below).

---

## Configuration

Most configuration is stored in the SQLite database and managed through the browser-based Settings UI. A few environment variables control how the app starts (see [Environment Variables](#environment-variables) below).

### Environment Variables

| Variable | Default | Description |
|---|---|---|
| `PORT` | `2003` | Port the app listens on. Change the port mapping in `docker-compose.yml` to match |
| `DISABLE_AUTH` | — | Set to `true` to turn sign-in off regardless of the saved settings. Use it to recover from a broken sign-in setup |
| `DISABLE_UPDATE_CHECK` | `true` | Disables checking GitHub Releases for newer versions. Set to `false` to enable automatic update checks |
| `RUN_TEST_ON_STARTUP` | — | Set to `true` to run a test 5 seconds after the app starts |
| `DATA_DIRECTORY` | `data` in the working directory | Folder for the database, sign-in keys and cached server lists. The Docker image mounts a volume at `/app/data`, so leave it unset there |
| `BIN_DIRECTORY` | `bin` in the working directory | Folder the speedtest command-line tools are downloaded to. The Docker image mounts a volume at `/app/bin`, so leave it unset there |
| `PROBE_TARGETS` | `1.1.1.1:443,8.8.8.8:443,9.9.9.9:443` | Initial default host or `host:port` list for connection monitoring and bufferbloat sampling (comma-separated; port defaults to `443` when omitted). Applied on first start or factory reset; changes made in the UI or API are persisted in SQLite and take effect immediately |
| `DEFAULT_LANGUAGE` | `en` | Default UI language (`en` or `zh-CN`; `zh` is also accepted). Users can switch language in the top bar or **Settings → Display**, and their choice is persisted in a browser cookie |
| `OPTIMAL_PING` | `25` | Initial default optimal ping target in ms (applied on first start or factory reset; UI/API changes persist) |
| `OPTIMAL_DOWNLOAD` | `100` | Initial default optimal download speed target in Mbps (applied on first start or factory reset; UI/API changes persist) |
| `OPTIMAL_UPLOAD` | `50` | Initial default optimal upload speed target in Mbps (applied on first start or factory reset; UI/API changes persist) |
| `MAX_PACKET_LOSS` | `none` | Initial default maximum acceptable packet loss percentage (optional; applied on first start or factory reset) |
| `MAX_BUFFERBLOAT` | `none` | Initial default maximum acceptable bufferbloat in ms (optional; applied on first start or factory reset) |
| `DEFAULT_INTEGRATIONS` | — | Initial default integrations as a JSON array (e.g. `[{"name":"webhook","displayName":"My Webhook","data":{"url":"https://example.com/hook"}}]`). Seeded once on first start (or factory reset) so later edits or deletions in the UI persist across container restarts |
| `DEFAULT_INTEGRATIONS_FILE` | — | Path to a JSON file containing the same array as `DEFAULT_INTEGRATIONS`. Takes precedence over `DEFAULT_INTEGRATIONS` when set |

### Sign-in (OIDC)

Sign-in is **optional** and off by default. To turn it on:

1. In your identity provider, create an OpenID Connect application (confidential or public) using the authorization code flow.
2. Open **Settings → Security** and copy the **Redirect URI** shown there into the provider. It ends in `/signin-oidc`.
3. Enter the provider URL (the issuer), the client ID and, for a confidential client, the client secret.
4. Choose what people who aren't signed in can do: nothing, or view results read-only.
5. Switch on **Require sign-in** and save. Speedtest Watcher first reads the provider's discovery document and refuses to turn sign-in on if it can't, then sends you through sign-in.

When sign-in is enabled:
- Anyone the provider authenticates is let in, so control who can use the app in the provider itself, for example by assigning the application to a group.
- Changes apply straight away, without a restart.
- Sign-in settings aren't included in settings backups, so a backup never carries the client secret and restoring one can't switch sign-in on.
- The keys that protect sign-in cookies are kept in `data/keys`, so a restart doesn't sign everyone out.

> [!TIP]
> If sign-in stops working, start Speedtest Watcher with `DISABLE_AUTH=true`. Sign-in is then off regardless of the saved settings, and the Security tab says so. Correct the settings there, then remove the variable and restart.

Behind a reverse proxy, forward the `X-Forwarded-Proto` and `X-Forwarded-Host` headers so the redirect URI uses the address people actually visit. Many providers only accept https redirect URIs.

---

### Tab: General

| Field | Description |
|---|---|
| **Optimal Values** | Your contracted ping, download and upload speeds. Results are colour-coded against these, marked healthy or not, and integrations can alert you when a test misses them. Recommendations appear after at least 10 tests |
| **Optional maximums** | A highest acceptable packet loss and bufferbloat. The bufferbloat maximum applies to the download and the upload figure alike, so a test misses it when either goes over. Each is judged only when a test measured it, so a provider that doesn't report one can never miss it, and a test from before you set a maximum keeps the verdict it was given. Leave empty for no target |
| **Probe targets** | The `host:port` list the app opens TCP connections to. Connection monitoring uses them to tell whether the line is up, and every speedtest uses them to measure bufferbloat. Default: `1.1.1.1:443, 8.8.8.8:443, 9.9.9.9:443`. Three or more is best — with one, a single slow answer looks like an outage |
| **Check the connection first** | Skips the test instead of recording a failure when the line is down |
| **Check URL** | Must return your public IP address. Default: `https://icanhazip.com` |
| **Skip tests when the public IP is** | Comma-separated IP addresses. Leave empty to always test |

### Tab: Schedule

| Field | Description |
|---|---|
| **Regular schedule** | Every hour (default), every 3 hours, every 6 hours, or your own cron expression. Cron expressions are evaluated in UTC. Below it are the next run time and an estimate of the data that schedule will use a month, from how much your recent tests moved |
| **Unhealthy schedule** | An optional faster schedule, used while the last completed test missed your targets, and dropped again as soon as a test meets them. Every 15 minutes, every 30 minutes, every hour, or your own cron expression. Off until you switch it on, and it shows what that pace costs an hour |
| **Offset both schedules** | Starts each test 30 seconds to 5 minutes late, so tests don't land on exact times and every instance doesn't hit the same server at once. The delay is never more than a quarter of the gap between tests, so a fast schedule keeps its pace. It applies to the regular and the unhealthy schedule alike. **Save Schedule** saves both schedules and the offset together |
| **Pause Speedtests** | Pause indefinitely, skip the next scheduled test, skip a day (24 hours), or pause for a custom number of hours up to 720 (30 days). Skipping the next test resumes the schedule once that test's time has passed; a test after the connection comes back doesn't count. The Run Test button is refused while paused. A pause ends when the app restarts |

### Tab: Monitoring

| Field | Description |
|---|---|
| **Watch the connection** | Turns the connection monitor on. On by default. The targets it probes are under **General**, because bufferbloat uses them too |
| **Probe interval** | Seconds between rounds, 5 to 3600. Default: 15 |
| **Failed rounds before down** | How many rounds in a row have to fail before an outage starts. Default: 3, so about 30 seconds of silence |
| **Good rounds before up again** | How many rounds in a row have to pass before the line counts as back. Default: 2 |
| **Test after a reconnect** | Runs a speedtest when the line comes back, at most once an hour. Off by default |

Rounds that run while a speedtest is in progress are recorded but can never start an outage: a busy line answers slowly, and that's bufferbloat, not an outage. Bufferbloat is measured too: Speedtest Watcher samples the probe targets for three seconds before each test and for as long as it runs, and stores the 95th percentile under load — the tail that calls and games feel. Bufferbloat itself is stored per direction, never as one blended figure: while it samples, the app watches its own network counters and labels each sample as download or upload, and each direction's median under load less the idle median is its bufferbloat, so you can see that pulling data down costs 5 ms while pushing it up costs 40. Samples it can't place in either direction count towards neither figure. Upstream buffers usually bloat worse. A lost handshake retransmits after about a second, so samples that shape are dropped from the idle baseline, where they would hide real bufferbloat, and kept under load, where they are the thing being measured. It works the same way whatever provider you use, and it needs the probe targets but not the monitor, so it still happens when monitoring is switched off. Rounds are kept for 30 days; outages are kept as long as your results. The **Uptime** page shows the current state, uptime for 24 hours, 7 days and 30 days, how long the line was down and how many outages it had in the last 30 days, the probe answer time and when the last outage ended, a latency chart of the probe rounds over 1 hour, 6 hours, 24 hours, 7 days or 30 days with a strip marking failed rounds and rounds that ran during a speedtest, a year of days, one row a month, shaded by how long the line was down, and the outage list, where you can delete an outage that was planned maintenance. Uptime counts only the time the app was watching, so a restart or a stopped container is neither uptime nor downtime.

### Tab: Provider

| Field | Description |
|---|---|
| **Speedtest Provider** | Ookla, LibreSpeed, Cloudflare or iperf3 |
| **Network interface** | The local address tests are sent from. Default: the default route |
| **Custom LibreSpeed server URL** | LibreSpeed only. Tests against your own LibreSpeed server instead of choosing from the public list |
| **Which server to test against** | Ookla and LibreSpeed only. **Automatically**, **Random** (only the servers you list, or any nearby server except them) or **Single**. The list of nearby servers is downloaded again once it is a week old |
| **Your iperf3 servers** | iperf3 only. The host and port of each `iperf3 -s` server you want to test against. Each test picks one of them at random |

### Tab: Display

| Field | Description |
|---|---|
| **Time format** | 24-hour or 12-hour. Saved in this browser. Times are always shown in this browser's time zone |
| **Speed unit** | Mbps or MB/s. Saved in this browser |
| **Date format** | Day, month or year first |
| **Dashboard charts** | The range the dashboard opens on (last 24 hours, 7 days or 30 days), and whether charts start at zero |

### Tab: Integrations

| Integration | Description |
|---|---|
| **Discord, Telegram, Gotify, ntfy, Pushover** | Messages when a test finishes, fails, misses your targets, meets them again after missing them, or is skipped. Each message can be customised with placeholders such as `%download%`, `%upload%`, `%ping%`, `%server%` and `%error%` |
| **Apprise** | The same messages, sent to any service [Apprise](https://github.com/caronc/apprise) supports through your [Apprise API](https://github.com/caronc/apprise-api) server. Enter Apprise URLs, or the key of a configuration saved on that server with optional tags (`admin, devops` notifies either tag, `all` notifies everything). Finished, failed, missed-target, targets-met-again and skipped messages are sent as success, failure, warning and info |
| **Webhook** | JSON for started, finished and failed tests, missed targets, targets met again, skipped tests, new recommendations, settings changes and a keep-alive |
| **Healthchecks.io** | Heartbeats and test results |
| **InfluxDB v2** | Test results as metrics, written with Line Protocol |

Every integration has a **Send test** button that uses what's in the form, whether it's saved or not, and shows the service's answer if it fails. Message integrations and the webhook send your latest completed result, or sample values before your first test. Healthchecks.io gets a `/log` ping that doesn't change the check's status, and InfluxDB checks the URL, token, organisation and bucket without writing anything.

### Tab: Security

| Field | Description |
|---|---|
| **Require sign-in** | Turns OpenID Connect sign-in on. The provider is checked before this is switched on |
| **Provider URL** | The issuer URL your provider gives for this app |
| **Client ID / Client secret** | From the application registered with your provider. Leave the secret empty for a public client |
| **Scopes** | Space separated. `openid` is always included |
| **Redirect URI** | Read-only — register this with your provider |
| **People who aren't signed in** | **No access** (sent to sign in first) or **Read-only** (can see results, but can't run tests or change settings). The public IP recorded with a result is hidden from read-only visitors, never appears in a results export or the payloads sent to integrations, and is included only in the full-access Data backup |
| **API Token** | A bearer token for Prometheus and scripts using the [API](#api). It's shown once, and only a hash of it is stored |

### Tab: Storage

| Field | Description |
|---|---|
| **Database** | Number of stored tests and the database size |
| **Data Retention** | How long results are kept before they're deleted automatically. `0` keeps them forever. Default: 365 days |
| **Data** | Export every result and the connection monitoring history (outages, watch sessions and probe rounds) as one JSON file, or import a file exported from here. Entries that are already stored are skipped, so importing the same file twice is safe |
| **Settings Backup** | Export or import settings, integrations and recommendations as a JSON file. Sign-in settings are never included, and anything in a backup that isn't valid is skipped |
| **Danger Zone** | **Delete data** deletes every result and the connection monitoring history; **Factory reset** returns settings to their defaults and deletes integrations and recommendations |

### Tab: About

| Field | Description |
|---|---|
| **Version** | The running version. When GitHub has a newer release, an update notice appears here and an icon in the header. The check needs internet access and runs at most every six hours |
| **Links** | The GitHub repository, the release notes, the issue tracker and the sponsor page |

---

## Prometheus Metrics

`GET /api/prometheus/metrics` exposes the following, each prefixed with `speedtest_watcher_`:

| Metric | Meaning |
|---|---|
| `ping`, `jitter`, `download`, `upload`, `time` | Readings from the latest completed test |
| `packet_loss` | Packet loss of the latest completed test, as a percentage. Only Ookla and iperf3 measure it |
| `bufferbloat_download_ms`, `bufferbloat_upload_ms` | How much longer the line took to answer while the latest completed test was downloading, and while it was uploading |
| `last_test_bytes` | Data the latest completed test moved, download and upload together |
| `data_used_bytes` | Data all tests moved, one series per `period` label: `24h`, `7d`, `30d` and `stored` |
| `connection_up` | Whether the connection monitor last saw the line up (1 or 0). Missing until it has enough rounds |
| `connection_latency_ms` | How long the quickest probe target took to answer in the latest round |
| `outages_total`, `outage_seconds_total` | Outages in the last 30 days, and how many seconds they lasted |
| `uptime_percent` | Uptime as a percentage, one series per `period` label: `24h` and `7d` |
| `healthy` | Whether that test met its targets (1 or 0) |
| `threshold_ping`, `threshold_download`, `threshold_upload` | The targets it was judged against |
| `last_test_timestamp_seconds` | When the latest test ran, whatever its outcome |
| `last_completed_test_timestamp_seconds` | When the latest completed test ran |
| `tests_total` | How many results are stored |
| `server`, `server_info` | Kept for existing dashboards |

Readings come from the last test that produced any, so a failed or skipped attempt doesn't leave holes in your graphs. The two timestamps are deliberately separate: the first tells you tests are still running at all, the second that the data is still fresh. They drift apart exactly when tests are failing or being skipped. Every series is labelled with `server_id`, `server_name`, `server_host`, `status` and `scheduled`.

When sign-in is on, create a token under **Settings → Security → API Token** and send it as a bearer token. The token isn't needed while sign-in is off, or when people who aren't signed in have read-only access.

```yaml
- job_name: speedtest-watcher
  metrics_path: /api/prometheus/metrics
  authorization:
    credentials: YOUR_TOKEN
  static_configs:
    - targets: ["speedtest-watcher:2003"]
```

### Grafana

[`docs/grafana-dashboard.json`](docs/grafana-dashboard.json) is a ready-made dashboard: speed against your targets, ping, jitter and bufferbloat, the connection state, uptime and outages, packet loss, the data the tests used, and how long it has been since the last one. Import it under **Dashboards → New → Import**, upload the file, and pick your Prometheus.

A gauge that hasn't been measured is left out of the metrics rather than sent as zero, so panels for packet loss or bufferbloat stay empty until a test measures them, and the connection panels stay empty while monitoring is off.

### Alerting

Example rules for Prometheus, to adapt to your line:

```yaml
groups:
  - name: speedtest-watcher
    rules:
      - alert: InternetDown
        expr: speedtest_watcher_connection_up == 0
        for: 2m
        annotations:
          summary: The line has been down for two minutes

      - alert: UptimeBelowTarget
        expr: speedtest_watcher_uptime_percent{period="24h"} < 99.5
        for: 15m
        annotations:
          summary: Uptime over the last 24 hours is {{ $value | printf "%.2f" }}%

      - alert: SlowLine
        expr: speedtest_watcher_download < speedtest_watcher_threshold_download * 0.8
        for: 30m
        annotations:
          summary: Download is more than 20% under your target

      - alert: Bufferbloat
        expr: '{__name__=~"speedtest_watcher_bufferbloat_(download|upload)_ms"} > 100'
        for: 30m
        annotations:
          summary: The line adds {{ $value | printf "%.0f" }} ms of latency under load

      - alert: TestsStopped
        expr: time() - speedtest_watcher_last_test_timestamp_seconds > 7200
        annotations:
          summary: No speedtest has run for two hours
```

---

## API

Speedtest Watcher has a REST API for scripts and dashboards: results, statistics, running and pausing tests, settings, backups and Prometheus metrics. Every instance serves:

| Path | What it is |
|---|---|
| `/api/docs` | An interactive reference with every operation, its parameters and responses, and a way to send test requests |
| `/api/openapi/v1.json` | The OpenAPI 3.1 document, for API clients and code generators |

While sign-in is on, send an API token from **Settings → Security → API Token** as `Authorization: Bearer swt_…`. Read operations don't need it when people who aren't signed in have read-only access.

```bash
curl -H "Authorization: Bearer $TOKEN" "http://speedtest-watcher:2003/api/speedtests?limit=5"
```

The [API guide](docs/api.md) covers authentication, errors, units and every group of endpoints with examples. The OpenAPI document is also committed as [`docs/openapi.json`](docs/openapi.json) and attached to each release.

---

## Development Setup

### Requirements

- .NET 11 SDK

### Run locally

```bash
dotnet run --project src/SpeedtestWatcher.Web
```

The app listens on `http://localhost:2003`, or on `PORT` if it's set.

### Tests

The unit tests (`tests/SpeedtestWatcher.UnitTests`) use fakes only. The integration tests (`tests/SpeedtestWatcher.IntegrationTests`) run real parts together: SQLite, the app over HTTP, and the app in a browser. Run both with:

```bash
dotnet test
```

The browser tests drive the app in Chromium with [Playwright](https://playwright.dev/dotnet/). Install Chromium once after building, or they're skipped:

```bash
pwsh tests/SpeedtestWatcher.IntegrationTests/bin/Debug/net11.0/playwright.ps1 install chromium
```

To leave them out, add `--filter-not-trait "Category=Browser"` to the test command.

### Database migrations

EF Core migrations are applied automatically on startup. To add a new migration during development:

```bash
dotnet ef migrations add <MigrationName> --project src/SpeedtestWatcher.Application --startup-project src/SpeedtestWatcher.Web --output-dir Storage/Migrations
```

### Docker image

The `docker-compose.yml` in this repository builds the image from source:

```bash
docker compose up -d --build
```

---

## Technology Stack

| Component | Technology |
|---|---|
| Framework | ASP.NET Core 11, Blazor Server (Interactive Server render mode) |
| UI components | [MudBlazor](https://mudblazor.com/) |
| Database | SQLite via Entity Framework Core |
| API documentation | OpenAPI 3.1 from `Microsoft.AspNetCore.OpenApi`, reference page by [Scalar](https://github.com/scalar/scalar) |
| Scheduling | [Cronos](https://github.com/HangfireIO/Cronos) |
| Speed tests | Ookla Speedtest CLI, LibreSpeed CLI, cfspeedtest, iperf3 |
| Link-preview image | [SkiaSharp](https://github.com/mono/SkiaSharp) |
| Integration icons | [Dashboard Icons](https://github.com/homarr-labs/dashboard-icons) (Apache License 2.0) |
| Tests | xUnit v3, FakeItEasy, Playwright for the browser tests |
| Containers | Docker + Docker Compose |

---

## License

This project is licensed under the GNU Affero General Public License v3.0. See [LICENSE](LICENSE) for details.

---

## FAQ

### Which provider should I use?

**Ookla** has the largest server network and is what most people know from speedtest.net, but you have to accept Ookla's terms to use it. **LibreSpeed** is open source and can test against your own LibreSpeed server. **Cloudflare** tests against Cloudflare's network and needs no server choice. **iperf3** tests against a server you run yourself, so it measures only the part of the path you control, not the whole route to someone else's server.

---

### Why is a test marked as skipped?

A skipped test didn't run at all. Either the connection check before the test found no internet connection, or your public IP was on the skip list in **Settings → General**. Skipped tests don't count as failures, and they don't affect your averages.

---

### Why doesn't a shared link show a preview?

When you paste a link to your instance into Slack, Discord, Teams, WhatsApp or similar, the chat service's own servers fetch the page and show the preview image with your latest ping, download and upload. So a preview only appears when those servers can reach your instance and open it: it has to be reachable from the internet, and with sign-in on, **People who aren't signed in** in **Settings → Security** has to be **Read-only**. Chat apps also keep a preview for a while, so a link shared again soon afterwards can show older results.

---

### Do you plan to add new features?

If I come across a new idea or receive a suggestion that fits into keeping an eye on an internet connection, I will consider adding it. What's already planned is under [Upcoming Features](#upcoming-features), but there are no dates or guarantees — this project exists to solve my own needs first.

---

## A Note on AI

This project was built with extensive help from [Claude Code](https://claude.com/claude-code). I have been a C# developer for more than 20 years, I understand the code fully, and I refactor and rewrite it as I see fit.
