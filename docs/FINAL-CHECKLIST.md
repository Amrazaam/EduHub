# Acceptance checklist - deferred testing

Do not treat source inspection as a passed test. Record date, environment, expected/actual result and evidence when the team resumes testing. Use isolated demo accounts and non-personal sample data; do not overwrite the hosted database.

| Scenario | Expected result | Current evidence |
|---|---|---|
| Rebuild reorganized root | .NET/npm build and tests succeed | Pending; earlier 8 tests passed |
| Registration/login/logout | Valid account accepted, invalid rejected | Baseline reported |
| Role/ownership attacks | Unauthorized role or another instructor denied | Pending |
| Admin account controls | Only non-admin Student/Instructor changes; reauthentication | Pending |
| Admin reset/change | Valid reauth, old password invalidated | Pending |
| Password recovery | Real email delivered, reset token expires and cannot be reused | Pending |
| Course authoring/approval | Draft -> Pending -> Published with correct roles | Baseline reported |
| Reorder/bulk upload | Correct order, invalid media rejected | Pending |
| Private B2 access | Anonymous bucket read denied; authorized playback works | Playback reported; negative test pending |
| Local FFmpeg | MP4 output and cover when configured | Local upload reported; verify output |
| Hosted FFmpeg | Currently disabled; direct validated upload | Known limitation |
| Multi-course coupon | Correct server total, no duplicates | Pending |
| Stripe sandbox | Paid completion enrolls; expiration/cancel behavior correct | Paid demo reported; other paths pending |
| Invalid/replayed webhook | Bad signatures rejected, no duplicate enrollment | Pending |
| Quiz types | Correct server grading, no leaked answer key | Baseline quiz reported; all types pending |
| Notes/bookmarks/Q&A | Data persists, correct access and notification | Pending |
| Certificate PDF | Correct student/course, rendering and verification | Demo reported; full rendering/privacy pending |
| Reviews/analytics | Votes and analytics match database records | Pending |
| Somee HTTPS | HTTPS enforced; auth cookies work; cert validation correct | HTTPS liveness reported; hardening pending |

Release blockers for production: default credentials, HTTPS enforcement, SQL TLS certificate validation, full regression/security/privacy review, SMTP delivery, and hosted operational limits. This is a training demo, not a production-ready claim.
