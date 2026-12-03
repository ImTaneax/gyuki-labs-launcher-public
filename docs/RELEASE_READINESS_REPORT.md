# Release Readiness — v0.1.0 Public Preview

Date: 2026-12-03 · Source commit: `3808829` · Status: **ready for owner review, not published** (repository and
release draft are private).

| Gate | Status | Evidence |
|---|---|---|
| Build and tests | PASS | 129/129, see TEST_RESULTS.md |
| Artifacts from final source | PASS | installer and portable built from `3808829`, SHA-256 file alongside |
| Install / first start | PASS | silent install exit 0, window opens |
| UI at 100/125/150 % | PASS (layout) | see TEST_RESULTS.md; real-scale text crispness not re-checked |
| Clean public history | PASS | single commit, GitHub noreply author; development history stays private |
| Secrets / personal data | PASS | scan of tracked files: no tokens, keys, passwords; no private e-mail; no internal agent files |
| License | PASS | MIT for the launcher; third-party components MIT (Apache-2.0 test-only); runtime GPL separate |
| Code signing | NOT DONE | unsigned; documented in README and KNOWN_ISSUES |
| Game launch with public runtime | NOT TESTED | outside this release test |

Publication (repository visibility and release) is decided by the owner.
