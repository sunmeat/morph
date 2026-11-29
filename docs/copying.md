# Copying into an existing object

[Українська](uk/copying.md) · [README](../README.md)

Use `Copy(source, destination)` for trusted inputs with mutable destinations. It stages conversion of all selected public members before the first destination write. Nested incoming values are mapped into replacement objects. Init-only members are skipped. Arbitrary setter failures and side effects can leave some changes applied. [Protected updates](partial-updates.md)
