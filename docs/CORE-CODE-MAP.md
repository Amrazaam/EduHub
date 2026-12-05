> **Historical reference.** This file describes an earlier development stage. For the current source, deployment and verification status, see [FINAL-START-HERE.md](FINAL-START-HERE.md). Do not apply old patches or treat older limitations/test results as current.

> Historical Core Update notes. For this cumulative version, see FINAL-CODE-MAP.md and FINAL-CHECKLIST.md.

# Code map — explain the project in the discussion

Flow: React components → `/api/...` ASP.NET Core MVC controllers → services → Repository / Unit of Work → EF Core → SQL Server. Identity handles password hashing, roles and authentication. Anti-forgery tokens protect write requests; the Stripe webhook uses its own signature authentication instead of browser CSRF.

| File | Responsibility |
|---|---|
| Data/Entities.cs | Existing EF entities, DbContext and model relationships |
| Data/FeatureEntities.cs | Additional feature tables: coupons, notes, posts, votes, notifications |
| Data/Repository.cs | Existing generic data access and Unit of Work (unchanged) |
| Services/CheckoutService.cs | Validates cart against SQL, rejects already-owned courses, calculates discounts via pricing strategy |
| Services/QuizGrading.cs | Creates, validates and grades the 3 question types without exposing answers before submission |
| Services/StudyService.cs | Enrolled-user notes, discussion access, announcements and progress observer |
| Services/LearningService.cs | Existing course and learning logic, now connects to quiz grading and the progress observer |
| Web/Controllers/PaymentsController.cs | Checkout session, stored expected prices, signed webhook, receipt and cancellation |
| Web/Controllers/StudyController.cs | Student/instructor endpoints for study tools, notifications and votes |
| Web/Controllers/AdminManagementController.cs | Admin-only account settings, coupons and sales summaries |
| Web/Controllers/CurriculumController.cs | Reorder only the instructor's own draft sections and lessons |
| Web/MediaStorage.cs | Switches local storage to Azure Blob when configured |
| Web/Controllers/MediaController.cs | Validates uploads, checks permissions before serving local media or SAS |
| Web/Program.cs | DI registrations, authentication, CSRF, rate limiting and application startup |
| frontend/src/features/Checkout.jsx | Cart quote and checkout UI |
| frontend/src/features/PurchaseHistory.jsx | Confirmed/expired transactions and printable receipt |
| frontend/src/features/Study.jsx | Notes, bookmarks, discussions, notifications |
| frontend/src/features/Management.jsx | Coupon, account, thumbnail and admin analytics interfaces |
| frontend/src/features/QuizEditor.jsx | Instructor question builder |
| frontend/src/features/Reorder.jsx | Accessible drag/drop ordering UI |
| frontend/src/main.jsx | Existing routes and screens, imports new components; old screens still contain compact legacy code |
| database/Upgrade-Features.sql | Explicit, additive SQL update for existing DB (not an EF migrations history) |

## Key explanations
- Strategy: StandardPricing versus DiscountPricing implements the same IPricingStrategy, so server totals use one strategy depending on valid coupon.
- Observer: LearningService invokes IProgressObserver on newly completed lessons; ProgressNotificationObserver records a notification in the same unit of work.
- Repository: separates LINQ database queries and mutations from controllers; Unit of Work calls SaveChangesAsync. In payment flows an explicit serializable SQL transaction protects enrollment fulfillment.
- Payment: browser can't decide amount or success. Server stores each checkout line, signs/validates webhook against Stripe secret, checks amount/currency, and inserts enrollments only after confirmed paid event. A redirect alone never unlocks a paid course.
- Media: private local file or private Azure blob. Server verifies access using course ownership/enrollment before generating a temporary SAS. Public course cover is intentionally viewable. No compression or video.js integration is claimed.
- Passwords: existing Identity hashing and recovery token workflow kept; no original user passwords stored or displayed.
