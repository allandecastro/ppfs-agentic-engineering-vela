---
date: 2026-12-09
decision-makers: [human]
applies-to: scoped
tables: [role, systemuserroles, teamroles, teammembership]
areas: [security, data-access]
---
# 0001 - SYSTEM only reads security metadata

## Context
Some rules depend on the security roles of the user an operation runs as. A user may lack the Read privilege on
security roles or teams, so reading their memberships as the user would refuse a legitimate manager or fault.

## Decision
Plugins read and write business data as the user the step runs as (`ctx.Service`). The roles and team memberships
of a user are read as SYSTEM (`ctx.SystemService`), through one shared service whose summary says so. What reaches
the user is the outcome of the check (allowed or refused), never role or team data.

## Consequences
A role check works whatever the user's privileges on `role` and `team`; a test proves it with a role that grants no
such Read privilege. Any other SYSTEM read or write needs its own decision in a Canvas or a new ADR.
