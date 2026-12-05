> **Historical reference.** This file describes an earlier development stage. For the current source, deployment and verification status, see [FINAL-START-HERE.md](FINAL-START-HERE.md). Do not apply old patches or treat older limitations/test results as current.

# Release regression checklist

Previous build and end-to-end local happy path were reported successful by the user. This new release changes the interface, seed strings, payment availability, and hosting config; all checks below must be rerun before release.

- [ ] Back up local DB; preserve App_Data/media and existing files.
- [ ] `dotnet build EduHub.sln` and `npm run build` succeed; commit lockfile.
- [ ] Local API health, course list, all 3 role logins; sign out, refresh and sign in again.
- [ ] Course filters (search, category, price, free-only, reset), course card links, cart and wishlist counts; switching accounts keeps distinct local lists.
- [ ] Arabic RTL labels and English brand logo, desktop/mobile sidebar visible, forms/tables not clipped; verify all relevant pages in browser.
- [ ] Instructor creates free draft course, saves section/lesson, uploads sample video, creates quiz; green save message; submits to review.
- [ ] Admin publishes, public course catalog displays new course, existing student enrolls and plays video; completion persists, quiz graded and certificate obtained.
- [ ] Certificate verify link, copy link, print/PDF; non-ASCII names use browser print.
- [ ] Security: student cannot open admin routes, edit another instructor's course, access unenrolled private lesson, or enroll in paid course for free; duplicate enrollments prevented.
- [ ] Disabled checkout shown without Stripe credentials; test checkout + signed webhook only when configured, no duplicate enrollment.
- [ ] GitHub has no secrets or private uploaded media; cloud credentials differ from local demo password.
- [ ] Production frontend health/courses, cookie/CSRF flow, instructor upload, public certificate, mobile view.
- [ ] Local single-server release fallback works even without cloud hosting.

Known gaps: Stripe/Azure hosting have not been tested here; no Azure Blob, multi-course checkout, coupon/OTP email, full automated suite or production security audit. UI is an adapted Arabic design, not an exact pixel reproduction.
