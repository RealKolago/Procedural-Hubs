## Change and verification

Describe the change, how to reproduce it and which checks ran. Note any untested behavior. For documentation-only changes, mark runtime checks as inapplicable.

## Runtime impact

For routine changes, summarize focused checks and any suspected regression. Reserve the full comparison below for major milestones.

- Standalone KSP 1.12.5 and optional integrations tested
- CPU and GPU frame times, edit latency and allocation changes against the baseline
- Ownership and cleanup on replacement, cancellation, part removal and scene exit
- Repeated-cycle results, open regressions and missing measurements

Use the scenarios in `docs/architecture/performance.md`. Include the build, craft and environment for comparable measurements.
