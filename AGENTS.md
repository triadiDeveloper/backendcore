# BackendCore repository instructions

- Respond in Bahasa Indonesia; use English for source and technical documentation.
- Target: v0.1.0-alpha.12. Continue existing work; release remains HOLD until actual acceptance.
- Read HANDOFF.md, PLANS.md, IMPLEMENTATION-STATUS.md, REQUIREMENTS-TRACEABILITY.md and
  VERIFICATION-EVIDENCE.md before changes. Canonical requirements reside under
  `.agents/skills/backendcore-ssdlc/`; active alpha.12 overrides historical sections.
- Domain is BCL-only. Application references Domain only. No DbContext/HttpContext/OData in
  inward contracts. Preserve SQL mappings, migration ownership, public contracts and unrelated work.
- Company and Employee are the only active Organization/HR resources. Do not invent consumer policy.
- Business timestamps use explicit configured local time; security/lease/protocol expiry is absolute.
- Never disable vulnerability auditing, suppress security gates, invent migrations or run old binaries
  as evidence for new source. Record failed/skipped checks and post-test changes explicitly.
- Sensitive writes require live authorization, tenant/company scope, approved encrypted request and
  operation-bound step-up. No default admin password or fabricated factor/provider success.
- Never apply migrations, publish, provision paid resources, send real messages or change production
  without appropriate explicit authorization. No destructive operations or volume deletion.
- Run scripts/Build.ps1 and scripts/Test.ps1 when available; maintain traceability and handoff.
