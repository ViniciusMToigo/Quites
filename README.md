# Quites

> *"Estar quites"* is Brazilian Portuguese for being even: nobody owes anybody anything.

Quites is a simplified Splitwise. People in a group (a trip, a shared flat) record the expenses each one paid, and the app works out who owes whom and the fewest payments that settle everyone up.

It was built as a technical exercise: a .NET 8 backend following **Clean Architecture** and **TDD**, two ASP.NET Core Web APIs, PostgreSQL and an **Angular** frontend that also runs as an **Android app** through Capacitor.

[![CI](https://github.com/ViniciusMToigo/Quites/actions/workflows/ci.yml/badge.svg)](https://github.com/ViniciusMToigo/Quites/actions/workflows/ci.yml)

<p align="center">
  <img src="docs/images/expenses-desktop.png" alt="Expenses of the Trip to Floripa group" width="68%">
  <img src="docs/images/expenses-mobile.png" alt="The same screen on a phone" width="22%">
</p>
<p align="center">
  <img src="docs/images/balances-desktop.png" alt="Balances and suggested payments" width="68%">
</p>

---

## Contents

- [User story](#user-story)
- [Quick start](#quick-start)
- [Mobile app (Android)](#mobile-app-android)
- [Deploy (Render + Neon)](#deploy-render--neon)
- [Demo](#demo)
- [Architecture](#architecture)
- [API reference](#api-reference)
- [Tests](#tests)
- [Design decisions and trade-offs](#design-decisions-and-trade-offs)
- [What I would improve next](#what-i-would-improve-next)
- [Use of GenAI](#use-of-genai)

---

## User story

> **As a** member of a shared household or trip,
> **I want to** record expenses paid by any member of my group and see who owes whom,
> **so that** we can settle up fairly without doing the math by hand.

**Acceptance criteria**

1. I can create an account (confirming my e-mail with a 6-digit code sent to it), log in, reset a forgotten password with a code, and only see the groups I belong to.
2. I can create a group, choose its currency (real, dollar, euro, yen…) and add people to it by e-mail; someone without an account gets an invitation and is already in the group, with their expenses waiting, when they sign up. Expenses can only be added once the currency is chosen.
3. I can create, list, edit and delete the group's expenses (description, amount, date, who paid).
4. I choose who takes part in each expense and how it is split: equally, by amounts, by percentage or by shares (a couple 2, a single person 1). Leftover cents (or whole units, in a currency without cents such as the yen) are distributed deterministically, so the shares always add up to the exact amount.
5. Anyone can leave a group, and its manager can remove members, but only with a zero balance (debts are paid first). The manager can hand the group over to another member; if the manager leaves, the member who joined first takes over.
6. I can see each member's balance and a short list of suggested payments that settles the group.
7. When someone pays someone back (all of it or part), I can record the payment and the balances update. Only someone who owes can pay, only someone who is owed can receive, and never more than what is still owed. A payment recorded by mistake can be deleted.
8. I can save my Pix key. Whoever owes me in a group in reais gets a "Pay with Pix" button with a QR code and a "copia e cola" code with the amount already filled in; nobody else sees my key.
9. I can delete my account (with my password). My e-mail, password and Pix key are erased; my name stays on past expenses, and in groups where I still owe or am owed money I stay as a deleted account so the balances still add up. If I managed a group, the next member takes over.
10. I can invite people with a link (shared through the phone's share sheet, e.g. on WhatsApp): whoever opens it joins the group, after logging in or signing up. The manager can replace the link so the old one stops working.
11. Each expense has a category with an icon (groceries, restaurants, transport, lodging…), picked automatically from the description or chosen by hand, and can have a receipt (photo or PDF) attached. I can see the spending by category (the whole group's or just my part) and export the expenses to a spreadsheet (CSV).
12. I can add a profile photo, and the manager a cover photo for the group (shown on the group page and in the list of groups). Photos are seen only by people who share a group.

---

## Quick start

### Prerequisites

| Tool | Version |
|---|---|
| .NET SDK | 8.0.x (pinned in `global.json`) |
| Docker Desktop | any recent version (runs PostgreSQL and the integration tests) |
| Node.js | 24.15+ or 26+ (required by Angular 22 and Capacitor 9) |
| Android Studio | only for the mobile app: SDK and emulator |

### 1. Start the database

```bash
docker compose up -d
```

PostgreSQL 16 runs on `localhost:5432` (database `quites`, user `quites`, password `quites_dev_password`, local development only).

### 2. Run the two APIs

In two terminals, from the repository root:

```bash
dotnet run --project src/Quites.Api        # Expenses API on http://localhost:5080
dotnet run --project src/Quites.Auth.Api   # Auth API     on http://localhost:5090
```

On startup in Development, **Quites.Api applies the EF Core migrations**. Start it at least once before using the Auth API.

**Files in development:** without R2 keys, both APIs keep receipts and photos in `.local-files/` at the repository root (ignored by git).

**E-mails in development:** without `Email:BrevoApiKey`, the Auth API doesn't send e-mails: it writes them to its console instead. After signing up, copy the 6-digit code from there.

### 3. Run the frontend

```bash
cd web
npm install
npm start                                  # http://localhost:4200
```

Open http://localhost:4200 and click **"Try the demo"**, or create an account.

### Swagger

| API | URL |
|---|---|
| Auth API | http://localhost:5090/swagger |
| Expenses API | http://localhost:5080/swagger |

To call protected endpoints: log in with `POST /api/auth/login` on the Auth API, copy `accessToken`, click **Authorize** on either Swagger page and paste it.

---

## Mobile app (Android)

The same Angular app runs as a native Android app through [Capacitor](https://capacitorjs.com). The backend doesn't change: the app calls the same two APIs with the same JWT. By default it uses the [deployed APIs](#deploy-render--neon); `cap:android:local` points it at the APIs on your machine instead.

### Run it in the emulator

1. Install [Android Studio](https://developer.android.com/studio) and create a virtual device (**Virtual Device Manager → Create Virtual Device**).
2. Build the web app, copy it into the Android project and open Android Studio:

   ```bash
   cd web
   npm install
   npm run cap:android         # production build: talks to the deployed APIs over HTTPS
   npm run cap:android:local   # development build: talks to the APIs on your machine
   ```

3. In Android Studio, pick the emulator and click **Run**.

To use the **local APIs** (`cap:android:local` or live reload), start the database and both APIs as in the [Quick start](#quick-start), and **once per install** grant the local network permission (see why below), then reopen the app:

   ```powershell
   # PowerShell
   $adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
   & $adb shell pm grant com.ampridio.quites android.permission.ACCESS_LOCAL_NETWORK
   & $adb shell am force-stop com.ampridio.quites
   ```

   ```bash
   # Git Bash
   ADB="$LOCALAPPDATA/Android/Sdk/platform-tools/adb.exe"
   "$ADB" shell pm grant com.ampridio.quites android.permission.ACCESS_LOCAL_NETWORK
   "$ADB" shell am force-stop com.ampridio.quites
   ```

The app runs a copy of the Angular build. After changing the Angular code, run the `cap:android` script again, or use live reload.

### Live reload

The app in the emulator loads straight from `ng serve`, so a saved file shows up in seconds, without building or syncing. With the emulator running, in two terminals inside `web/`:

```bash
npm run start:live     # terminal 1: ng serve on 127.0.0.1:4200
npm run cap:live       # terminal 2: installs the app and points it at the dev server
```

`cap:live` builds the native app with Gradle, installs it, and runs `adb reverse`, so `localhost:4200` inside the emulator is the dev server on your machine (an origin the APIs already allow). `start:live` binds the dev server to IPv4 `127.0.0.1`, which is where `adb reverse` connects; plain `npm start` may listen on IPv6 only, and the app then hangs on the launch screen. If it fails with `JAVA_HOME is not set`, point it at the Java that ships with Android Studio:

```powershell
$env:JAVA_HOME = "C:\Program Files\Android\Android Studio\jbr"
```

Stop it with **Ctrl+C**. The installed app keeps pointing at the dev server, so run `npm run cap:android` and **Run** in Android Studio to go back to a normal build.

### How the app reaches the APIs in development

| Topic | What happens | Where |
|---|---|---|
| `localhost` | Inside the emulator, `localhost` is the emulator itself. The app swaps it for `10.0.2.2`, the emulator's alias for the host machine. Browser and iOS keep `localhost`. | `resolveAppConfig` in `web/src/app/core/config/app-config.ts` |
| Plain HTTP | Android blocks cleartext HTTP by default. Development allows it, and the app is served from `http://localhost`. | `server.cleartext` and `server.androidScheme` in `web/capacitor.config.ts` |
| CORS | Both APIs accept the app origins: `http://localhost` (Android) and `capacitor://localhost` (iOS). | `Cors:AllowedOrigins` in each API's `appsettings.json` |
| Local network permission | Android 17 (API 37) treats local-network addresses such as `10.0.2.2` as a runtime permission. It is declared **in debug builds only** and granted with `adb`. | `web/android/app/src/debug/AndroidManifest.xml` |

These are **development settings**. A store release would call the deployed API over HTTPS, so the cleartext settings come out and the local network permission isn't needed.

### Session on the device

In the mobile app, the login session is kept in the device's secure storage (Android Keystore, iOS Keychain) through `capacitor-secure-storage-plugin`, not in the Web View's `localStorage`. It is read once at startup, before the first navigation, and a session left in `localStorage` by an earlier version is moved there. The browser keeps using `localStorage`. See `web/src/app/core/auth/session-storage.ts`.

### Icon and opening animation

| Piece | How it works | Where |
|---|---|---|
| App icon | A torn banknote on a green gradient. The SVG sources are rendered to PNG, and `@capacitor/assets` generates every Android size from them. | `web/assets/` (sources in `web/assets/source/`) |
| Launch screen | Android shows the whole note on solid green. It stays up until the web app is ready (at most 3 seconds), so there is no blank screen while it loads. | `windowSplashScreen*` in `web/android/app/src/main/res/values/styles.xml`, `SplashScreen` in `web/capacitor.config.ts` |
| Opening animation | The web app draws the same note at the same size, hides the launch screen, and tears the note in half. Mobile app only; skipped when the system asks to reduce motion. | `web/src/app/core/opening/` |

To change the icon, edit the SVGs, render them to the PNGs next to them (1024×1024; `splash.png` 2732×2732), then run `npx @capacitor/assets generate --android --assetPath assets` in `web/`.

### Troubleshooting

| Symptom | Fix |
|---|---|
| "Cannot reach the server" in the app | Restart both APIs: CORS origins are read only at startup. Then open `http://10.0.2.2:5090/api/health` in the emulator's Chrome; it should return `Healthy`. |
| `net::ERR_LOCAL_NETWORK_PERMISSION_MISSING` | Run the `pm grant` command above. Uninstalling the app or wiping the emulator resets it. |
| Finding the real error | In desktop Chrome, open `chrome://inspect`, click **inspect** under the Quites app and check the **Console**. |

### iOS

The Capacitor configuration is ready for iOS, but the iOS project can only be generated and built on a Mac with Xcode. On Windows, `npx cap add ios` fails while creating the Swift Package Manager symlinks. On a Mac: `npx cap add ios`, then `npx cap open ios`.

---

## Deploy (Render + Neon)

The live version runs on free plans, all over HTTPS.:

| Piece | Where | Address |
|---|---|---|
| Auth API | Render web service (Docker) | https://quites-auth.onrender.com |
| Expenses API | Render web service (Docker) | https://quites-api.onrender.com |
| Web app | Render static site | https://quites-web.onrender.com |
| Database | [Neon](https://neon.com) PostgreSQL | |

`render.yaml` (a Render Blueprint) describes the three Render services; each API is built from its `Dockerfile`. On startup the Expenses API applies the migrations (`Database:MigrateOnStartup`). The Auth API holds the Neon connection string and a JWT signing key generated by Render; the Expenses API copies both, so they always match.

**Public demo:** every visitor gets a private copy that is deleted on logout (see [Demo](#demo)). Login, registration, the code endpoints and starting the demo are limited to 10 attempts per minute per IP (`RateLimiting:Auth`); over that, the Auth API answers 429.

**Free plan trade-off:** an API that gets no requests for 15 minutes sleeps, and the next request takes about a minute. The app pings both APIs as soon as it opens, so they wake up in parallel while you are on the login screen.

### Set it up

1. **Neon:** create a project (region *AWS US East 2 (Ohio)*, next to the Render services). In **Connect**, turn off *Connection pooling* and copy the parameters into the Npgsql format:

   ```text
   Host=ep-xxxx.us-east-2.aws.neon.tech;Database=neondb;Username=neondb_owner;Password=...;SSL Mode=Require
   ```

2. **Brevo** (e-mails): create a free account (300 e-mails a day), add and confirm a sender address in *Senders, Domains & Dedicated IPs*, and create an API key in *SMTP & API → API Keys*. Free Render services block SMTP ports, so the Auth API uses Brevo's HTTP API instead. A free-mail sender (Gmail…) can't be authenticated, so Brevo sends from one of its own domains in its place; with an own domain, authenticate it in Brevo and use an address on it.
3. **Cloudflare R2** (receipts and photos, 10 GB free): in the Cloudflare dashboard, open **R2**, create a bucket named `quites-files`, then **Manage R2 API Tokens → Create API token** with *Object Read & Write* on that bucket. Note the *Access Key ID*, the *Secret Access Key* and your *Account ID* (shown on the R2 page). Without them the app works, but uploading receipts and photos answers 503.
4. **Render:** **New → Blueprint**, connect this GitHub repository, paste the connection string into `ConnectionStrings__Quites`, the Brevo key into `Email__BrevoApiKey`, the sender into `Email__FromAddress` and the three R2 values into `Storage__R2AccountId`, `Storage__R2AccessKeyId` and `Storage__R2SecretAccessKey` (all on `quites-auth`; `quites-api` copies them), and click **Apply**. The first build takes a few minutes.
5. Open `https://quites-auth.onrender.com/api/health` and `https://quites-api.onrender.com/api/health`; both should answer `Healthy`.

If Render gives a service another address (the name was taken), update `web/src/environments/environment.production.ts` and `Cors__AllowedOrigins__3` in `render.yaml`. Every push to `main` redeploys what changed.

### Updating the deploy

- **Code:** push to `main`. Render rebuilds only what changed (`buildFilter` in `render.yaml`): a change under `web/` redeploys the site, a change under `src/` redeploys the APIs.
- **Database schema:** change the entities, add an EF Core migration and push. The Expenses API applies it on startup:

  ```bash
  dotnet tool restore
  dotnet ef migrations add AddGroupCurrency --project src/Quites.Infrastructure --startup-project src/Quites.Api
  ```

- **Settings and secrets:** in each service's **Environment** tab on Render, or in `render.yaml` for values that aren't secret.
- **Mobile app:** it carries its own copy of the web app, so it needs a new build (`npm run cap:android`), and later a new store release.

To run the API images locally: `docker build -f src/Quites.Api/Dockerfile .` (same for `Quites.Auth.Api`), with the settings above as environment variables.

---

## Publishing on Google Play

The Android app is the same Angular build packaged by Capacitor (`web/android`). The store listing (texts, icon, feature graphic, screenshots, Data safety answers) is in [`docs/play-store`](docs/play-store/README.md); the privacy policy and account deletion pages the listing links to are part of the web app (`/privacy`, `/delete-account`).

1. **Upload key** (once; keep the file and passwords safe, they sign every update). With the JDK that comes with Android Studio:

   ```bash
   keytool -genkeypair -v -keystore web/android/quites-upload.jks -alias quites -keyalg RSA -keysize 2048 -validity 10000
   ```

   Then create `web/android/keystore.properties` (ignored by git, like the `.jks`):

   ```properties
   storeFile=../quites-upload.jks
   storePassword=...
   keyAlias=quites
   keyPassword=...
   ```

2. **Build the bundle** (the version code must go up with every upload):

   ```bash
   cd web
   npm run android:release -- 1 1.0.0
   ```

   It builds the web app, syncs it into Android in *release* mode (served from `https://localhost`, no plain HTTP; the APIs allow that origin) and writes `web/android/app/build/outputs/bundle/release/app-release.aab`.

3. In Play Console, upload the `.aab` to a track and let **Play App Signing** manage the app signing key (the upload key above only proves the upload is yours).

Personal developer accounts must run a closed test with at least 12 testers for 14 days before releasing to production.

The Capacitor plugins build with Java 21; if it isn't installed, Gradle downloads it (foojay toolchain resolver in `web/android/settings.gradle`).

## Demo

Click **"Try the demo"** on the login page: no account or password needed. The API creates a **private copy** of the demo data for that visitor and logs in as its Alice:

- **"Trip to Floripa"**: Alice, Bob and Carol, managed by Alice, 5 expenses (one only for Alice and Bob), and a payment from Carol to Alice.
- **"Apartment 42"**: Bob and Alice, managed by Bob, 4 expenses (one split 40% / 60%). Bob paid the rent, so Alice owes him and can try "Pay with Pix" (Bob and Carol have made-up random Pix keys).
- **"Summer house"**: Alice, Bob and Carol, managed by Alice, 30 expenses over two months, to see the app with a long list.
- Everyone has a profile picture, each group a cover, and three expenses of the trip a receipt. These pictures ship inside `Quites.Infrastructure` (`Persistence/DemoAssets`) and go to the file storage once, under `demo/`: every copy points to the same files, which are never deleted. Without file storage the demo simply has no pictures.

A banner shows the app is in demo mode. Everything done there stays in that copy: other visitors never see it, and **logging out deletes it**. Copies of visitors who leave without logging out are deleted after 6 hours. Demo people are sealed off: a visitor can't add real users to a demo group, and real users can't add demo people (see `DemoSandbox` in `Quites.Infrastructure`).

To start over with a clean database: `docker compose down -v && docker compose up -d`, then restart Quites.Api.

---

## Architecture

### Clean Architecture layers

```mermaid
flowchart LR
    subgraph Presentation
        AuthApi[Quites.Auth.Api<br/>register, login, me]
        Api[Quites.Api<br/>groups, expenses, balances]
        Web[Quites.Web.Common<br/>JWT, errors, CORS, Swagger]
    end
    Infra[Quites.Infrastructure<br/>EF Core, PostgreSQL,<br/>repositories, PBKDF2, JWT]
    App[Quites.Application<br/>use cases, DTOs,<br/>validation, interfaces]
    Domain[Quites.Domain<br/>entities and business rules]

    AuthApi --> Web
    Api --> Web
    Web --> App
    Web --> Infra
    Infra --> App
    App --> Domain
```

Dependencies only point inwards. **Domain** has no dependencies at all. **Application** defines the interfaces it needs (`IUserRepository`, `IPasswordHasher`, `ITokenService`...) and **Infrastructure** implements them (dependency inversion), so the business rules never reference EF Core, PostgreSQL or ASP.NET.

| Project | Responsibility |
|---|---|
| `Quites.Domain` | Entities (`User`, `Group`, `Expense`) and pure business rules: `Splitter` (equal, amounts, percentages or shares, to the cent), `BalanceCalculator` (net balances), `DebtSimplifier` (suggested payments). |
| `Quites.Application` | Use cases (`AuthService`, `GroupService`, `ExpenseService`, `BalanceService`), DTOs, FluentValidation validators, authorization rules (who can see or change what) and application exceptions. |
| `Quites.Infrastructure` | EF Core `DbContext` and mappings, migrations, repositories, PBKDF2 password hashing, JWT issuing, demo copies. |
| `Quites.Web.Common` | Shared web plumbing for both APIs: JWT validation, exception to ProblemDetails mapping, CORS, Swagger, base controller. |
| `Quites.Auth.Api` | Identity provider: issues tokens. |
| `Quites.Api` | Resource server: validates tokens and serves groups, expenses and balances. |
| `web/` | Angular 22 frontend. |

### Two APIs: identity provider and resource server

The exercise asks for a second API for users and login. The split also follows a common real-world pattern:

- **Quites.Auth.Api** knows about passwords and *issues* JWTs.
- **Quites.Api** never sees a password. It only *validates* JWTs and serves the business data.

Both read the same `Jwt` settings. In this exercise they share one database and a symmetric key; see the [trade-offs](#design-decisions-and-trade-offs) for how this would change in production.

### Database

```mermaid
erDiagram
    users ||--o{ group_members : "is member"
    groups ||--o{ group_members : has
    users ||--o{ groups : manages
    groups ||--o{ expenses : has
    users ||--o{ expenses : paid
    expenses ||--o{ expense_shares : "split into"
    users ||--o{ expense_shares : owes

    users {
        uuid id PK
        varchar name
        varchar email UK
        varchar password_hash
        timestamptz created_at
    }
    groups {
        uuid id PK
        varchar name
        uuid owner_user_id FK
        char currency
        timestamptz created_at
    }
    group_members {
        uuid group_id PK,FK
        uuid user_id PK,FK
        timestamptz created_at
    }
    expenses {
        uuid id PK
        uuid group_id FK
        varchar description
        numeric amount
        date date
        uuid paid_by_user_id FK
        varchar split_method
        timestamptz created_at
    }
    expense_shares {
        uuid expense_id PK,FK
        uuid user_id PK,FK
        numeric amount
        numeric value
    }
```

- Money is `numeric(12,2)`, never floating point.
- `expense_shares.value` keeps what was entered for each person (amount, percentage or shares), so a split can be edited as it was typed; it is null for an equal split.
- Deleting a group cascades to its memberships, expenses and shares. Users are never deleted by cascade.
- `users.email` has a unique index: the real guarantee against duplicate sign-ups, even when two requests race.
- Tables and columns use PostgreSQL's snake_case convention.

### Frontend

```
web/src/app/
  core/       auth (signal-based service, JWT interceptor, route guards), typed API clients, models, ProblemDetails helpers, i18n
  features/   auth/, groups/, expenses/, balances/, settings/, summary/ (by category, CSV), join/ (invite links): one folder per feature, lazy-loaded pages
  shared/     reusable dialogs
```

- Standalone components, **signals** for state and `rxResource` for loading, error and data states.
- Angular Material, responsive from 360px phones to desktop.
- The interceptor attaches the token **only to our own APIs**, and ends the session if the API rejects the token.
- **Three languages** (Portuguese, English, Spanish) with [Transloco](https://jsverse.gitbook.io/transloco). On the sign-in screens a language menu in the top bar (once signed in, the Settings page) switches every text, date and amount right away, without reloading, and the choice is remembered. The first time, the app follows the device language.
  - Texts live in `core/i18n/`: `en.ts` defines the keys, and the `Translation` type makes a missing key in `pt-BR.ts` or `es.ts` a compile error. They ship inside the bundle, so they also work offline in the mobile app.
  - The APIs answer errors in English, so the app shows its own translated message, picked by HTTP status and screen (`errorKey` in `core/http/problem-details.ts`).
- **Settings page** (the account icon in the top bar): change your name and password, Pix key, appearance (same as the device, light or dark; remembered on the device), language, sign out and delete the account. Colors use CSS `light-dark()`, so the whole app follows the chosen scheme.
- **Categories** (`core/categories`): the app picks an expense's category from words in its description, in the three languages ("Uber", "jantar", "Airbnb"…), until one is chosen by hand; only a hand-picked category is stored. The summary and the CSV export are built in the browser from the expenses already loaded.
- **Receipts:** photos are shrunk in the browser (longest side 1600 px, JPEG) before upload, so a 5 MB phone photo becomes a few hundred KB. The API keeps them in Cloudflare R2 (S3-compatible API), under `receipts/{group}/{expense}/`, and deletes them with their expense or group.
- **Sessions:** logging in returns an access token (one hour) and a refresh token (60 days, stored hashed, rotated on each use). The interceptor renews the access token shortly before it expires, and retries once when an API rejects it, so the app stays logged in as long as it is opened at least every two months. Changing or resetting the password, and deleting the account, end every session.
- **Search and filters:** the expense list searches the description, the category and who paid (ignoring accents), and filters by category and by person, showing how many match and their total.
- **Slow server:** on Render's free plan an idle API sleeps. When a request takes more than 3 seconds, a banner says the server is waking up (`ServerWait`) instead of the page looking stuck.
- **Look:** rounded, soft components: cards on a tonal background instead of outlines, rounded text fields with a focus ring, rounded menus and messages (shape tokens in `styles.scss`).
- **Photos:** shrunk in the browser (profile 512 px, cover 1600 px) and stored in R2 like receipts. Reading them needs the token, so `PhotoCache` fetches each one once and keeps an object URL; `<app-avatar>` shows the photo, else the initials.
- **Installable web app (PWA):** a manifest (`public/manifest.webmanifest`, icons in `public/icons`) and Angular's service worker (`ngsw-config.json`, production builds only) let people install Quites from the browser, with its own icon and full screen, and open it even with a bad connection (the data still comes from the APIs). `AppInstall` keeps the browser's install offer for the "Install" card (login, groups and settings pages), shows the steps on iPhone (Share → Add to Home Screen), and offers to reload when a new version is ready. `render.yaml` serves the service worker files with `Cache-Control: no-cache`.
- **Sharing and files:** in the Android app, invite links and exported files go through the system share sheet (`@capacitor/share`, `@capacitor/filesystem`); in browsers, the Web Share API or the clipboard, and a normal download.
- **Pix** (`core/pix/pix.ts`): keys are typed by kind (CPF, CNPJ, phone, e-mail, random) and stored normalized; the API checks the same rules (`PixKeys` in the domain, CPF and CNPJ check digits included). The payment code is a static BR Code (the Central Bank's EMV format with a CRC-16 checksum) built in the browser and drawn as a QR code with [uqr](https://github.com/unjs/uqr); no bank integration is needed. "I paid" records the payment.

---

## API reference

All errors use the [RFC 9457 ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) format. Validation errors include an `errors` object keyed by camelCase field name.

### Auth API (`:5090`)

| Method | Route | Auth | Success | Errors |
|---|---|---|---|---|
| GET | `/api/health` | public | 200 | |
| POST | `/api/auth/register` | public | 202 `{ email }` | creates the account and e-mails a 6-digit code (in the `Accept-Language` language); no token until it is confirmed. Signing up again before confirming starts over. 400 validation, 409 e-mail taken, 503 e-mail not sent |
| POST | `/api/auth/verify-email` | public | 200 + token | `{ email, code }`: confirms the e-mail and logs in. 400 wrong, expired or used-up code (5 wrong tries) |
| POST | `/api/auth/resend-verification` | public | 204 | `{ email }`: a new code, at most one a minute. Always 204, so it reveals nothing |
| POST | `/api/auth/login` | public | 200 + token | 400, 401 invalid credentials, 403 `Email not confirmed` (a new code is sent) |
| POST | `/api/auth/forgot-password` | public | 204 | `{ email }`: e-mails a reset code. Always 204, whether the e-mail has an account or not |
| POST | `/api/auth/reset-password` | public | 200 + token | `{ email, code, newPassword }`: sets the password (and confirms the e-mail) and logs in. 400 wrong code or weak password |
| POST | `/api/auth/demo` | public | 200 + token | creates a private demo copy and logs in as its Alice; 429 too many attempts |
| DELETE | `/api/auth/demo` | token | 204 | deletes the current user's demo copy (nothing for a real account) |
| POST | `/api/auth/refresh` | public | 200 + token | `{ refreshToken }`: a new session (access and refresh token); each refresh token works once. 401 unknown, expired or already used (reusing one ends every session of that user) |
| POST | `/api/auth/logout` | public | 204 | `{ refreshToken }`: ends that session |
| GET | `/api/auth/me` | token | 200 user | 401 |
| PUT | `/api/auth/me` | token | 200 user | `{ name }`: renames the account. 400 validation |
| POST | `/api/auth/change-password` | token | 204 | `{ currentPassword, newPassword }`. 400 wrong current password or weak new one, 403 demo account |
| PUT | `/api/auth/me/pix-key` | token | 200 user | `{ pixKey }` normalized, or null/empty to remove it. 400 not a valid key. Only the user's own profile carries `pixKey` |
| POST | `/api/auth/delete-account` | token | 204 | `{ password }`. Erases e-mail, password and Pix key; leaves groups with a zero balance, stays (as `isDeleted`) where money is still owed, hands managed groups over. 400 wrong password, 403 demo account |

### Expenses API (`:5080`), every route requires a token

| Method | Route | Success | Notes |
|---|---|---|---|
| GET | `/api/groups` | 200 | groups the user belongs to |
| POST | `/api/groups` | 201 + `Location` | `{ name, currency? }`; the creator becomes the first member. Without a currency, expenses and payments are rejected (400) until one is set |
| GET | `/api/groups/{groupId}` | 200 | members only, otherwise 404 |
| PUT | `/api/groups/{groupId}` | 200 | `{ name, currency? }`: rename or set the currency, **manager only** (403 for other members); the currency only changes while there are no expenses or payments (409) |
| DELETE | `/api/groups/{groupId}` | 204 | **manager only**, deletes its expenses too |
| POST | `/api/groups/{groupId}/members` | 200 | `{ email, name? }`: add someone by e-mail. Without an account, they are invited: added as not confirmed (`emailConfirmed: false`) and e-mailed a link to sign up; signing up with that e-mail turns it into their account |
| DELETE | `/api/groups/{groupId}/members/{userId}` | 204 | leave (own id) or remove someone (**manager only**, 403); the person's balance must be zero (409). The last member leaving deletes the group |
| PUT | `/api/groups/{groupId}/owner` | 200 | `{ userId }`: hand the group over to another member, **manager only** |
| PUT / DELETE | `/api/groups/{groupId}/photo` | 204 | cover photo (multipart `file`, JPEG, PNG or WebP up to 2 MB). **Manager only** |
| GET | `/api/groups/{groupId}/photo` | 200 file | members only; the app adds `?v={photoId}` so a new photo isn't cached as the old one |
| PUT / DELETE | `/api/me/photo` | 200 user | the current user's photo (same rules as the cover); 403 in the demo |
| GET | `/api/users/{userId}/photo` | 200 file | the user's own, or someone they share a group with (404 otherwise) |
| GET | `/api/groups/{groupId}/invite` | 200 `{ code }` | the invite code (created the first time); the app shares `/join/{code}`. Any member |
| POST | `/api/groups/{groupId}/invite` | 200 `{ code }` | a new code, so older links stop working. **Manager only** |
| GET | `/api/invites/{code}` | 200 | `{ groupId, name, memberCount, alreadyMember }`; 404 wrong or replaced code (and demo copies, which stay sealed off) |
| POST | `/api/invites/{code}/join` | 200 group | joins the group (nothing changes if already a member) |
| GET | `/api/groups/{groupId}/expenses` | 200 | newest first |
| POST | `/api/groups/{groupId}/expenses` | 201 + `Location` | `{ description, amount, date, paidByUserId, split?, category? }`. `category` is one of `groceries`, `restaurants`, `drinks`, `transport`, `fuel`, `lodging`, `travel`, `housing`, `utilities`, `entertainment`, `shopping`, `health`, `other`, or null to let the app pick it from the description. `split` is `{ method, participants: [{ userId, value? }] }` with `method` `Equal`, `Exact`, `Percentage` or `Shares`; without it, equally among all current members |
| GET | `/api/expenses/{expenseId}` | 200 | |
| PUT | `/api/expenses/{expenseId}` | 200 | same body as creating; splits again |
| DELETE | `/api/expenses/{expenseId}` | 204 | deletes its receipt too |
| PUT | `/api/expenses/{expenseId}/receipt` | 200 expense | multipart `file`: JPEG, PNG, WebP or PDF up to 5 MB (400 otherwise), replacing any previous one. 403 in the demo, 503 without storage |
| GET | `/api/expenses/{expenseId}/receipt` | 200 file | the receipt itself; 404 without one |
| DELETE | `/api/expenses/{expenseId}/receipt` | 200 expense | removes it |
| GET | `/api/groups/{groupId}/balances` | 200 | balances (expenses and recorded payments) and suggested transfers. On the caller's own transfers, in groups in BRL, `toPixKey` has the receiver's Pix key |
| GET | `/api/groups/{groupId}/settlements` | 200 | payments between members, newest first |
| POST | `/api/groups/{groupId}/settlements` | 201 + `Location` | `{ fromUserId, toUserId, amount, date }`: both must be members; the payer must owe money, the receiver must be owed, and the amount can't be more than either (409) |
| GET | `/api/settlements/{settlementId}` | 200 | |
| DELETE | `/api/settlements/{settlementId}` | 204 | any member, to undo a mistake |

**Why 404 and not 403 for non-members?** Answering "forbidden" would confirm that the group exists. Outsiders get 404 for any id. 403 is only returned to members who can see the group but may not perform the action.

---

## Tests

```bash
dotnet test                       # backend: 459 tests (Docker must be running)
cd web && npm test                # frontend: 177 tests (watch mode)
cd web && npm run test:ci         # frontend, single run
```

| Project | Kind | What it covers |
|---|---|---|
| `Quites.Domain.Tests` (164) | unit | splitting to the cent (equal, amounts, percentages, shares), balances, debt simplification, entity invariants, Pix keys |
| `Quites.Application.Tests` (195) | unit, NSubstitute fakes | use cases, authorization rules (who manages, leaving with a zero balance), e-mail codes (expiry, attempts, cooldown), account deletion, invites, receipts, photos, Pix keys shown only to whoever pays, refresh token rotation, validators |
| `Quites.Infrastructure.Tests` (39) | integration, **real PostgreSQL via Testcontainers** | mappings, repositories, cascades, unique e-mail, demo copies (create, delete, clean up, shared pictures); PBKDF2, JWT and Brevo sender unit tests |
| `Quites.Auth.Api.Tests` (21) | end-to-end HTTP, `WebApplicationFactory` + Testcontainers | status codes, ProblemDetails, tokens, e-mail confirmation and password reset (with a fake e-mail sender), refresh and logout, login rate limit |
| `Quites.Api.Tests` (40) | end-to-end HTTP, `WebApplicationFactory` + Testcontainers | full CRUD lifecycle, access rules, balances, invite links, receipt and photo upload and download, production startup |
| `web` (177) | unit, Vitest | auth service, session storage, interceptor (token renewal), guards, API clients, i18n, theme, split preview, categories, CSV export, Pix keys and payment code (checked against the Central Bank's example), pages and dialogs |

**TDD.** Every backend layer was written test-first. The git history shows each step as a `test:` commit (failing tests and stubs) followed by a `feat:` commit (implementation).

**Why integration tests against a real database?** An in-memory provider doesn't enforce unique indexes, cascades or `numeric` precision. Testcontainers starts a disposable PostgreSQL 16, the same engine as production, and destroys it after the run.

**CI.** GitHub Actions runs on every push (`.github/workflows/ci.yml`): the backend tests (with a table of results on the run's page), the frontend format check, tests and production build, and then the Android app (a debug APK kept for a week, to install by hand).

---

## Design decisions and trade-offs

| Decision | Why | Trade-off / production alternative |
|---|---|---|
| PostgreSQL in Docker | Same setup on every OS; the SQL Server image does not run well on Apple Silicon. | Needs Docker. |
| Business rules in the Domain, orchestration in Application | Rules are tested without a database or HTTP; controllers stay one line each. | More projects than a simple CRUD would need. |
| Validation twice: FluentValidation + domain invariants | Validators give friendly per-field errors; the domain guarantees an entity can never be invalid. | Some rules are written twice. |
| Splits in whole cents: leftover cents to the largest fractions, ties to the lowest ids | Shares always add up to the exact amount; same input, same result. The app previews each part with the same rule. | The preview duplicates the rule in TypeScript (covered by tests on both sides). |
| Leaving a group needs a zero balance | Nobody disappears owing money; past expenses keep the person's shares, so history stays right. | An expense with a former member can't be edited back to include them. |
| Greedy debt simplification | Guarantees at most *n − 1* payments and is easy to reason about. | The true minimum is NP-hard; not worth it for small groups. |
| PBKDF2-SHA256, 600,000 iterations, versioned hash format | Follows the current OWASP recommendation; the version and iteration count are stored, so the cost can be raised later. | Argon2id would be stronger but needs a third-party library. |
| JWT signed with HS256, shared by both APIs | Simple to run locally. | In production: **RS256** (only the Auth API holds the private key) or an identity provider such as Keycloak or Entra ID. |
| One database for both APIs | Simpler for the exercise. | In production the Auth API would own the users table. |
| Token stored in `localStorage` in the browser, in the device's secure storage in the mobile app | Browser: simple, survives a refresh; tokens are short-lived (60 min) and Angular escapes template output. Mobile: encrypted by the Android Keystore / iOS Keychain, out of reach of other apps and backups. | In the browser, an httpOnly cookie avoids XSS token theft but needs CSRF protection. No refresh tokens yet. |
| Quites.Api migrates on startup (Development, and the Render deploy via `Database:MigrateOnStartup`) | One command to a working app, and a push is enough to update the hosted database; only one API migrates, so there is no race. | A failed migration stops the deploy, and every migration must work with the previous code for the minute both versions run. With real users, migrations would run as a reviewed step (`dotnet ef migrations script --idempotent`). |
| Secure-by-default authorization | A fallback policy requires a token on every endpoint unless it is marked `[AllowAnonymous]`. | |

---

## What I would improve next

- Mobile: the iOS build, and a release build without the development-only cleartext settings.
- Refresh tokens and RS256 keys.
- Pagination on the expense list.
- Error codes in the API responses, so the app no longer has to infer the message from the HTTP status.
- Converting between currencies (today each group has one currency, and expenses in another one are entered already converted).
- End-to-end browser tests (Playwright) for the main user journey.
- Containerize the APIs and the frontend for a one-command `docker compose up`.

---

## Use of GenAI

This project was built with an AI pair-programmer (Claude). How the AI was used, where its output was validated, corrected or rejected, and the separate task-management-API exercise are documented in [`docs/genai.md`](docs/genai.md).
