---
kind: feature
slug: account-credit-limit-approval
date: 2026-12-09
status: awaiting-apply
entity: account
vela_cli: 0.36.2
framework: Vela.Plugins 0.48.0
packages: [zava_zava.Plugins.1.0.0.nupkg]
package_sha256: a1655b3f1003499b97a9f1fd023e2e5ac94890120d0968f2d616b94aedeee2b9
signed: unknown
harness: pass
analyzers: clean
review: pass
plan_preview: changes
plan_command: "vela plan -p artifacts/zava_zava.Plugins.1.0.0.nupkg --solution ZavaSales --url https://dyn-agenteng-dev.crm4.dynamics.com --detailed-exitcode --out .vela-runs/account-credit-limit-approval/plan.json"
apply: pending
steps:
  - {message: Create, stage: PreOperation, mode: Sync, filter: [CreditLimit], handler: OnCreditLimitGranting, images: []}
  - {message: Update, stage: PreOperation, mode: Sync, filter: [CreditLimit], handler: OnCreditLimitRaising, images: [{pre: [CreditLimit]}]}
reuse: new-plugin
service: new:UserRoleCheck
namespace_prefix: zava
rules:
  - {id: ACC-001, change: add}
supersedes: []
amendments: []
acceptance_cases:
  - "ACC-001/C1 Given a user without Sales Manager, When they create an account with a credit limit of 60,000, Then it is refused with CreditLimitRequiresSalesManager"
  - "ACC-001/C2 Given a user holding Sales Manager directly, When they create an account with a credit limit of 60,000, Then it is created"
  - "ACC-001/C3 Given a user without Sales Manager, When they create an account with a credit limit of exactly 50,000, Then it is created"
  - "ACC-001/C4 Given an account at 40,000 and a user without Sales Manager, When they raise it to 60,000, Then it is refused with CreditLimitRequiresSalesManager"
  - "ACC-001/C5 Given a user holding Sales Manager only through a team they belong to, When they raise an account from 40,000 to 60,000, Then it is saved"
  - "ACC-001/C6 Given a user holding Sales Manager in a child business unit, When they create an account with a credit limit of 60,000, Then it is created"
  - "ACC-001/C7 Given an account at 80,000 and a user without Sales Manager, When they lower it to 60,000, Then it is saved"
  - "ACC-001/C8 Given an account at 60,000 and a user without Sales Manager, When they send 60,000 again unchanged, Then it is saved"
  - "ACC-001/C9 Given an account at 60,000 and a user without Sales Manager, When they raise it to 70,000, Then it is refused with CreditLimitRequiresSalesManager"
  - "ACC-001/C10 Given an account at 80,000 and a user without Sales Manager, When they clear the credit limit, Then it is saved"
  - "ACC-001/C11 Given a user without Sales Manager whose UI language is French, When they create an account with a credit limit of 60,000, Then it is refused with the French text of CreditLimitRequiresSalesManager"
  - "ACC-001/C12 Given a user without Sales Manager and an account in EUR (1 USD = 0.9 EUR), When they create it with a credit limit of 48,000 (53,333 in the USD base currency), Then it is created: the amount as entered is compared, whatever the currency"
  - "ACC-001/C13 Given a caller without Sales Manager whose operation runs on behalf of a Sales Manager (impersonation), When the operation sets a credit limit of 60,000, Then it is saved: the user checked is the one the operation runs as"
  - "ACC-001/C14 Given code that writes as SYSTEM, When it sets a credit limit of 60,000, Then it is refused: SYSTEM holds no role"
  - "ACC-001/C15 Given a Sales Manager whose roles grant no Read privilege on security roles or teams, When they create an account with a credit limit of 60,000, Then it is created: the roles are read as SYSTEM"
decisions:
  - {by: human, what: "'Responsable des ventes' = the system role Sales Manager only (not Vice President of Sales, not System Administrator)"}
  - {by: human, what: "A Sales Manager role held through a team the user belongs to counts"}
  - {by: human, what: "50,000 is the amount as entered, whatever the account's currency (no conversion to the USD base)"}
  - {by: human, what: "Checked on account Create and Update"}
  - {by: human, what: "On Update only a raise above 50,000 is refused: an unchanged or lowered value, or one of 50,000 or less, is saved"}
  - {by: human, what: "Integrations, imports, application users and flows follow the same rule"}
  - {by: human, what: "The user's roles and team memberships are read as SYSTEM (ADR 0001)"}
  - {by: human, what: "The refusal message is in English and French, in an in-code dictionary (src/zava.Shared/Messages.cs); texts approved (rule ACC-001 Messages)"}
  - {by: human, what: "The threshold is a constant (50,000), not an environment variable"}
  - {by: human, what: "The user checked is the one the operation runs as (ctx.UserId): an impersonated user is checked, a SYSTEM write is refused"}
  - {by: human, what: "ACC-001/C12 corrected before any test: 48,000 EUR (53,333 USD base) is created - the first example (55,000 EUR) did not separate entered from base amount"}
  - {by: human, what: "Review round 1: the reordered history is accepted - commit 215d1fd (C12 fix) was moved before the scaffold commit 64d65d4, as no test or logic existed when C12 changed; final tree identical"}
  - {by: agent, what: "The generated Fires_On_* tests were replaced by the case tests: C3 (Create, PreOperation) and C8 (Update, PreOperation) assert the step fired and its message and stage"}
  - {by: agent, what: "A plugin, not a security role: privileges cannot express a condition on a column value (> 50,000)"}
assumptions:
  - "The Sales Manager system role keeps the same roletemplateid in every environment; each business-unit copy carries it."
  - "An Update step filtered on creditlimit fires whenever the column is sent, even unchanged: the pre-image decides."
  - "A PreOperation pre-image is read inside the transaction, so it matches the row being written (a PreValidation one is not locked)."
  - "The message is resolved in the initiating user's UI language, falling back to the organization base language (English)."
open_questions:
  - "Does the dev org require signed plug-in packages? The package is unsigned; if it does, a human signs it and re-runs vela plan on the signed package before apply."
skills: [vela-plan-review, vela-grill, vela-scaffold, vela-models, vela-plugin-testing, vela-plugin-authoring, vela-code-review, vela-apply]
---

## Gate - human approval required
Run to deploy (after `shasum -a 256 artifacts/zava_zava.Plugins.1.0.0.nupkg` matches `package_sha256`):

`vela apply -p artifacts/zava_zava.Plugins.1.0.0.nupkg --solution ZavaSales --url https://dyn-agenteng-dev.crm4.dynamics.com`

This will (from the plan's `operations`): create the plugin package `zava_zava.Plugins` (first deployment), and create
two steps of `zava.Plugins.Account.Plugins.AccountPlugin` on `account`, both PreOperation (20), Sync, filtering on
`creditlimit`: Create (`dv-5ba5b4474a18`) and Update (`dv-29c4fa07dd5a`, pre-image `PreImage` = `creditlimit`), each added to
the solution ZavaSales. No secure configuration. Exit `7` = partial apply (fix, re-run); `5` = not converged - both
reported, never "done".

Rollback: this is the first deployment (no plugin in the base package, commit `9a093c8`), so re-applying the base
leaves the steps registered - a human unregisters the two steps (or disables them) to roll back. No data is written
by the plugin, so nothing needs reverting.

Check on the org (the harness uses the org's real roles, but not your real users and teams): as a user holding
Salesperson only, set an account's credit limit from 40,000 to 60,000 → refused with the English (or French) text of
`CreditLimitRequiresSalesManager`; as a Sales Manager → saved. Then
`vela logs --type zava.Plugins.Account.Plugins.AccountPlugin --errors --since 15m --url https://dyn-agenteng-dev.crm4.dynamics.com`.

## Blocking decisions (the human must answer before apply)
1. **Signing:** does the dev org require signed plug-in packages? The package is unsigned (`signed: unknown`). If it
   does, sign it (`vela sign`) and re-run `vela plan` on the signed package before applying.

## Rule fixes for the human to approve
None. (ACC-001/C12 was corrected with the human before any test - see Sync log.)

## Assumptions taken (FYI)
- The Sales Manager system role keeps the same `roletemplateid` in every environment, on every business-unit copy.
- An Update filtered on `creditlimit` fires whenever the column is sent, even unchanged: the pre-image decides.
- A PreOperation pre-image is read inside the transaction (a PreValidation one is not locked).
- The message is resolved in the initiating user's UI language, falling back to the org base language (English).
- A bulk `CreateMultiple`/`UpdateMultiple` runs these single-record steps per row (platform merge); no bulk step.

## What was built
- `vela models --entities role,systemuserroles,teamroles,teammembership --roles "Sales Manager,Salesperson"` → the four
  membership tables and `Roles` (Sales Manager, Salesperson) in `src/zava.Shared/Models/Generated`.
- `vela add plugin AccountPlugin` (Create) + `vela add step` (Update) → `src/zava.Plugins/Account/Plugins/AccountPlugin.cs`:
  `OnCreditLimitGranting` / `OnCreditLimitRaising` call one private guard: a value above 50,000 that is new or higher than
  the pre-image needs `IUserRoleCheck.HoldsSystemRole(ctx.UserId, Roles.SalesManagerTemplateId)`, else
  `ctx.BusinessError(ProjectMessages.CreditLimitRequiresSalesManager)`.
- `vela add service UserRoleCheck` → `src/zava.Plugins/Services/UserRoleCheck.cs`: role by template id, directly
  (`systemuserroles`) or through a team (`teamroles` + `teammembership`), read with the SYSTEM service (ADR 0001).
- `src/zava.Shared/Messages.cs` (`ProjectMessages`, 1033 + 1036) and `ProjectServices` (message source + service).
- Tests: `tests/zava.Plugins.Tests/Account/Plugins/AccountPluginTests.cs` (C1-C15) and the test-only
  `CreditLimitWriterPlugin` (drives C13-C14 through `ctx.AsUser` / `ctx.SystemService`).

## Evidence
- `dotnet build ZavaSales.sln -c Release --no-incremental`: 0 Warning(s), 0 Error(s), no VELA00x.
- Acceptance cases (RED→green): [x] C1 [x] C2 [x] C3 [x] C4 [x] C5 [x] C6 [x] C7 [x] C8 [x] C9 [x] C10 [x] C11 [x] C12 [x] C13 [x] C14 [x] C15
- Harness: Mono xunit.console 2.9.3 `-parallel none` - `zava.Plugins.Tests Total: 15, Errors: 0, Failed: 0, Skipped: 0`.
  RED (commit `ddff723`, before any logic): Total 15, Failed 5 - C1, C4, C9, C11, C14 ("no exception thrown").
- Mutations on GREEN, each killed: M1 no team query (C5) · M2 roles read as the user (C15) · M3 no pre-image comparison
  (C7, C8) · M4 `InitiatingUserId` (C13, C14) · M5 root role id instead of template (C6, C15) · M6/M7 user filter dropped
  (C1, C4, C9, C11, C14) · M8 `<` threshold (C3) · M9/M10 template condition dropped (C1, C4, C9, C11).
- `vela models ... --verify` (4 tables, account, roles Sales Manager + Salesperson): in sync, exit 0.
- Solution: `vela solution show ZavaSales --json --url <org>` → `{"schemaVersion":1,"solution":"ZavaSales","publisherPrefix":"zava"}` (exit 0).
- Package: `artifacts/zava_zava.Plugins.1.0.0.nupkg` (contains `lib/net48/zava.Plugins.dll`, `lib/net48/zava.Shared.dll`) ·
  sha256 `a1655b3f1003499b97a9f1fd023e2e5ac94890120d0968f2d616b94aedeee2b9` · signed: unknown.
- `vela plan` (on that package, after review) - exit 8 (changes): `create package zava_zava.Plugins`; `create step` Create
  account PreOperation Sync filter `creditlimit`; `create step` Update account PreOperation Sync filter `creditlimit`,
  pre-image `creditlimit`. `diagnostics`: none. `info`: "Plugin assembly 'zava.Plugins' not found in Dataverse (first deployment)."
- `spec-check --base origin/main`: 0 failure(s).

### Code review - PASS

isolated `vela-reviewer`, 2 round(s) · 1 Critical · 1 Required · 4 suggestions

**Blocking findings**

| Round | Severity | Finding | Fixed in |
| --- | --- | --- | --- |
| 1 | Critical | docs/features/account-credit-limit-approval/README.md:16 - The first `spec-check` run failed because `docs/rules/` was edited (ACC-001/C12, commit 215d1fd) after the scaffold commit, which put src/ files in the branch. The builder then rebased 215d1fd ahead of the scaffold so the second run passed. `amendments: []` still records nothing, and no review round or human closed that failure. - The checklist labels a `docs/rules/` edit after the frozen-spec commit that is not in `amendments:` as Critical. A spec-check failure is a BLOCK that only the reviewer or the human closes, so the builder cannot clear it by rewriting history. The rule may not apply in substance here: the Run trace (row 11 before row 13) shows no test or logic existed when C12 changed, and the change is recorded as a human decision. The human decides. - The human either accepts the reordered history explicitly (record that acceptance in the Canvas `decisions:` and the Build Report) or records the C12 correction as an amendment. Add a Run trace row for the first spec-check failure and the rebase. | Human accepted the reordered history (Canvas `decisions:`, Sync log); trace rows 19-21, 24; closed in round 2 |
| 1 | Required | tests/zava.Plugins.Tests/Account/Plugins/AccountPluginTests.cs:256-263 (with src/zava.Plugins/Services/UserRoleCheck.cs:46) - No test seeds a team that holds a role other than Sales Manager and has a test user as a member. Every refused user (Seller, and SYSTEM in C14) belongs to no team. If the `roletemplateid` condition is dropped from the `throughTeam` query, any team role grants the right and all 15 tests stay green. None of M1-M8 covers that mutation. - The checklist labels a read of other rows tested without a non-matching row seeded as Required: a dropped filter stays green. - In `Pipeline`, add a team holding `Roles.SalespersonName` with Seller as a member. Then re-run the mutation without line 46 and confirm C1/C4/C9/C11 fail. | `2a32c88` (M9 kills C1, C4, C9, C11); closed in round 2 |

**Canvas decisions checked** (round 1, full; round 2 confirmed the scoped ones)

- Sync/Async + stage: Create and Update are both registered Sync PreOperation (AccountPlugin.cs:19-32). A refusal blocks the save, and the Update pre-image is read in the transaction, as the Canvas says.
- Filter: `FilterOn(CreditLimit)` on both steps. A create without `CreditLimit` skipping the step matches the rule (an empty value is allowed). The pre-image captures `CreditLimit` on Update only, as the Canvas `steps` say.
- Update guard: `value <= previous` saves an unchanged or lowered value (C7, C8, killed by M3), and `requested is not decimal` saves a cleared value (C10). This matches the human decision.
- Threshold: a strict `> 50,000` with 50,000 allowed (C3, killed by M8). It is one private constant, by the human decision of the same value in every environment.
- Currency: the amount as entered is compared, and `creditlimit_base` is computed by the harness, not set by hand (C12). Not filtering on `TransactionCurrencyId` is consistent with the decision and recorded as a residual risk.
- Role identity: matched by `roletemplateid` against `Roles.SalesManagerTemplateId` across business-unit copies (C6, killed by M5). Roles held through a team are counted (C5, killed by M1).
- User checked: `ctx.UserId` (C13/C14, killed by M4). A SYSTEM write is refused, per the human decision.
- ADR 0001: `UserRoleCheck` is built with `context.SystemService` in `ProjectServices`, and its summary says it reads as SYSTEM. Only a yes/no reaches the handler, and the message has no role data. C15 uses a role built only to lack Read on role and team, which the harness rules allow (killed by M2).
- Reuse-vs-new: `AccountPlugin` is new on a table that had no plugin class, created with `vela add plugin` + `vela add step`.
- Service-or-helper: `UserRoleCheck` is a shared service, justified as data access plus a decision and a shared business definition. It lives in `Services/`, is registered once and bounded with `Top(1)`. The logic shared by the two steps is one private helper plus a constant.
- Messages: the key is in `ProjectMessages` with 1033 and 1036 texts identical to the approved rule texts. The source is registered in `ProjectServices` and the French text is tested (C11).
- Registry: ACC-001 is added in `docs/rules/account.md`, its cases match the Canvas, and every test carries its `Case` trait.
- (Round 2) C12 history: the reorder is accepted in Canvas `decisions:` and matched by trace rows 19-21 and 24; spec-check is 0 failures (exit 0) against origin/main. Trigger proof: C3 and C8 assert the message and the PreOperation stage. Role check data access: src/ unchanged since 48d8c3f; ADR 0001 still holds.

**Suggestions (non-blocking)** (Nits: 4, applied 4)

1. tests/zava.Plugins.Tests/Account/Plugins/AccountPluginTests.cs:199,276-277 - logical-name strings `GetAttributeValue<Money>("creditlimit_base")`, `["ownerid"]`, `["owningbusinessunit"]` - use the generated `Account` properties. Applied in `2a32c88`.
2. tests/zava.Plugins.Tests/Account/Plugins/AccountPluginTests.cs:1 - no `Fires_On_*` tests; note in the Canvas that C3 and C8 carry the trigger proof. Applied (Canvas `decisions:`).
3. Run trace - the trace jumps from row 14 to row 16; add the missing row. Applied (row 15 existed in `trace.md`, omitted from the round-1 material).
4. docs/features/account-credit-limit-approval/README.md:16 (with Run trace row 19) - add "b6562992 (pre-rebase) = 215d1fd (post-rebase)". Applied (trace row 19 and the Sync log below).

Copied from `.vela-runs/account-credit-limit-approval/review.md`; the verdict is round 2's.

## Sync log
- ACC-001/C12 corrected with the human before any test or logic (55,000 EUR → 48,000 EUR created, the only example that
  separates entered from base amount). The spec commit came after the scaffold commit, so spec-check failed (as
  `b6562992`); it was moved before the scaffold by a rebase (`b6562992` pre-rebase = `215d1fd` post-rebase; final tree
  identical). Accepted by the human in review round 1.
- Canvas Structure synced with what was built: the service takes the SYSTEM `IOrganizationService`; models from the
  four membership tables plus the Salesperson role (`fbce6bc`).
- Rule trace line `Tests:` synced: `AccountPluginTests (CreditLimitWriterPlugin drives C13-C14)`.

## Canvas

### R - Requirements & DoD
« Une limite de crédit supérieure à 50 000 ne peut être accordée que par un responsable des ventes. »
(A credit limit above 50,000 can only be granted by a sales manager.) Rule ACC-001 in `docs/rules/account.md`.

### E - Entities
- account.creditlimit (read: Target and pre-image; never written).
- role (roletemplateid), systemuserroles, teamroles, teammembership (read as SYSTEM, ADR 0001).
- usersettings.uilanguageid (read by the message service for the language).

### A - Approach
- Two Sync **PreOperation** steps on account: Create, and Update with a pre-image of CreditLimit. Validation that
  must block the save → Sync; PreOperation rather than PreValidation because the Update rule compares the new value
  with the pre-image, and only a PreOperation image is read in the transaction.
- Create: refuse when CreditLimit > 50,000 and the user does not hold Sales Manager.
- Update: refuse when the new value > 50,000 **and** it is higher than the pre-image value (or there was none) and
  the user does not hold Sales Manager. The role lookup runs only when the value needs it.
- New plugin: the account table has no plugin class yet → `vela add plugin AccountPlugin`, then `vela add step`.

### S - Structure
- `src/zava.Plugins/Account/Plugins/AccountPlugin.cs` (two steps).
- Service `UserRoleCheck` (shared, `src/zava.Plugins/Services/`): "does this user hold this system role, directly
  or through a team, in any business unit". Trigger: data access plus a decision (queries role membership tables)
  and a shared business definition other rules can reuse. Takes the SYSTEM `IOrganizationService`
  (`context.SystemService`, ADR 0001), registered once in `ProjectServices`; its summary says it reads as SYSTEM.
- Messages: `src/zava.Shared/Messages.cs` (`ProjectMessages`, key `CreditLimitRequiresSalesManager`, 1033 + 1036),
  source registered in `ProjectServices`.
- Models: `vela models --entities role,systemuserroles,teamroles,teammembership --roles "Sales Manager,Salesperson"`
  (Account already generated; `--intersect` would have added 14 unrelated tables; Salesperson is the tests' real
  non-manager role).
- Target solution and publisher: from `PROJECT.md` (confirmed read-only with `vela solution show`).

### O - Operations
```csharp
RegisterStep().OnCreate().PreOperation().Sync()
    .FilterOn(a => a.CreditLimit)
    .Handle(OnCreditLimitGranting);
RegisterStep().OnUpdate().PreOperation().Sync()
    .FilterOn(a => a.CreditLimit)
    .WithPreImage(a => a.CreditLimit)
    .Handle(OnCreditLimitRaising);
```
Handlers: compute "needs approval", then `ctx.GetRequiredService<IUserRoleCheck>().HoldsSystemRole(ctx.UserId,
Roles.SalesManagerTemplateId)`; when false, `throw ctx.BusinessError(ProjectMessages.CreditLimitRequiresSalesManager)`.
Tests: the cases ACC-001/C1-C15 on `PluginPipeline` with `WithSecurity` and the generated `Roles`.

### N - Norms
One plugin class per table (`AccountPlugin`), behaviour-named handlers, the threshold as one private constant,
messages in `ProjectMessages`, `<summary>` naming ACC-001 on each type, usings inside the namespace.

### S - Safeguards
- Legal: Create/Update PreOperation Sync, FilterOn on both (VELA020), pre-image on Update only.
- Role check by `roletemplateid` across business-unit copies (gotcha: a role check by `roleid` passes in the root BU
  only); team roles included.
- No recursion: the plugin writes nothing.
- Residual risks: a bulk `UpdateMultiple`/`CreateMultiple` also runs these steps per row (platform merge) - no
  separate bulk step; a currency change alone is not checked (entered amount only, by decision).
- No secret; stop before `vela apply`.
