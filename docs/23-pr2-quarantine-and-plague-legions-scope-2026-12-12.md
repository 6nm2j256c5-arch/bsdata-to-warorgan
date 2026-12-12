# PR #2 quarantine and Death Guard scope regression (2026-12-12)

## Decision

Do not merge PR #2 or transplant its build workflows as-is. Its head is based on a divergent history and is not mergeable with `main`. More importantly, its Death Guard workflow contains an explicit release assertion that requires six Nurgle daemon datasheets to be listed in `ExcludedAlliedUnits`:

- Beasts of Nurgle
- Great Unclean One
- Nurglings
- Plague Drones
- Plaguebearers
- Rotigus

That assertion is incompatible with the required Death Guard roster behavior. These datasheets must remain available through the Death Guard **Tallyband Summoners** detachment and its **PLAGUE LEGIONS** rule, subject to the current official restrictions. They are not generic Chaos Knights allies and must not be excluded from the Death Guard catalogue.

## Reusable work from PR #2

The useful Defiler work is the slot-specific paid-wargear mapping and its regression test. In particular, two independent Defiler heavy-weapon slots choosing the same Hades Lascannon must retain distinct option keys and charge the 10-point cost for each selected slot (20 points total). This behavior must be preserved when the implementation is transplanted.

The PR #2 branch also contains an attempted fail-closed change in `MfmOverrideApplier.Apply`. It throws when warnings were added, but only after mutating the input roster. It is therefore **not transactional** and must not be described or relied on as atomic. Its added regression test proves that an exception is thrown; it does not prove that the input graph remains unchanged.

## Required transplant conditions

Before any PR #2 implementation is reused:

1. Start from the current `main` history; do not merge or rebase the divergent PR #2 branch wholesale.
2. Port only the minimal Defiler slot-specific implementation and its tests, after reviewing dependencies and model compatibility.
3. Remove the six-daemon exclusion assertion and any data filtering that implements it.
4. Keep Nurgle daemon datasheets as their own faction datasheets and expose them only through Tallyband Summoners / PLAGUE LEGIONS when the detachment is selected and the official rule permits them.
5. Keep Chaos Knights in the separate generic **Allied Units** subsection. Do not mix Chaos Knights with Plague Legions daemons.
6. Implement and test failure atomicity: a late missing target, invalid paid cost, or ambiguous slot must leave the entire input dataset unchanged. A warning followed by an exception after partial mutation does not satisfy this requirement.
7. Run the tests against a real, pinned BSData catalogue snapshot before accepting the port.

## Release gate

This is a scope and implementation quarantine note, not evidence that the Defiler code has been ported or that a release database is ready. Keep PR #2 and PR #6 unmerged. Do not set MFM points validation to verified, and do not publish a ZIP, until the production importer validates exact official capture provenance, applies changes atomically, preserves Plague Legions access, and passes the real-catalogue audit.
