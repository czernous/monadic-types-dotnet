; Unshipped analyzer release

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|------
MT0001 | MonadicTypes.Usage | Warning | Reports `Option<T> == null` and `Option<T> != null` comparisons.
MT0002 | MonadicTypes.Usage | Warning | Reports `Map` projections that nest the same railway, and `MapError` projections that produce a `Result`.
