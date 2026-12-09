---
kind: canvas
slug: account-credit-limit-approval
date: 2026-12-09
status: draft
entity: account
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
open_questions: []
skills: [vela-plan-review, vela-grill, vela-scaffold, vela-models, vela-plugin-testing, vela-plugin-authoring, vela-code-review, vela-apply]
---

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
