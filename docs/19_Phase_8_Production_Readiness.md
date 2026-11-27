# Dwar --- Phase 8: Production Readiness

## Objective

Harden the system only after real functional modules are stable.

## Areas

### Security

-   production secret management;
-   HTTPS;
-   secure JWT signing/key rotation strategy;
-   refresh-token strategy if approved;
-   rate limiting;
-   input validation;
-   CORS allowlist;
-   dependency/security scanning;
-   audit review.

### Observability

-   structured logging;
-   correlation/request IDs;
-   health/readiness checks;
-   metrics;
-   distributed tracing when justified;
-   centralized error monitoring.

### Performance

-   query analysis;
-   PostgreSQL indexes;
-   pagination enforcement;
-   load tests for critical endpoints;
-   connection-pool review;
-   caching only where measurements justify it.

### Delivery

-   CI build/test gates;
-   environment-specific configuration;
-   database migration deployment strategy;
-   rollback strategy;
-   containerization/deployment model when target infrastructure is
    known.

### Data

-   backups;
-   restore test;
-   retention policy;
-   audit retention;
-   migration safety.

## Rule

Do not add Kafka, Kubernetes, Elasticsearch or other
infrastructure merely for appearance. Add components only when a
measured or functional requirement justifies them.

## Definition of Done

The approved production deployment target has documented, tested
deployment, monitoring, backup and recovery procedures.
