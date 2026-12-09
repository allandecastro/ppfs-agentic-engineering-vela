# Rules - account

### ACC-001 - A credit limit above 50,000 is granted by a sales manager only
Since: account-credit-limit-approval (2026-12-09)

Given a user who does not hold the Sales Manager security role (neither directly nor through a team they belong to)
When the user creates an account with a credit limit above 50,000, or raises an account's credit limit to a value above 50,000
Then the save is refused with CreditLimitRequiresSalesManager
Otherwise (the user holds Sales Manager; the new value is 50,000 or less, or empty; or the value is unchanged or lowered) the save goes ahead

Cases (the functional spec of the tests - each test carries its id as [Trait("Case", "<id>")]):
  - ACC-001/C1 Given a user without Sales Manager, When they create an account with a credit limit of 60,000, Then it is refused with CreditLimitRequiresSalesManager
  - ACC-001/C2 Given a user holding Sales Manager directly, When they create an account with a credit limit of 60,000, Then it is created
  - ACC-001/C3 Given a user without Sales Manager, When they create an account with a credit limit of exactly 50,000, Then it is created
  - ACC-001/C4 Given an account at 40,000 and a user without Sales Manager, When they raise it to 60,000, Then it is refused with CreditLimitRequiresSalesManager
  - ACC-001/C5 Given a user holding Sales Manager only through a team they belong to, When they raise an account from 40,000 to 60,000, Then it is saved
  - ACC-001/C6 Given a user holding Sales Manager in a child business unit, When they create an account with a credit limit of 60,000, Then it is created
  - ACC-001/C7 Given an account at 80,000 and a user without Sales Manager, When they lower it to 60,000, Then it is saved
  - ACC-001/C8 Given an account at 60,000 and a user without Sales Manager, When they send 60,000 again unchanged, Then it is saved
  - ACC-001/C9 Given an account at 60,000 and a user without Sales Manager, When they raise it to 70,000, Then it is refused with CreditLimitRequiresSalesManager
  - ACC-001/C10 Given an account at 80,000 and a user without Sales Manager, When they clear the credit limit, Then it is saved
  - ACC-001/C11 Given a user without Sales Manager whose UI language is French, When they create an account with a credit limit of 60,000, Then it is refused with the French text of CreditLimitRequiresSalesManager
  - ACC-001/C12 Given a user without Sales Manager and an account in EUR (1 USD = 0.9 EUR), When they create it with a credit limit of 48,000 (53,333 in the USD base currency), Then it is created: the amount as entered is compared, whatever the currency
  - ACC-001/C13 Given a caller without Sales Manager whose operation runs on behalf of a Sales Manager (impersonation), When the operation sets a credit limit of 60,000, Then it is saved: the user checked is the one the operation runs as
  - ACC-001/C14 Given code that writes as SYSTEM, When it sets a credit limit of 60,000, Then it is refused: SYSTEM holds no role
  - ACC-001/C15 Given a Sales Manager whose roles grant no Read privilege on security roles or teams, When they create an account with a credit limit of 60,000, Then it is created: the roles are read as SYSTEM

Messages (what the user sees - its key, then its text in each language the project supports, approved by the human):
  - CreditLimitRequiresSalesManager
      en: "Only a sales manager can grant a credit limit above 50,000. Ask a sales manager to set this credit limit."
      fr: "Seul un responsable des ventes peut accorder une limite de crédit supérieure à 50 000. Demandez à un responsable des ventes de saisir cette limite."

Exceptions / assumptions:
  - "Sales manager" is the system role Sales Manager, recognised by its role template id, in any business unit
  - Integrations, imports, application users and flows follow the same rule: their user must hold Sales Manager
  - The threshold is fixed at 50,000 in every environment; 50,000 itself is allowed
  - The user's roles and team memberships are read as SYSTEM (ADR 0001); the user only gets the refusal, never role data

Implementation: AccountPlugin.OnCreditLimitGranting · Create · PreOperation · Sync; AccountPlugin.OnCreditLimitRaising · Update · PreOperation · Sync
Tests: AccountPluginTests (CreditLimitWriterPlugin drives C13-C14)
