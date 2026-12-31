# Hifz Points, Rewards & Leaderboard System — Architecture & Operations Guide

This document describes the architecture, data model, calculation flow, extension points, security model, database migrations, and testing strategy for the **Points, Rewards, and Leaderboard System** integrated into the Hifz Quranic School Management System.

---

## 1. Module Architecture (Clean Architecture & SOLID)

The module follows the repository's existing four-layer Clean Architecture dependency direction (`Domain ← Application ← Infrastructure / Web`):

```mermaid
flowchart TB
    Web["Hafiz.Web (MVC Areas, Leaderboard, Public Endpoint, Hosted Service)"]
    Infra["Hafiz.Infrastructure (EF Core Configurations, Atomic Repositories, Migration)"]
    App["Hafiz.Application (PointsEngine, Strategy Evaluators, CapEnforcer, Services, DTOs)"]
    Domain["Hafiz.Domain (Entities, Enums, ISoftDeletable — Zero External Dependencies)"]

    Web --> App
    Web --> Infra
    Infra --> App
    App --> Domain
```

### Cohesive Service Responsibilities (No God Classes)

| Layer | Component | Single Responsibility |
|---|---|---|
| **Application** | `IPointsSettingsService` | Per-institute cached configuration (`Engine`, `Season`, `Leaderboard` options) and cryptographic public token rotation. |
| **Application** | `IPointsRuleValidator` | Rule validation and overlapping active rule conflict detection. |
| **Application** | `IPointsRuleService` | Points rules CRUD, activation toggles, and default rule seeding per institute. |
| **Application** | `IPointsActivityEvaluator` | Open/Closed strategy contract implemented per category (`Attendance`, `Memorization`, `Revision`, `Tajwid`, `ScientificProgram`, `Sanad`, `Competition`, `CustomActivity`). |
| **Application** | `IPointsCapEnforcer` | Enforces configurable per-session and per-day earning caps. |
| **Application** | `IPointsEngine` | Orchestrates activity evaluation, state-signature idempotency, cap enforcement, and atomic ledger reconciliation. |
| **Application** | `IPointsActivityDispatcher` | Application integration seam invoked by `StudentAttendanceService`, `WirdService`, `MatnAssignmentService`, `StudentMatnProgressService`, `SanadSessionService`, `SanadEvaluationService`, and `StudentSanadService`. |
| **Application** | `IPointsQueryService` | Read-only student balance projections, paginated ledger queries, and Admin dashboard KPIs. |
| **Application** | `IManualPointsAdjustmentService` | Admin manual credit/debit (mandatory reason & actor audit) and rule-backed custom/competition activity awards. |
| **Application** | `IPointsSeasonService` | Active season resolution, idempotent expired season closure & rollover, and manual season management. |
| **Application** | `ILeaderboardService` | Database-side paginated institute rankings (overall & category-filtered) and sanitized public token leaderboard. |
| **Application** | `IRewardService` | Rewards catalog CRUD, stock metadata, and active status management. |
| **Application** | `IRewardRedemptionService` | Concurrency-safe redemption reservation, approval, fulfillment, rejection, and student cancellation. |
| **Infrastructure** | `PointsLedgerRepository` | Atomic database transactions for immutable ledger writes, reversals, balance projections, and season standings. |
| **Infrastructure** | `RewardRedemptionRepository` | Atomic conditional stock & balance holds and double-refund-proof cancellations/rejections. |
| **Web** | `PointsSeasonTransitionService` | Daily idempotent `BackgroundService` transitioning expired seasons across active institutes. |
| **Web** | `LocalRewardImageStorage` | Magic-byte validated static image upload under `wwwroot/images/rewards/{instituteId}/`. |

---

## 2. Entity Relationships

```mermaid
erDiagram
    Institute ||--o| InstitutePointsSettings : "owns settings"
    Institute ||--o{ PointsRule : "configures"
    Institute ||--o{ PointsSeason : "runs"
    Institute ||--o{ Reward : "offers"

    Student ||--o| StudentPointsBalance : "has projected balance"
    Student ||--o{ StudentPointsTransaction : "has immutable ledger"
    Student ||--o{ StudentSeasonPoints : "ranked in"
    Student ||--o{ RewardRedemption : "requests"

    PointsSeason ||--o{ StudentSeasonPoints : "contains standings"
    PointsSeason ||--o{ StudentPointsTransaction : "scopes competition pts"
    PointsRule ||--o{ StudentPointsTransaction : "referenced by snapshot"
    Reward ||--o{ RewardRedemption : "redeemed via"
    StudentPointsTransaction ||--o| StudentPointsTransaction : "reversed by"
```

### Key Database Guarantees
- **Single Active Season per Institute**: Filtered unique index `IX_PointsSeasons_Institute_SingleActive` (`WHERE [IsDeleted] = 0 AND [Status] = 1`).
- **Idempotency & Anti-Duplication**:
  - `IX_StudentPointsTransactions_IdempotencyKey` (globally unique).
  - `IX_StudentPointsTransactions_ActiveSourceRuleUnique` (filtered unique index on `(InstituteId, StudentId, SourceType, SourceEntityId, ActivityType, AppliedRuleId)` where `IsReversed = 0 AND SourceEntityId IS NOT NULL AND TransactionKind IN (1, 2)`).
- **Safe Public Token**: Filtered unique index `IX_InstitutePointsSettings_PublicAccessToken`.
- **Covering Leaderboard Index**: `IX_StudentSeasonPoints_LeaderboardOrder` aligned with deterministic ranking order.
- **No Multiple Cascade Paths**: All Points & Rewards foreign keys use `DeleteBehavior.Restrict`.

---

## 3. Points Calculation & Immutable Ledger Flow

```mermaid
flowchart TD
    A["Academic Action Recorded / Updated / Deleted\n(Attendance, Wird, Matn, Sanad)"] --> B["IPointsActivityDispatcher"]
    B --> C["IPointsEngine.ProcessActivityAsync"]
    C --> D{"Institute Points\nEnabled?"}
    D -- No --> Z1["No-op"]
    D -- Yes --> E["Compute SourceStateSignature\n& Load Active Source Ledger Rows"]
    E --> F{"Exact State\nAlready Recorded?"}
    F -- Yes --> Z2["Idempotent Skip\n(Protects Past Awards from Rule Edits)"]
    F -- No --> G{"Activity\nDeleted?"}
    G -- Yes --> H["Post Immutable Reversal Entries\n& Update Balances Atomically"]
    G -- No --> I["Load Active Effective Rules\n& Dispatch to IPointsActivityEvaluator"]
    I --> J["Apply Session & Daily Caps\n(IPointsCapEnforcer)"]
    J --> K["Single Atomic DB Transaction:\n1. Reverse Superseded Rows\n2. Enforce Non-Negative Policy\n3. Insert Immutable Transactions\n4. Update StudentPointsBalance & StudentSeasonPoints"]
```

### Three-Bucket Balance Accounting
Every `StudentPointsTransaction` persists signed `Points` plus three explicit accounting deltas:
- **`LifetimeDelta`**: Positive earnings (awards & manual credits) minus their reversals. **Never reduced by reward redemptions.**
- **`AvailableDelta`**: Spendable points balance. Reduced by deductions, manual debits, and `RedemptionHold`; restored by `RedemptionRefund`.
- **`SeasonDelta`**: Active competition season score. Scoped to `SeasonId`. **Never reduced by reward redemptions.**

At all times, `StudentPointsBalance` and `StudentSeasonPoints` are mathematically reconcilable against `SUM(LifetimeDelta)`, `SUM(AvailableDelta)`, and `SUM(SeasonDelta)` in `StudentPointsTransactions`.

---

## 4. Configuring Points Rules & Adding New Activity Types

### A. Configuring Rules (Admin Dashboard)
Navigate to **Admin → قواعد النقاط (`/Admin/PointsSettings`)**:
- **General Settings**: Enable/disable points system, allow/disallow negative balance (default: disallowed), reward points expiration policy (decoupled from season end), decimal rounding (`0`, `1`, or `2`).
- **Category Rules**: Attendance, Memorization, Revision, Tajwid, Scientific Programs & Matun, Sanad & Ijaza, Competitions, Custom Activities.
- Every rule controls:
  - **Points Value** (`+` award, `-` deduction, or `0` neutral).
  - **Calculation Unit** (`Fixed`, `Page`, `Juz`, `Ayah`, `Verse`, `Line`, `Chapter`, `Hadith`, `Session`).
  - **Minimum Quantity** and **Threshold Period Days** (e.g., 5 consecutive sessions within 7 days for Full Attendance Week).
  - **Required Quality** (reuses `AssignmentStatus`: `excellent`, `veryGood`, `good`, `fair`, `poor`) and **Minimum Score (%)**.
  - **Session & Daily Earning Caps** (`MaxPointsPerSession`, `MaxPointsPerDay`).
  - **Award Trigger Timing** (`OnActivityRecorded`, `OnActivityCompleted`, `OnEvaluationPassed`).
  - **Effective Date Range** (`EffectiveFromUtc` – `EffectiveToUtc`).

> Editing or deleting a rule applies to **future activities only** and never alters historical ledger entries.

### B. Adding a New Activity Type
1. **Zero-code (Administrator)**: Go to **Admin → قواعد النقاط → إضافة قاعدة جديدة**, select category **أنشطة مخصصة (`CustomActivity`)** or **المسابقات (`Competition`)**, specify a unique `CustomActivityCode` (e.g., `RAMADAN_QUIZ`), unit (`Fixed` or quantity-based), and points value. Administrators can immediately award it from **Admin → لوحة النقاط → تعديل / مكافأة يدوية**.
2. **Code-level automated domain activity (Developer — Open/Closed Principle)**:
   - Add a new `PointsActivityCategory` / `PointsActivityType` enum value (if needed).
   - Implement `IPointsActivityEvaluator` in `src/Hafiz.Application/Services/Points/Evaluators/`.
   - Register it via `services.AddScoped<IPointsActivityEvaluator, YourEvaluator>()` in `Hafiz.Application/Extensions/ServiceCollectionExtensions.cs`.
   - Call `IPointsEngine.ProcessActivityAsync(...)` from `PointsActivityDispatcher` — no changes to `PointsEngine` or `PointsLedgerRepository` required.

---

## 5. Season Lifecycle & Deterministic Leaderboard

- **Default Duration**: 3 months (configurable per institute via `Admin → المواسم والصدارة`).
- **Automatic Rollover**: Handled idempotently by `PointsSeasonTransitionService` (daily background job) AND lazily by `IPointsSeasonService.EnsureActiveSeasonAsync(instituteId)`.
- **Zero Data Loss**: Closing a season marks `Status = Closed` and starts a new `Active` season at `0` season points while keeping:
  - All historical transactions untouched.
  - Previous season leaderboards viewable via the season switcher.
  - Every student's `LifetimePoints` and `AvailablePoints` completely intact.
- **Deterministic Tie-Breaking**:
  1. `SeasonPoints` descending
  2. `EarnedTransactionsCount` descending
  3. `LastActivityAtUtc` ascending (earlier achiever ranks higher)
  4. `StudentId` ascending

---

## 6. Reward Redemption Lifecycle (Concurrency-Safe)

```mermaid
stateDiagram-v2
    [*] --> Pending : Student requests redemption\n(Atomic Stock Hold + AvailablePoints Hold)
    Pending --> Approved : Admin approves
    Pending --> Redeemed : Admin marks fulfilled directly
    Approved --> Redeemed : Admin marks fulfilled
    Pending --> Rejected : Admin rejects (Atomic Stock + Points Refund)
    Approved --> Rejected : Admin rejects (Atomic Stock + Points Refund)
    Pending --> Cancelled : Student cancels (Atomic Stock + Points Refund)
```

- **Double-Spend & Oversell Prevention**: Both stock decrement (`AvailableQuantity >= qty`) and balance reservation (`AvailablePoints >= totalCost`) execute inside a single database transaction with atomic conditional `ExecuteUpdateAsync` and optimistic `ConcurrencyStamp` tokens.
- **Double-Refund Prevention**: Status transition to `Rejected` or `Cancelled` uses a guarded atomic `ExecuteUpdateAsync` (`WHERE Status IN (...)`) paired with a unique `REDEEM_REFUND:{redemptionId}` idempotency key.

---

## 7. Authorization & Multi-Tenant Security

| Role | Access Scope |
|---|---|
| **Admin** | Full management of own institute's points settings, rules, seasons, rewards, redemptions, manual adjustments, ledger audit log, and public leaderboard toggle/token rotation. |
| **Teacher** | No direct access to modify points rules, rewards, or balances. Recording attendance/wirds/matns/sanads triggers automatic points evaluation. Read-only access to own institute's `/Leaderboard`. |
| **Student** | View own Available/Lifetime/Season balances, own ledger history, available rewards, submit redemption requests, cancel own `Pending` requests, and view own institute's `/Leaderboard`. |
| **Parent** | View own verified linked children's points summary and recent history in `Parent/Children/Details`, plus own institute's `/Leaderboard`. |
| **Public Visitor** | Strictly read-only access to `/Leaderboard/Public/{token}` **only** when explicitly enabled by the institute admin. Returns `404` when disabled or invalid. Exposes **only** `InstituteName`, `SeasonName`, `Rank`, `DisplayName` (supports privacy-masked `FirstName + Initial`), `SeasonPoints`, and optional `AchievementsCount` — zero IDs, contact details, absences, or deductions. |

All authenticated controllers resolve `InstituteId` and `UserId` strictly from authenticated cookie claims (`InstituteId`, `ClaimTypes.NameIdentifier`) and enforce institute ownership at the repository layer.

---

## 8. Database Migrations

The schema migration is included at:
- `src/Hafiz.Infrastructure/Migrations/20261231193225_AddPointsAndRewardsSystem.cs`

It applies automatically at startup via `context.Database.Migrate()` in `src/Hafiz.Web/Program.cs`, or manually via:

```powershell
dotnet ef database update --project src/Hafiz.Infrastructure --startup-project src/Hafiz.Web
```

On startup (and whenever a new institute is created via `InstituteService`), default `InstitutePointsSettings`, default `PointsRules`, and an initial active `PointsSeason` are seeded idempotently.

---

## 9. Running Automated Tests

The relational xUnit test project lives at `tests/Hafiz.Tests/Hafiz.Tests.csproj` (added to `Hafiz.sln`).

```powershell
dotnet test tests/Hafiz.Tests/Hafiz.Tests.csproj --verbosity normal
```
