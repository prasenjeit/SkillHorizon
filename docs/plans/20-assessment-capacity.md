# 20 Assessment capacity

Parent: [Master plan](README.md)

Status: `not-started`

Depends on [18 Assessment integrity](18-assessment-integrity.md) being `done`. Can run beside 19.

## Outcome

One zone runs 1,000 people in a sitting at the same time, plus 200 people reading dashboards, inside these limits: start a sitting p95 under 2 s, submit an answer p95 under 500 ms, errors under 0.1%, database connections under 80% of the limit, and 0 repeated instances. The load test runs in CI on demand and its report is kept. Two replicas of each web-facing host run behind a load balancer.

## Out of scope

The 25,000-sitting zone envelope, multi-zone routing, and autoscaling.

## Micro-steps

| Step | Work | Status |
|------|------|--------|
| 20.1 | Connection budget: Postgres `max_connections`, Npgsql pool size per host and replica, and PgBouncer in transaction mode. Written down as a table in the runbook | not-started |
| 20.2 | Learning service caches the sitting grant for about 60 s and calls core with a resilient HttpClient (timeout, retry, circuit breaker) | not-started |
| 20.3 | Rate limits per person and per IP on sitting start, answer, and panel open | not-started |
| 20.4 | Two replicas per web-facing host behind a load balancer. Session state and data-protection keys shared through Redis; the web host keeps nothing in memory that a second replica needs | not-started |
| 20.5 | k6 script: 1,000 virtual people take a full sitting with 30–90 s think time; 200 read dashboards. Pass/fail on the outcome limits | not-started |
| 20.6 | CI workflow: build, unit tests, and the load test on manual trigger | not-started |
| 20.7 | Runbook: connection table, pool alarm, what to scale first, how to read the load report | not-started |
