# Feature scope and evidence

Status labels: **Source** means implementation is present in the supplied source, not a passed acceptance test. **Reported** means earlier project-owner build/deployment/demo evidence, not a new execution. **Pending** means verification or implementation remains incomplete.

| Area | Current scope | Evidence |
|---|---|---|
| Authentication | Identity cookie login/logout, Student registration, profile, change/reset password | Source; baseline demo reported |
| Authorization | Student/Instructor/Admin; controller role and service ownership checks | Source; full negative tests pending |
| Catalog | Search, category and level filters, published courses, instructor discovery | Source; baseline demo reported |
| Cart and favorites | Browser localStorage lists; server quotes and durable payment/enrollment records | Source; paid checkout reported |
| Checkout | 1-20 courses, coupons, EGP sandbox, paid webhook fulfillment, history/cancel/receipt | Source; online paid demo reported |
| Instructor | Course/section/lesson CRUD, reorder, upload, quiz authoring, announcements/Q&A | Source; baseline free-course workflow reported |
| Media | Private B2, Azure alternative, local provider; signed URLs; optional FFmpeg | Source; local and online playback reported; hosted FFmpeg disabled |
| Learning | Free enrollment, completion tracking, Choice/Boolean/Text quiz grading, notes, bookmarks | Source; baseline learning reported |
| Engagement | Questions/answers, announcements, notifications, review and helpful vote | Source; full verification pending |
| Certificates | Completion/pass rules, verification code, PDF, LinkedIn share dialog | Source; certificate demo reported; public names require consent |
| Admin | Approval, categories, stats, analytics, coupons, account disable/role change, non-admin password reset | Source; approval reported; additional Admin management pending |
| Email | SMTP recovery, 30-minute tokens, optional local pickup | Source; Gmail configured; delivery pending |
| CI | .NET build, xUnit, npm build and audit | Source; earlier 8 tests passed reported; current run unverified |

## Technology deviations and limitations

React/Vite replaces a traditional MVC Razor frontend; ASP.NET Core MVC controllers serve JSON. Somee replaces Azure hosting; Backblaze B2 replaces active Azure Blob storage (Azure code remains). No Vercel deployment. No real charges/payouts or full accounting/refund subsystem. Hosted video processing is disabled. No watch-time attestation, full security/accessibility audit, durable encoder queue or full acceptance verification. Cart and favorites remain browser-local. Admin role creation/promotion is not provided by the current account management endpoint. Payment handling is limited to paid completed and expired checkout events. Confirm official requirement compliance separately with the supervisor; this document does not claim all requirements are fulfilled.
