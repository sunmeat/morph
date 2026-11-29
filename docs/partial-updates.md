# Protected partial updates

[Українська](uk/partial-updates.md) · [README](../README.md)

`Update` requires at least one destination allowlist expression, and `UpdateJson` uses the same policy. Extra fields are ignored by default. Set `RejectUnlisted` for strict request payloads. An absent `Optional<T>` leaves a member alone. An explicitly supplied null or default is an input value. Allowing a nested member permits replacing that entire public subtree. Treat permissions and validation as application concerns.
