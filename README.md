# JPN Path

**Myanmar → Japan immigration, document and life preparation.**

A .NET MAUI application for people from Myanmar preparing to work, study or live in
Japan. It turns a scattered, Japanese-language paperwork process into one personal,
offline checklist: which documents apply to *you*, why each one applies, which
official body published the requirement, and what is due when.

The first pathway implemented end to end is **技術・人文知識・国際業務**
(Engineer / Specialist in Humanities / International Services), the route most
Myanmar IT engineers take.

---

## Disclaimer

JPN Path is an information and preparation tool. It is **not** a Japanese
government service, an immigration authority, a lawyer, an immigration scrivener or
a visa service, and it does not guarantee that any application will be approved.

Requirements change and depend on individual circumstances. Confirm the current
requirements with the appropriate Japanese authority, embassy or consulate,
municipality, employer, school or qualified professional.

The application is built to state this honestly rather than to sound confident: see
[Requirement levels](#requirement-levels) and [Source discipline](#source-discipline).

---

## Contents

- [Status](#status)
- [What it does](#what-it-does)
- [Architecture](#architecture)
- [Domain model](#domain-model)
- [The requirement engine](#the-requirement-engine)
- [Reference data](#reference-data)
- [Localization](#localization)
- [Offline and privacy](#offline-and-privacy)
- [Reminders](#reminders)
- [Dates and Japan Standard Time](#dates-and-japan-standard-time)
- [Build and run](#build-and-run)
- [Installing on an Android phone](#installing-on-an-android-phone)
- [Tests](#tests)
- [Engineering rules](#engineering-rules)
- [Known limitations](#known-limitations)
- [Roadmap](#roadmap)

---

## Status

Implemented and verified running on **Windows** and on **Android** (emulator,
Pixel 7 / API 36, both Debug and Release).

| | |
|---|---|
| Target framework | .NET 10 |
| Primary target | Android |
| Also builds | Windows, iOS, MacCatalyst |
| Screens | 14 pages across 6 tabs, plus a 5-step onboarding flow |
| ViewModels | 18 |
| Domain models | 18 |
| Localization keys | 486 × 3 languages (English, Japanese, Burmese) — all complete |
| Seeded reference data | 14 official sources, 22 document requirements, 23 conditions, 31 tasks, 18 guide articles, 21 phrases |
| Tests | 127 xUnit tests |

The first complete user scenario works: Myanmar citizen → Japanese IT employer →
技術・人文知識・国際業務 → employer category → generated document requirements →
document and translation tracking → deadlines → arrival and first 30/90 days.

---

## What it does

**Home.** Overall progress, current stage, what to do next, what needs attention,
and what is coming up. Every line is produced by deterministic rules over the
user's own data — there is no model and no guessing.

**Checklist.** Tasks grouped by stage of the journey, each showing whether it is
required, conditional or something to confirm, plus a plain-language reason such as
*"You told us you hold a university degree, so your graduation certificate is the
evidence of your background."* Filter by outstanding or mandatory.

**Documents.** What the procedure requires (reference data, read-only) beside what
the user actually holds (their own record). The official Japanese term is always
shown alongside the translation. Tracks status through the full lifecycle, issue
and expiry dates, original / copy / Japanese translation, and document freshness
against a stated maximum age.

**Deadlines.** User-created deadlines plus deadlines derived automatically from
document expiry dates, evaluated against today in Japan.

**Guide.** 18 searchable articles on immigration, the visa, residence status, the
municipal office, My Number, health insurance, pension, banking, housing, the
workplace, transport, emergencies and daily life. Each names its publisher.

**More.** Emergency screen (110 / 119 one tap away, plus the user's own contacts
and emergency phrases), phrases in Japanese / romaji / English / Burmese, contacts,
the full list of official sources, and settings.

**Settings.** Language, reminders, export / import / delete all data, privacy
summary and the disclaimer.

---

## Architecture

```
View  →  ViewModel  →  Application service  →  Repository interface  →  SQLite
```

Views never touch a repository. ViewModels never execute SQL. Business rules live
in services and in the domain layer, which is why they can be tested without a UI.

```
JPN Path/                          MAUI app  (net10.0-android / -ios / -maccatalyst / -windows)
├── App.xaml(.cs)                  applies the saved language before any UI exists
├── AppShell.xaml(.cs)             six tabs; assigns tab titles from resources
├── MauiProgram.cs                 dependency injection
├── Views/                         14 XAML pages, minimal code-behind
├── ViewModels/                    18 ViewModels (CommunityToolkit.Mvvm)
├── Converters/                    value converters
├── Localization/                  the {loc:Translate} XAML markup extension
├── Services/                      navigation, file export, language cache, platform notifier
├── Platforms/Android/             AlarmManager + NotificationCompat implementation
│
├── src/JpnPath.Core/              net10.0 — no MAUI dependency, fully testable
│   ├── Domain/Enums/              15 enums
│   ├── Domain/Requirements/       the rule engine
│   ├── Models/                    18 SQLite-mapped models
│   ├── Data/                      database, schema, repositories, seed data
│   ├── Services/                  application services
│   └── Localization/              AppResources.resx (+ .ja, .my), generated key constants
│
└── tests/JpnPath.Core.Tests/      net10.0 — xUnit
```

`JpnPath.Core` exists so the rules can be exercised against a real SQLite database
without a MAUI host. It has no reference to MAUI; the two platform concerns it
needs (a notifier and a synchronous language cache) are interfaces the app
implements.

**Technology.** C#, .NET 10, .NET MAUI, XAML, MVVM, SQLite (sqlite-net-pcl),
dependency injection, CommunityToolkit.Mvvm, CommunityToolkit.Maui, xUnit.

---

## Domain model

Reference data — what a procedure requires — and user data — what the user has —
are kept strictly apart. A content update can never overwrite somebody's
preparation work, and editing a personal document can never change a requirement.

**Reference data** (replaced by a re-seed)

| Model | Purpose |
|---|---|
| `InformationSource` | The official body that publishes a requirement, its URL, and when it was last verified |
| `VisaPathway` | A residence-status route, with its official Japanese name |
| `Stage` | A step of the pathway, aligned to a preparation phase |
| `DocumentDefinition` | What the procedure requires |
| `DocumentCondition` | A declarative rule deciding whether a definition applies, and at what level |
| `ChecklistTemplate` | A task defined by reference data |
| `GuideArticle` | A bundled article |
| `PhraseEntry` | A phrase in four renderings |

**User data** (never touched by seeding)

| Model | Purpose |
|---|---|
| `UserProfile` | The single local profile |
| `ChecklistItem` | The user's instance of a template |
| `UserDocument` | The document the user actually holds |
| `Deadline` | A date not to miss |
| `Appointment` | Immigration, embassy, city hall, bank, company, school |
| `Contact` | Employer, school, landlord, emergency contact |
| `UserNote` | Free notes |
| `ExpenseEntry` | Optional post-arrival expenses |
| `ScheduledNotification` | The persisted reminder schedule |
| `AppSetting` | Non-sensitive local preferences |

---

## The requirement engine

Requirements are **data, not code**. There is no `if (visaType == "Engineer")`
anywhere. A `DocumentDefinition` carries a base level; `DocumentCondition` rows
carry the rules; `RequirementEvaluator` combines them with the user's profile.

### Requirement levels

| Level | Meaning to the user |
|---|---|
| `Required` | Required for your selected application category |
| `Conditional` | May be required depending on your circumstances |
| `Recommended` | Practical advice, not a legal requirement |
| `Optional` | Supporting material |
| `NotApplicable` | Based on your answers, this does not apply to you |
| `ConfirmWithAuthority` | We deliberately do not decide this — confirm with the authority |

### Decision order

1. Outside the definition's effective period → `NotApplicable`.
2. No conditions → the definition's base level.
3. Conditions are tested by ascending priority; **the first match wins**.
4. A condition that cannot be decided because the user answered *"I don't know"* →
   `ConfirmWithAuthority`, naming the question that is blocking it. It never guesses
   either way.
5. A malformed rule → `ConfirmWithAuthority`. A broken rule can never silently
   become a requirement.
6. All conditions decided and none matched → `NotApplicable`.

### Source discipline

A requirement may only be presented as `Required` or `Conditional` when an official
source with a URL backs it. Without one it is downgraded to
`ConfirmWithAuthority`. Whether that source has been *re-checked recently* is a
separate signal, surfaced through `InformationSource.LastVerifiedAt`, and it never
silently changes what the requirement is.

### Condition language

Attributes are resolved from the profile: `EmployerCategory`, `EmploymentType`,
`CurrentPhase`, `Nationality`, `HasUniversityDegree`,
`HasProfessionalQualification`, `HasJapaneseLanguageCertificate`,
`IsLanguageRelatedOccupation`, `HasJapaneseSpouseOrDependents`,
`RelevantWorkExperienceYears`.

Operators: `Equals`, `NotEquals`, `In`, `NotIn`, `GreaterThanOrEqual`,
`LessThanOrEqual`, `IsTrue`, `IsFalse`.

An unanswered question resolves to *absent*, not to a default — which is what makes
`ConfirmWithAuthority` reachable instead of a wrong answer.

### "I don't know" is a first-class answer

Every profile question accepts it. Choosing it is not a failure: the checklist then
reports how many items are undecided and which question would settle them, and the
employer-category screen explains what the categories mean and says plainly that
asking your employer is a normal thing to do.

---

## Reference data

Seeded from `src/JpnPath.Core/Data/Seed/`, matched on stable keys so a re-seed
updates official content in place and provably never touches user rows.

Sources are official Japanese public bodies only — the Immigration Services Agency,
the Ministry of Foreign Affairs, the Embassy of Japan in Myanmar, the Ministry of
Internal Affairs and Communications, the Digital Agency, the Ministry of Health,
Labour and Welfare, the Japan Pension Service, the National Tax Agency, the National
Police Agency, the Fire and Disaster Management Agency and the Japan Meteorological
Agency. Blogs, forums and commercial immigration sites are never stored as
authoritative sources.

Employer-category rules are expressed entirely as conditions, for example the
company registration certificate, the financial statements and the business outline
apply when `EmployerCategory In (3, 4)`, while the statutory withholding report
summary applies when `EmployerCategory In (2, 3)`.

> **`LastVerifiedAt` is `null` throughout.** The bundled text was compiled from the
> organizations named above but has not been re-checked against the live pages, and
> the UI says so on every affected screen. See
> [Known limitations](#known-limitations).

---

## Localization

Three languages: **English** (neutral resource), **Japanese**, **Burmese**. All 486
keys are present in all three.

- No user-facing string is written into XAML or C#. XAML binds via
  `{loc:Translate Key}`, which returns a binding to the resource manager so a
  language change refreshes every label in place.
- C# uses generated `LocalizationKeys` constants, so a renamed or deleted resource
  becomes a compile error rather than a blank label.
- Enum display names follow one convention with no exceptions:
  `TypeName_ValueName`.
- Official Japanese terms are shown alongside the translation, never replaced —
  在留資格認定証明書, 技術・人文知識・国際業務, 登記事項証明書 and so on.
- The chosen language is applied **before any UI is created**, because the platform
  caches the title of each tab it builds. Changing language from Settings rebuilds
  the shell so the navigation follows too.

---

## Offline and privacy

Everything below works with no network, on the local SQLite database:

view the profile · view the checklist · complete tasks · view and edit documents ·
update status and translation tracking · add notes · create deadlines · view the
calendar · read the guide · read the phrases · the emergency screen · receive
scheduled local reminders

The only thing the network is used for is opening an official government page in
the browser, at the user's request.

**Privacy defaults:** no account, no cloud, no analytics, no document upload, no
unnecessary personal data.

The profile does not have a field for a passport number, residence card number,
bank account, My Number or any password — enforced by test. Attachments stay local
and are never uploaded. Logs record identifiers and status values, never document
contents, file paths, names or phone numbers.

Export writes a single JSON file wherever the user chooses; import restores it,
keyed by content key so a backup survives a content update renumbering things.
Deleting all data removes every user row and leaves the official content in place
so the app still works afterwards.

---

## Reminders

`INotificationService` persists the schedule in the local database, so reminders
survive a restart and can be rebuilt whenever an answer changes. Delivery is
platform-specific behind `IPlatformNotifier`.

Covers deadline reminders, document expiry, appointments, and a single weekly nudge
when tasks are outstanding for the current stage — one nudge, not one per task.

**Android** schedules through `AlarmManager` and posts through a broadcast receiver,
using an inexact alarm because a reminder a few minutes late is fine and it is far
kinder to the battery. Requires `POST_NOTIFICATIONS` from Android 13.

**Windows, iOS and MacCatalyst** currently record the schedule without raising an
operating-system notification, and say so rather than pretending otherwise.

---

## Dates and Japan Standard Time

Immigration deadlines are Japanese calendar dates. A user in Myanmar is two and a
half hours behind Japan, so comparing against the device's local date can put a
deadline a day out. Every date comparison happens in JST (UTC+09:00, no daylight
saving) via `JapanTime`, and `IClock` is injected so the logic is testable.

---

## Build and run

Requires the .NET 10 SDK and the `maui-android` / `maui-windows` workloads.

```bash
# everything
dotnet build "JPN Path.slnx"

# Windows desktop
dotnet build "JPN Path.csproj" -f net10.0-windows10.0.19041.0
./bin/Debug/net10.0-windows10.0.19041.0/win-x64/"JPN Path.exe"
```

### Android emulator

```bash
# start an emulator, then
dotnet build "JPN Path.csproj" -f net10.0-android -t:Install
adb shell monkey -p com.companyname.jpnpath -c android.intent.category.LAUNCHER 1

# logs
adb logcat -c && adb logcat | grep -i jpnpath
```

---

## Installing on an Android phone

Use a **Release** APK. A Debug MAUI build depends on files that `adb` pushes
separately during deployment, so a sideloaded Debug APK will install and then fail
to start.

```bash
dotnet publish "JPN Path.csproj" -f net10.0-android -c Release
```

Install this file:

```
bin/Release/net10.0-android/publish/com.companyname.jpnpath-Signed.apk
```

Copy it to the phone and open it, or `adb install <path>`. Android will ask you to
allow installing from an unknown source, because the package is signed with the
local debug key rather than a distribution key.

The APK is a single package covering `arm64-v8a`, `armeabi-v7a` and `x86_64`, so
the same file runs on current phones and on an emulator. It is roughly 63 MB
because linking is set to `SdkOnly` — the data layer maps models onto SQLite by
reflection, and a full link removes members nothing appears to call.

For store distribution, sign with a real keystore and switch
`AndroidPackageFormat` to `aab`.

---

## Tests

```bash
dotnet test tests/JpnPath.Core.Tests/JpnPath.Core.Tests.csproj
```

127 tests, run against a real SQLite database in a temporary file seeded with the
bundled content, so they exercise the queries and the seeding as well as the rules.
A fixed clock makes every date assertion stable.

| Suite | Covers |
|---|---|
| `RequirementEvaluationTests` | Every operator, employer-category rules, unanswered answers, malformed rules, effective dates, source discipline, determinism |
| `ChecklistGenerationTests` | Generation, idempotence, category filtering, completed work surviving a changed answer |
| `DocumentStatusTests` | Lifecycle, validation, translation tracking, requirement/user separation |
| `DocumentExpiryTests` | Expiry, freshness against a maximum age, JST day counting |
| `DeadlineTests` | Status evaluation, validation, ordering, expiry-derived deadlines |
| `ProgressCalculationTests` | Progress arithmetic, next-step ordering, warning severity, determinism |
| `PathwayTests` | Seed integrity: every requirement has an official source with an HTTPS URL, every conditional has a condition, every condition tests a known attribute, seeding never touches user data |
| `LocalizationTests` | All 486 keys in all three languages, every enum resolvable through the production lookup, every key the seed data points at |
| `BackupAndPrivacyTests` | Export, restore across renumbering, refusal of bad input, deletion, and that no model has a field for sensitive identifiers |
| `OfflineAndNotificationTests` | Schedule persistence, replacement by key, cancellation, reminder timing, and that every screen reads from the local database alone |

---

## Engineering rules

These are the constraints the code is written to. They are not style preferences;
each one exists because breaking it would mislead a real person about their
immigration paperwork.

1. **Never invent a requirement.** Every immigration requirement needs an official
   source, a URL, an applicable pathway and a condition. Uncertain means
   `ConfirmWithAuthority`, not a guess.
2. **Official sources are authoritative.** Japanese government bodies only. Blogs,
   forums, videos and commercial immigration sites are supplementary at most and
   never replace an official source.
3. **No requirements in UI code.** Rules live in `DocumentCondition` data and the
   evaluator. No `if (category == 3)` in a ViewModel or a page.
4. **Requirement definitions and user documents stay separate models.**
5. **Never mark a conditional requirement as universally required.**
6. **Never claim legal certainty.** Prefer "required for your selected category",
   "may be required depending on your circumstances", "confirm with the authority".
7. **Offline first.** No core feature may need a network. Never show
   "Internet required" for something that works locally.
8. **Privacy by default.** No account, no cloud, no analytics, no upload, no
   unnecessary personal data. Never log sensitive fields.
9. **Localize everything.** No user-facing literal in XAML or C#. Do not
   machine-translate immigration terminology; keep the official Japanese term
   visible.
10. **Deterministic dashboard.** Rule-based recommendations only. AI is not part of
    the recommendation engine.
11. **Never silently swallow an exception.** User-facing errors must be
    understandable and must say what was *not* changed; details go to the log.
12. **Deliberate schema changes.** The database is never dropped during normal
    execution. A destructive reset is an explicit user action.
13. **Seed data never overwrites user data.**
14. **Test every significant business rule**, and test through the path production
    actually uses.
15. **Accessibility.** Status is never conveyed by colour alone — always a glyph and
    a text label too. Touch targets are at least 44 units. No control width is fixed
    to the length of an English string.

---

## Known limitations

Stated plainly, because a preparation tool that overstates its confidence is worse
than none.

- **The bundled requirements are not source-verified.** Every entry names the
  publishing organization and carries a URL, but `LastVerifiedAt` is `null`
  throughout and the UI shows *"Not verified in this app"* wherever that matters.
  Anything that could not be pinned to a specific published condition — including
  the organization representative declaration — is `ConfirmWithAuthority`, not
  `Required`. **A human pass against the ISA and MOFA pages is required before
  this is put in front of real users.**
- **Burmese needs native review**, especially immigration terminology. The
  translations are complete but have not been reviewed by a native speaker.
- **Reminders only fire on Android.** Other platforms record the schedule without
  an operating-system notification.
- **One pathway.** 技術・人文知識・国際業務 only. The architecture supports more; by
  deliberate choice none are enabled until this one is reliable.
- **Debug sideloading does not work on Android** — use the Release APK, as above.
- **Not signed for distribution.** The APK uses the local debug key.
- **The checklist is not virtualized.** It renders every row, because the grouped
  `CollectionView` is unreliable on Windows when its source is empty or cleared.
  Fine for a few dozen rows; revisit if a pathway ever produces hundreds.

---

## Roadmap

Order matters: reliability of the first scenario before breadth.

1. Human verification of the seeded requirements; set `LastVerifiedAt`.
2. Native Burmese review.
3. Notification delivery on iOS and Windows.
4. Document attachments with type and size validation in secure local storage.
5. Appointment editing UI (the service and model exist).
6. Android release: real keystore, `aab`, privacy policy, store listing.
7. Further pathways — Specified Skilled Worker, Student, Dependent — once the first
   is proven.

Explicitly **not** in the initial phase: cloud sync, an ASP.NET Core API,
PostgreSQL, user accounts, an admin portal, or AI. Interfaces are shaped so these
could be added later without rework, but nothing is over-engineered in anticipation
of them.

Should AI ever be added, it explains approved official content and cites it. It is
never the source of truth for an immigration requirement, never decides whether a
visa will be approved, and never claims legal authority.
