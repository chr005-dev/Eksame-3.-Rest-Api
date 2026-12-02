# API configuration

The administrator login endpoint (`POST /api/auth/login`) requires these `Jwt` settings:

- `Key`: JWT signing key.
- `AdminUsername` and `AdminPassword`: administrator credentials.
- `Issuer` and `Audience`: JWT issuer and audience.

Provide these values through deployment environment variables, user secrets, or another secret store (for example `Jwt__Key` for the signing key). Do not commit credentials or signing keys. Login responds with `503 Service Unavailable` when a required value is missing; configure the same signing key, issuer, and audience for JWT validation.
