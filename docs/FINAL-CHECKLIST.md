# Acceptance checks (not yet executed)

Run local Build-Updated.ps1 and check npm audit first. Test with isolated demo accounts and sample course videos. Record expected and actual results, evidence and fixes.

| Scenario | Expected result |
|---|---|
| Register/login/logout | Valid account logs in; wrong password rejected |
| Student opens admin or instructor API | 403, no changes |
| Instructor edits another instructor's course | 403/404, no changes |
| Disable an account | Cannot log in; old session invalidated after validation interval |
| Reset password from admin | New generated password works; old password rejected |
| Forgot password | Local .eml or configured real SMTP link works once within validity |
| Course create, edit, draft, review, publish | Only intended role can publish |
| Bulk upload, valid and bad files | Upload valid media; rejected files shown and retryable |
| Private Blob | Public anonymous access denied; authorized playback works |
| FFmpeg | MP4 generated, cover generated if missing, invalid file rejected |
| Cart, discounts, free enrollment | Server quote correct; duplicate enrollment rejected |
| Stripe test checkout multi-course | Paid webhook creates enrollment; failed/expired not enrolled |
| Invalid Stripe signature | Webhook rejected; no enrollment |
| Duplicate Stripe event | No duplicate enrollment/payment changes |
| Quiz types and answers | Server grades each type; no answer key in question response |
| Notes, bookmark, Q&A, announcement | Saved, permission checked, notification generated |
| Certificate | Completion and pass rules; PDF Arabic/English visually verified; public verify route |
| Review voting | Correct count, duplicates prevented |
| Admin analytics and report | Values match recorded payments; CSV opens correctly |
| Vercel/Azure | HTTPS, auth cookie and CSRF, API proxy, public certificate links, private videos |

Open limitations: advanced analytics/reporting, refunds and real financial accounting, full video job queue, verified watch-time, every possible input/role edge case, full accessibility/security review and complete API documentation/manual/presentation. Do not label as production ready until verified. Confirm any deviations from the official technology list with the supervisor.
