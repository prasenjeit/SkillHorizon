# 19 Question families

Parent: [Master plan](README.md)

Status: `not-started`

Depends on [18 Assessment integrity](18-assessment-integrity.md) being `done`. Decisions: [ADR-017](../architecture/06-decisions.md), [ADR-018](../architecture/06-decisions.md).

## Outcome

A sitting serves question-family instances from pre-rendered pools. No person sees a family twice, and no instance is served twice in a zone. From L3 the deciding fact sits behind panels or commands, sent one at a time up to the open limit. Content arrives as a signed bundle through an audited importer; the public repository holds synthetic families only. A replay of 5,000 sittings shows 0 repeated instances.

## Out of scope

Authoring families and the generator itself (they live in the private content repository), SME sign-off of real content, and Mira.

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 19.1 | Schema: `family`, `family_version` (with the IB-05 item record: author, reviewer, rubric version, status, change history), `instance` (unique content hash, branch, platform, correct choice, panels, probe), `served_instance` (unique per zone), `panel_open` | not-started |
| 19.2 | Bundle format with a hash manifest. Importer requires the authoring grant, checks every hash, refuses unapproved families, and writes an audit row. Synthetic fixture bundle for tests | not-started |
| 19.3 | Selection: unseen family at the target level, unseen facet first, least-exposed family, then an unused instance claimed with `FOR UPDATE SKIP LOCKED`. No family in more than 15% of sittings, counting waves and rolling intake together. Alarm when a pool passes 80% used | not-started |
| 19.4 | Panel endpoint: sends one panel on request, enforces the open limit, records which panels were opened | not-started |
| 19.5 | Sitting page: screen, panel list with the open budget, terminal style for hands-on families, timer. Matches the persona HTMLs | not-started |
| 19.6 | Probe and rubric stored per instance and shown to a validator, never to the person | not-started |
| 19.7 | Family statistics snapshot: right-answer rate per branch and level, time taken, panel opens. A family can be retired without deleting history | not-started |
| 19.8 | Import the C-01 pilot in a private environment and replay 5,000 sittings: 0 repeated instances, no family over 15% exposure | not-started |
