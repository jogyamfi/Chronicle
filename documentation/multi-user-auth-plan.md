# Plan: Multi-user support and social login

## Goal

Turn Chronicle from a single-user, unauthenticated application into a multi-user
application where every book and all of its contents belong to a workspace, and
every workspace has one or more member users. Authentication is delegated to
external social identity providers (Google, Microsoft, Apple, Facebook, X,
LinkedIn) so Chronicle never stores passwords. A configuration flag controls
whether a successful social login is allowed to create a brand-new account
automatically, or whether the account must already exist / be invited / be
approved first.

## Confirmed scope

| Area | Decision |
| --- | --- |
| Providers | Google, Microsoft, Apple, Facebook, X (Twitter), LinkedIn |
| Audience | Open public signup on the internet |
| Sharing | Not in v1, but the data model must support it without a later schema migration |
| Identity stack | Lean custom `User` + `UserLogin` tables, social login only, no passwords |
| Databases | All three providers stay supported (Sqlite, Postgres, SqlServer) |
| Existing data | None to preserve; seed/dev data may be reset |

## Current state

- **No authentication at all.** `Program.cs` calls `UseAuthorization()` but never
  registers an authentication scheme, and there is no `UseAuthentication()`.
  There is no ASP.NET Identity, no cookie scheme, no `ClaimsPrincipal` usage
  anywhere in application code.
- **No owner concept in the model.** `BaseEntity` is `Id`, `CreatedAt`,
  `UpdatedAt` only. `Book` is the single aggregate root; every other entity
  hangs off it directly (`Part`, `Chapter`, `Character`, `Location`, `Tag`,
  `PlotThread`, `TimelineEvent`) or transitively (`Scene` via `Chapter`,
  `Snapshot`/`WritingSession` via `Scene`).
- **`Note` has no foreign key at all** — it is polymorphic
  (`EntityType` + `EntityId`) and cannot be scoped to a book without a lookup.
  `Scene` has no `BookId` either; it reaches a book only via `Chapter`.
- **No global query filters.** `AppDbContext.OnModelCreating` configures keys,
  lengths, indexes and cascades, but zero `HasQueryFilter` calls.
- **Route ids are fully trusted.** Pages and services accept raw `bookId`,
  `sceneId`, `snapshotId`, `tagId` and query them directly. Today that is
  harmless; the moment a second user exists, every one of these is an IDOR.
- **"Current book" is a cookie.** The static `CurrentBook` helper reads the
  `CurrentBookId` cookie and falls back to the first book by title. It is a
  convenience, not a security boundary.
- **`SaveChanges` already has an interception point.** `StampTimestamps()` walks
  `ChangeTracker.Entries<BaseEntity>()` — the natural place to stamp ownership.
- **Schema changes are expensive.** Every model change needs three
  `dotnet ef migrations add` runs (Sqlite / Postgres / SqlServer) *and* three
  hand-maintained scripts in `sql/` updating. SQL Server already required manual
  `ON DELETE NO ACTION` edits to dodge error 1785 (multiple cascade paths).
- **No test project exists**, so there is no safety net for a refactor of this
  size.

---

## Design decisions

### Decision 1 — Identity stack

| Option | What it is | Pros | Cons |
| --- | --- | --- | --- |
| **A. Lean custom identity (SELECTED)** | Two tables (`User`, `UserLogin`) + cookie auth + external OAuth handlers only. No passwords, no Identity framework. | Smallest schema footprint (matters at 3 migrations + 3 SQL scripts per change); full control; no unused password/2FA/token tables. | Hand-roll account linking, sign-in flow, and any future roles. |
| **B. ASP.NET Core Identity** | `IdentityDbContext<AppUser>`, `AddIdentity` + `AddExternalLogin`. | Battle-tested; account linking, lockout, 2FA, roles, token store for free; scaffoldable UI. | ~7 extra tables to add to three migration histories and three hand-written SQL scripts; brings password machinery you do not want; `AppDbContext` must change base class. |
| **C. External IdP (Auth0 / Entra External ID / Keycloak)** | One OpenID Connect handler; the IdP owns users, social federation, MFA, and the "auto-register" toggle. | Almost no auth code or schema; social providers configured once in the IdP; strongest security posture per effort. | External dependency and cost; local dev needs a tenant; you still need a local `User` row to hang books off. |

**Option A is selected.** Rationale: social-only login means no password
surface, Chronicle only needs "who may touch this workspace", and the
schema-change cost in this repo is genuinely high (three migrations plus three
hand-written SQL scripts per change). The `User` + `UserLogin` shape is
deliberately Identity-compatible, so moving to B or C later is a data copy, not
a redesign. Keep Option C in mind if MFA, passkeys, or enterprise SSO ever
become requirements — with six providers to maintain, an IdP starts to pay for
itself.

**Schema:**

- `User` : `Id` (int, `BaseEntity`), **`Email?` (nullable, unique when present,
  normalised lowercase)**, `DisplayName`, `AvatarUrl?`, `Status`
  (`UserStatus`), `IsAdmin`, `LastLoginAt?`.
- `UserLogin` : `Id`, `UserId` (FK, cascade), `Provider` (`"Google"`,
  `"Microsoft"`, `"Apple"`, `"Facebook"`, `"X"`, `"LinkedIn"`), `ProviderKey`
  (the provider's stable subject id), `ProviderEmail?`, `EmailVerified`,
  `LinkedAt`. **Unique index on `(Provider, ProviderKey)` — this pair, not the
  email, is the identity.**
- `Invitation` (needed for workspace sharing later, and for `InviteOnly` mode):
  `Id`, `Email`, `Token`, `WorkspaceId?`, `CreatedByUserId`, `ExpiresAt`,
  `AcceptedAt?`, `AcceptedByUserId?`.
- `enum UserStatus { Active = 0, PendingApproval = 1, Disabled = 2 }`.

`Email` must be nullable because **X does not return an email address** without
elevated API access, and Facebook can omit it for phone-only accounts. Any
feature keyed on email (domain allow-lists, invitations, notifications, "link my
other provider") must degrade gracefully for those users.

### Decision 2 — Ownership model

| Option | Shape | Pros | Cons |
| --- | --- | --- | --- |
| **1. Owner on `Book` only** | `Book.OwnerUserId`; everything else scoped by walking navigations. | One column, one index, one migration per provider. | Query filters need 1–3 hops (`s.Chapter.Book.OwnerUserId`), producing correlated subqueries on hot paths; **`Note` cannot be filtered at all** (no FK); join tables unfilterable; a missed hop is a silent data leak; no path to sharing. |
| **2. Denormalised `OwnerUserId` on every entity** | `BaseEntity.OwnerUserId`, stamped in `SaveChanges`, single-column global filter. | Simple, fast, index-friendly. | Hard-codes "one user owns everything"; adding sharing later means a second migration across all 12 tables plus a rewrite of every filter. |
| **3. Denormalised `WorkspaceId` + membership (SELECTED)** | `Workspace` and `WorkspaceMember` entities; `BaseEntity.WorkspaceId` denormalised onto every content table; filter is `e.WorkspaceId == currentWorkspaceId`, with membership validated once per request. | Same single-column, index-friendly filter as option 2, but sharing becomes UI + invitations only — **no schema migration to content tables ever again**; roles give read-only collaborators. | One extra indirection and two extra tables now; the active-workspace resolution becomes a security-critical code path. |

**Option 3 is selected**, because sharing is a stated future requirement and it
costs essentially the same as option 2 today. The important trick is that the
global query filter still compares a **single denormalised column** rather than
running a membership subquery on every query:

- `Workspace` : `Id`, `Name`, `CreatedByUserId`. Every user gets one personal
  workspace automatically at provisioning time.
- `WorkspaceMember` : `Id`, `WorkspaceId`, `UserId`, `Role`
  (`WorkspaceRole { Owner = 0, Editor = 1, Viewer = 2 }`), `JoinedAt`. Unique
  index on `(WorkspaceId, UserId)`.
- `BaseEntity.WorkspaceId` (non-nullable) on every content entity, plus the
  seven join entities.
- `ICurrentWorkspaceAccessor` resolves the active workspace once per request
  (from a cookie, defaulting to the user's personal workspace), **verifies
  membership against the database**, caches the id and role for the request,
  and exposes them. The query filter then reads only that cached id.

Why not filter with `e.Workspace.Members.Any(m => m.UserId == uid)`: it appends
a correlated subquery to literally every query in the application. Validating
membership once per request and filtering on the resolved id gives the same
guarantee for one lookup.

**v1 behaviour:** exactly one workspace per user, role `Owner`, no sharing UI,
no workspace switcher. The tables exist and are populated; the collaboration
features are simply not built yet.

**Write permission is not expressible as a query filter.** `Viewer` and
`Editor` restrictions must be enforced separately — reject writes in
`SaveChanges` when the request's role is `Viewer`, and gate mutating handlers
with an authorization policy. Not needed in v1, but build the `SaveChanges`
guard now so it cannot be forgotten later.

**Join tables** (`SceneTag`, `SceneCharacter`, `SceneLocation`,
`PlotThreadScene`, `ChapterTag`, `CharacterTag`, `LocationTag`) do not derive
from `BaseEntity` and have composite keys. Give them a `WorkspaceId` too rather
than relying on them only ever being reached through a filtered principal —
`EntityTagService` and `SceneLinkService` query them directly today, and the
filter must not depend on a code-review promise.

### Decision 3 — Auto-registration flag

A plain boolean is the minimum, but the useful shape is an enum with a boolean
alias for the common case:

```
"Authentication": {
  "RegistrationMode": "Open" | "InviteOnly" | "ApprovalRequired" | "Closed",
  "AllowedEmailDomains": [ "example.com" ],
  "FirstUserBecomesAdmin": true
}
```

- **`Open`** — the requested "auto-register" behaviour. First successful social
  login creates an `Active` user and signs them straight in.
- **`InviteOnly`** — a login only provisions an account if a matching unexpired
  `Invitation` exists for that verified email; otherwise the user is bounced to
  `/Account/InviteRequired`.
- **`ApprovalRequired`** — the account is created with `Status =
  PendingApproval`, the user sees `/Account/PendingApproval`, and an admin
  activates them. Good middle ground for a small private instance.
- **`Closed`** — no provisioning at all; only pre-existing users can sign in.
  Everyone else gets `/Account/RegistrationClosed`.

**Default is `Open`**, matching the confirmed open-public-signup scope. The
other three modes still earn their place: they are the kill switch if the
instance is ever abused, and `InviteOnly` shares an `Invitation` table with
workspace sharing, so it is nearly free.

`AllowedEmailDomains` is an orthogonal allow-list applied in every mode except
`Closed`, and is empty by default for public signup. Decide explicitly what it
does for a user with **no email** (X, some Facebook accounts) — recommended:
when the list is non-empty, reject emailless logins, since the allow-list is by
definition a restriction. `FirstUserBecomesAdmin` solves the bootstrap problem
for `ApprovalRequired` and for reaching the admin pages at all.

If you prefer the literal single flag, `"AutoRegisterExternalUsers": true` maps
to `Open` and `false` maps to `Closed` — the enum is a superset, so starting
with the boolean and widening later costs nothing.

Because signup is public, provisioning is an abuse surface: rate-limit it, cap
workspaces and books per user, and expect throwaway accounts.

### Decision 4 — Account linking

Linking two providers by matching email address is an account-takeover vector if
the provider does not verify the email. Rules:

- Look up by `(Provider, ProviderKey)` first — that is the only stable
  identifier, and the only one every provider supplies.
- Fall back to email match **only** when the provider asserts a verified email
  (Google, Microsoft, LinkedIn, and Apple do). Facebook's email is not reliably
  verified and X usually supplies none, so **never auto-link those** — they
  always create a new account.
- Offer explicit "link this provider" from an authenticated account page for
  everything that cannot be auto-linked. This is the only safe path for X and
  Facebook users, and it should be discoverable, or people will silently end up
  with duplicate accounts.
- Apple Private Relay addresses (`...@privaterelay.appleid.com`) are stable per
  app but will never match another provider's email. Treat them as verified but
  unlinkable.

### Decision 5 — Providers and secrets

Six providers is a real maintenance surface; each has its own quirk that will
cost time if it is discovered late.

| Provider | Package / approach | Watch out for |
| --- | --- | --- |
| Google | `Microsoft.AspNetCore.Authentication.Google` | Straightforward; verified email always present. Start here. |
| Microsoft | `Microsoft.AspNetCore.Authentication.MicrosoftAccount` | Decide whether work/school accounts are allowed as well as personal. |
| Facebook | `Microsoft.AspNetCore.Authentication.Facebook` | Requires the `email` scope **and** Meta app review before public use; email can still be absent. |
| Apple | `AspNet.Security.OAuth.Apple`, or `AddOpenIdConnect` with `response_mode=form_post` | The client secret is an **ES256 JWT that expires (6 months max)** and must be generated from a `.p8` key — needs a secret-generation service and a rotation plan. Name and email are returned **only on the very first authorization**, so they must be captured then or lost. Requires a real HTTPS redirect URI, so local dev needs a tunnel. |
| X (Twitter) | `AspNet.Security.OAuth.Twitter` (OAuth 2.0 + PKCE) | **No email** without elevated API access. `response_mode=form_post` is not used; PKCE is mandatory. |
| LinkedIn | `AspNet.Security.OAuth.LinkedIn`, or plain OIDC | The "Sign In with LinkedIn using OpenID Connect" product must be enabled on the app; the older v2 profile API is retired. |

Register a provider only when its `ClientId` is present in configuration, so a
dev machine with one provider configured still boots, and the login page renders
buttons from the registered scheme list rather than a hard-coded list.

Secrets live in **user-secrets** locally and **environment variables / key
vault** in production — never in `appsettings.json`, which is committed. Apple
additionally needs the `.p8` private key stored as a secret, not a file in the
repo.

**Sequencing suggestion:** ship Google + Microsoft first (lowest friction,
verified emails, exercise the whole pipeline), then LinkedIn, then Facebook
(app review lead time), then Apple and X last (the two that force the schema and
linking compromises).

---

## Phase 0 — Test project first

This refactor touches every entity and every service, and there is no regression
coverage today. Create `tests/Chronicle.Tests` (xUnit + `Microsoft.AspNetCore.
Mvc.Testing` + EF in-memory/SQLite) **before** Phase 4, add it to
`Chronicle.sln`, and cover the current behaviour of `BinderService`,
`SearchService`, `StatsService` and `SnapshotService` so the scoping change has
something to break against.

## Phase 1 — Identity and workspace schema

- Add `Models/User.cs`, `Models/UserLogin.cs`, `Models/Workspace.cs`,
  `Models/WorkspaceMember.cs`, `Models/Invitation.cs`; add `UserStatus` and
  `WorkspaceRole` to `Models/Enums.cs`.
- Add the matching `DbSet`s to `AppDbContext`; configure max lengths, a filtered
  unique index on `User.Email` (unique **when not null** — Postgres and SQLite
  support partial indexes; SQL Server needs
  `WHERE [Email] IS NOT NULL`), a unique index on
  `UserLogin(Provider, ProviderKey)`, a unique index on
  `WorkspaceMember(WorkspaceId, UserId)`, and cascade delete from `User` to
  `UserLogin`.
- Generate the migration in all three projects; check the SQL Server one for new
  cascade paths (`User` → `WorkspaceMember` → `Workspace` is a classic error
  1785 diamond) and downgrade to `ON DELETE NO ACTION` where needed.
- Update `sql/chronicle-sqlite.sql`, `sql/chronicle-postgres.sql`,
  `sql/chronicle-sqlserver.sql` by hand to match.

## Phase 2 — Authentication wiring

- Add packages: `Microsoft.AspNetCore.Authentication.Google`,
  `Microsoft.AspNetCore.Authentication.MicrosoftAccount`,
  `Microsoft.AspNetCore.Authentication.Facebook`, `AspNet.Security.OAuth.Apple`,
  `AspNet.Security.OAuth.Twitter`, `AspNet.Security.OAuth.LinkedIn`.
- Add `Configuration/AuthenticationOptions.cs` binding an `Authentication`
  section: `RegistrationMode`, `AllowedEmailDomains`, `FirstUserBecomesAdmin`,
  and a `Providers` dictionary of `{ ClientId, ClientSecret }` (plus Apple's
  `TeamId`, `KeyId`, `PrivateKey`).
- Add `Configuration/AuthenticationServiceCollectionExtensions.cs` with
  `AddChronicleAuthentication(...)` mirroring the existing
  `AddChronicleDatabase(...)` pattern: cookie as default scheme
  (`HttpOnly`, `Secure`, `SameSite=Lax`, sliding 14-day expiry,
  `LoginPath = /Account/Login`, `AccessDeniedPath = /Account/Denied`), then one
  handler per **configured** provider.
- Add an Apple client-secret generator (ES256 JWT from the `.p8` key) with
  caching and automatic regeneration before expiry.
- Insert `app.UseAuthentication()` **before** `app.UseAuthorization()` in
  `Program.cs`.
- Add `Pages/Account/`: `Login` (renders a button per registered scheme),
  `ExternalLogin` (challenge + callback handlers), `Logout`, `Denied`, plus the
  policy outcome pages (`PendingApproval`, `InviteRequired`,
  `RegistrationClosed`).

## Phase 3 — Registration policy and provisioning

- Add `Services/IUserProvisioningService` + `UserProvisioningService`:
  `ResolveOrProvisionAsync(ExternalLoginInfo)` returning a discriminated result
  (`SignedIn`, `PendingApproval`, `Rejected(reason)`).
- Implement the `RegistrationMode` switch, the `AllowedEmailDomains` check, the
  verified-email linking rules from Decision 4, and `FirstUserBecomesAdmin`.
- **Provisioning also creates the user's personal `Workspace` and an `Owner`
  `WorkspaceMember` row, in the same transaction as the `User` insert.**
- Handle the emailless case explicitly: `DisplayName` falls back to the
  provider handle, and the account page nudges the user to add a linked
  provider that supplies one.
- Refuse sign-in for `UserStatus.Disabled` and `PendingApproval`; sign out and
  redirect to the matching page.
- Add a minimal `Pages/Admin/Users` (list, approve, disable) guarded by an
  `Admin` policy.
- Write the resulting claims: `NameIdentifier` = local `User.Id`, `Email` when
  present, `Name`, plus an `admin` claim. Downstream code must read the
  **local** id, never the provider subject.

## Phase 4 — Workspace scoping on data

- Add `WorkspaceId` to `BaseEntity` and to the seven join entities.
- Add `Services/ICurrentUserAccessor` and `Services/ICurrentWorkspaceAccessor`
  (both scoped, wrapping `IHttpContextAccessor`); register
  `AddHttpContextAccessor()`. The workspace accessor resolves the active
  workspace, **verifies `WorkspaceMember` membership against the database**, and
  caches `(WorkspaceId, Role)` for the request.
- Inject it into `AppDbContext`; extend `StampTimestamps()` to stamp
  `WorkspaceId` on `Added` entities and mark it unmodified on `Modified`; add
  the `Viewer`-role write guard.
- In `OnModelCreating`, loop over `modelBuilder.Model.GetEntityTypes()` and
  apply the single-column global query filter to every scoped type; exclude
  `User`, `UserLogin`, `Workspace`, `WorkspaceMember`, `Invitation`.
- Index `WorkspaceId` on the high-traffic tables (`Books`, `Chapters`, `Scenes`,
  `Notes`, `Snapshots`, `WritingSessions`), or extend the existing composite
  indexes to lead with it.
- The filter must tolerate a null accessor so `dotnet ef migrations add` and the
  design-time factories still work.
- Migration plus three SQL script updates again.

## Phase 5 — Enforcement across pages and services

- Make authorization opt-out rather than opt-in:
  `AddRazorPages().AddRazorPagesOptions(o => o.Conventions.AuthorizeFolder("/"))`
  with `[AllowAnonymous]` on `Account/*`, `Error`, `Privacy`.
- Replace the static `CurrentBook` helper with a scoped
  `ICurrentBookAccessor` that validates the `CurrentBookId` cookie against the
  filtered `Books` set and clears it when the book is not in the active
  workspace.
- Audit every service that takes a raw id — `BinderService`, `SearchService`,
  `StatsService`, `ExportService`, `SnapshotService`, `EntityTagService`,
  `SceneLinkService` — and confirm the query filter covers it. The raw-SQL
  search providers (`SqliteSceneSearchProvider` FTS5,
  `PostgresSceneSearchProvider` tsvector, `SqlServerSceneSearchProvider`)
  **bypass query filters entirely** and must take and enforce `WorkspaceId`
  explicitly in their SQL — all three of them, since all three databases stay
  supported.
- HTMX: a 401/403 on a partial request would otherwise swap the login page into
  a fragment. Add a cookie-event handler that returns `HX-Redirect` for requests
  carrying the `HX-Request` header instead of a 302.
- `CoverImageService` writes into `wwwroot` — switch to GUID filenames under a
  per-user folder and validate ownership before `Delete(webPath)`.

## Phase 6 — Seed data and first-run experience

- There is no legacy data to preserve, so `WorkspaceId` is non-nullable from the
  first migration and there is no backfill step.
- **Remove the static seed** (`Book` 1, `Part` 1, `Chapter` 1, `Scene` 1 with
  fixed `2024-01-01` timestamps) from `AppDbContext.SeedData`. Those rows have
  no workspace and would be invisible — or worse, visible to everyone if the
  filter is ever misapplied.
- Replace it with a runtime "starter content" step in provisioning: optionally
  create a first book in the new user's personal workspace so the binder is not
  empty on first sign-in.
- Regenerate the three migrations and the three `sql/` scripts without the seed
  inserts.

## Phase 7 — Account UX and lifecycle

- `Pages/Account/Manage`: display name, avatar, linked providers, link/unlink an
  additional provider (never allow unlinking the last one). This is the primary
  remedy for X/Facebook users who cannot be auto-linked by email.
- Sign out, plus "delete my account" cascading to all data in workspaces the
  user solely owns — with an export-first prompt reusing `IExportService`.
  Public signup means GDPR/CCPA deletion and data-export requests are real
  obligations, not hypotheticals.
- Add the signed-in user (name, avatar, sign-out) to `_Layout.cshtml`.
- Leave hooks, but not UI, for workspace switching and member invitations.

## Phase 8 — Hardening and operations

- **Data protection keys** must be persisted (`PersistKeysToFileSystem` or the
  DB) or every restart invalidates all auth cookies and breaks OAuth
  correlation.
- **`UseForwardedHeaders`** if hosted behind a reverse proxy, otherwise the
  OAuth `redirect_uri` is generated as `http` and providers reject it. Apple in
  particular will not accept an http or localhost redirect at all.
- Rate-limit `/Account/*` and the provisioning path (ASP.NET Core rate limiting
  middleware), and cap workspaces/books/uploads per user — public signup means
  abuse is a matter of time.
- Structured logging for sign-in success/failure, provisioning decisions,
  account linking, and admin approvals.
- Publish a privacy policy and terms page — several providers (Apple, Facebook,
  LinkedIn) require a working privacy-policy URL during app review, and the
  existing `Privacy` page is the ASP.NET template placeholder.
- Set a calendar reminder for **Apple client-secret rotation** (6 months) and
  watch for provider app-review expiry.
- **SQLite stays supported but is not the public deployment target.** Enable WAL
  and a busy timeout, and document Postgres as the recommended provider for any
  deployment with concurrent authors; keep SQLite as the single-user/desktop and
  local-dev path.

## Phase 9 — Verification

- Provisioning matrix: each `RegistrationMode` × (known user / unknown user /
  disabled user / pending user / disallowed domain / verified email /
  unverified email / **no email at all**).
- **IDOR matrix**: as user B, request every route that takes an id belonging to
  user A's workspace — book, part, chapter, scene, character, location, tag,
  plot thread, note, snapshot, timeline event, export, stats, search — and
  assert 404 (not 403, to avoid confirming existence).
- Search-provider tests for all three databases specifically, since they bypass
  query filters.
- Manual smoke test of each of the six providers' real redirect flows, including
  Apple's first-vs-subsequent authorization difference.
- Run the full suite against all three database providers.

---

## Key risks / call-outs

- **Query filters are the whole security model.** Any raw SQL,
  `IgnoreQueryFilters()`, or `FromSqlRaw` call silently bypasses them — the
  three scene-search providers already do exactly this.
- **The active-workspace resolution is the new crown jewel.** If it can be
  influenced by unvalidated user input, every query filter in the application
  trusts a value the attacker chose. Membership must be re-checked from the
  database each request, not read from a cookie or a claim.
- **Three migration histories and three hand-maintained SQL scripts** per schema
  change, and this plan has at least two schema changes. Budget for the SQL
  Server cascade-path workaround (error 1785) on the new `User` / `Workspace` /
  `WorkspaceMember` relationships, and note that the filtered-unique-index
  syntax for nullable `Email` differs across all three providers.
- **No existing tests** — hence Phase 0. A refactor touching every entity and
  every service with zero regression coverage is the single biggest risk.
- **Denormalised `WorkspaceId` can drift** if anything sets it outside
  `SaveChanges`. Keep the setter private and stamp centrally.
- **Six providers is six times the operational surface**: Apple's expiring
  client secret, Facebook's app review, X's missing email, LinkedIn's product
  enablement. Stage them rather than shipping all six at once.
- **Emailless accounts (X) ripple further than they look** — invitations,
  notifications, domain allow-lists, account recovery, and duplicate-account
  merging all assume an email exists.
- **Public signup means abuse.** Rate limits, per-user quotas, and a way to
  disable an account are v1 requirements, not polish.
- **The `CurrentBookId` cookie is user-controlled input** and is currently
  trusted; it must be validated post-change.
- **Provider secrets must not reach `appsettings.json`**, which is committed —
  including Apple's `.p8` private key.

---

## Open questions

- Should v1 ship all six providers, or start with Google + Microsoft and add the
  rest incrementally (recommended — Facebook and Apple both have external lead
  times)?
- Are Microsoft **work/school** accounts allowed, or personal accounts only?
- For a user with no email (X), is signup allowed at all, or should they be
  blocked with "please use a provider that shares your email"?
- Should account **deletion** be immediate or soft-delete with a grace period?
  Public signup makes this a compliance question.
- Should `Workspace` be user-visible terminology in v1 (a switcher, a name in
  the UI), or completely invisible until sharing ships?
- Is an admin surface needed beyond enable/disable user, given signup is open?
- Where will this be hosted, and is there a stable HTTPS domain? Apple will not
  accept localhost redirects, so local development needs a tunnel.
- Is there a budget/appetite for an external IdP (Decision 1, Option C) if
  maintaining six provider integrations proves tedious?
