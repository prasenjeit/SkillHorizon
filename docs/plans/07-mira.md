# 07 Mira

Parent: [Master plan](README.md)

Status: `not-started`

Depends on [18 Assessment integrity](18-assessment-integrity.md) being `done`. Decisions: [ADR-004](../architecture/06-decisions.md), [ADR-019](../architecture/06-decisions.md), [ADR-020](../architecture/06-decisions.md), [ADR-021](../architecture/06-decisions.md). Open questions: M1, M2, M4, M5, M8.

> 3 Dec 2026: rewritten from the reference prototype's employee conversation. The first version of this plan placed Mira in a separate Python service and had her conduct the sitting inside the chat. The prototype hands off to the sitting page instead, and ADR-021 keeps her in the learning service. The defaults in the open questions apply until they are answered.

## Outcome

The employee home is a conversation with Mira, working end to end on the data the system already holds. On each visit she says what changed since the last one: first visit, sitting open or ready to seal, result sealed, an area not measured, path built, a step due or late, evidence waiting, a step validated. Each message has a card and chips that open the sitting, the path, a task, or a fixed answer. A person can type a question. With a model connected, she answers it from their own record only. With none, she says free questions are not switched on. She never says a number the server did not compute, never writes to a career record, and never sees item text or another person.

## Out of scope

Facet findings, paths aimed at facets, per-area dates, and closing a step with check questions ([21](21-mira-coaching.md)). Step checks, the midpoint and the quarterly measurement ([22](22-measurement-ladder.md)). Mira for other personas. Voice. Choosing the model provider (M1).

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 07.1 | Conversation store in the progress database: one conversation per person, messages (who, kind, text, card, chips, the fact sheet it was built from, time), and the person's last-visit time | not-started |
| 07.2 | Fact sheet: one read for the signed-in person of skills, targets, sealed levels and bands, `not measured` areas, open sitting, path steps with due dates, evidence and validation state. Learning-service data plus one call to core. No item text | not-started |
| 07.3 | Briefing builder: a pure function from (fact sheet now, fact sheet at last visit) to an ordered list of typed messages with cards and chips. Unit tests for each event, including first visit and nothing changed | not-started |
| 07.4 | Fixed answers from configuration and the fact sheet: why these skills, who sees my result, what moves my level, what happens next. No model | not-started |
| 07.5 | Model port `IAssistantModel`, a "not connected" adapter as the default, and one provider adapter behind configuration. A model is used only when it is listed in `audit.model_register`. Timeout, a token budget per person per day, and metered cost | not-started |
| 07.6 | Free-text answer: the model gets the fact sheet and read-only tools for the signed-in person. The reply is checked: every number, date and skill name must be in the fact sheet, or the plain fact is shown instead. Requests to change a record are declined with the page that does it | not-started |
| 07.7 | Web: the conversation becomes the employee home. Message stream, cards (readiness strip, skill card, path, task, hand-off), chips, and the free-text box. The dashboard, skills, path, tasks and assessment pages stay and are linked from the cards | not-started |
| 07.8 | Safety proofs: no write tool exists; another person's data cannot be reached; item text, keys and rubrics never appear in a prompt; text inside evidence notes and course titles cannot instruct Mira | not-started |
| 07.9 | Evaluation set: at least 50 questions with the facts each answer must use and must not invent. Pass mark agreed with the owner. Runs in CI against the configured model, on manual trigger | not-started |
| 07.10 | Transcript kept per M5: the person reads their own, it is in their personal export, and it is deleted after the retention period | not-started |

## Done means

A new person signs in, is greeted, sees their skills and targets, is handed to the sitting, comes back to a read-out of what was sealed and what was not measured, sees their path, and can ask "why is Python not measured?" and get an answer built from their record. The same flow works with no model connected, minus the free answer.
