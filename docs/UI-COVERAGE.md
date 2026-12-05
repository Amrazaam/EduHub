> **Historical reference.** This file describes an earlier development stage. For the current source, deployment and verification status, see [FINAL-START-HERE.md](FINAL-START-HERE.md). Do not apply old patches or treat older limitations/test results as current.

# EduNova PDF design → EduHub React

Reference: uploaded **EduNova - Learning Platform.pdf**, 29 pages. App uses the English EduHub logo with Arabic RTL interface. The logo appears in the header, footer, authentication, dashboard and certificates. Tajawal is loaded from Google Fonts, with local fallback. Purple #5143e8, navy #1d1b48, lavender-gray backgrounds, RTL text and navigation, gradient course cards, white panels and responsive mobile navigation follow the reference design system. Actual implementation is an adaptation; original Figma component assets/fonts were not exported. Font fallback is used if Google Fonts is unavailable.

| PDF page | Screen | Coverage in source |
|---|---|---|
| 1 | Home | Adapted hero, features, courses, CTA, footer. Demo metrics are real counts or clearly illustrative. No fabricated reviews. |
| 2 | Catalog | Search, category/level/price filters, sorting and real courses; no server pagination. |
| 3 | Course details | Navy heading, price card, curriculum, instructor name/reviews, free enrollment or Stripe test single-course checkout. |
| 4 | Classroom | Video, lessons, progress, completion, next lesson, quiz and certificate. |
| 5 | Cart | Browser-local cart with item removal, total and per-course checkout link; no multi-course checkout/coupons. |
| 6 | Instructor dashboard | Sidebar, real course/enrollment counts, recorded test sales and bar chart. |
| 7–8 | Login/register | RTL split-screen, existing Identity flow. Student registration only. Seeded instructor/admin. No Google login. |
| 9–11 | Password recovery / OTP / reset | Not implemented; requires verified email delivery and token flow. No fake success screens. |
| 12 | Favorites | Browser-local storage, toggle favorites, copy to cart. Not synchronized across devices. |
| 13–14 | Payment & success | Stripe-hosted single-course test checkout only; access granted after verified webhook, no local collection of card details, no wallet/Fawry or fake receipt. |
| 15 | My courses | Real enrollment counts, progress cards, continue-learning banner and status filter. |
| 16 | Profile | Update name/phone via SQL Server; email read-only, other settings not implemented. |
| 17–18 | Instructor courses and builder | Grid, status/search, CRUD, curriculum, pricing, media upload (local private storage), quiz builder. |
| 19 | Students | Scoped instructor enrollments and progress list. |
| 20 | Earnings | Recorded paid test sales and history; no bank balance or payout. |
| 21 | Teachers | Directory based on published courses; no full instructor profile pages. |
| 22 | About | Adapted about page. |
| 23 | Contact | Not implemented (no mail service). |
| 24 | FAQ | Functional accordion with actual app guidance. |
| 25 | 404 | 404 screen and home link. |
| 26–29 | Mobile variants | Responsive layouts, mobile navigation, stacked panels. Not pixel-tested. |
| Additional | Admin, quiz, certificate | Styled to same design; admin role protection, quiz, browser-printable certificate. |

No full browser render or SQL Server test in authoring environment. The source is not guaranteed pixel-identical or fully production-ready. See README and FEATURES for test plan and gaps.
