# Code map for the discussion

| Folder/file | Responsibility |
|---|---|
| EduHub.Data/Entities.cs, FeatureEntities.cs | EF Core entities and relationships |
| EduHub.Data/Repository.cs | Repository and Unit of Work abstraction |
| EduHub.Services/LearningService.cs | Courses, enrollments, progress, quiz flow |
| EduHub.Services/CheckoutService.cs | Server-side pricing and discount Strategy |
| EduHub.Services/QuizGrading.cs | Question validation and grading |
| EduHub.Services/StudyService.cs | Notes, questions, announcements, progress Observer |
| EduHub.Web/Controllers | HTTP API, validation, roles, response codes |
| EduHub.Web/MediaStorage.cs | Local, Azure Blob or Backblaze B2 provider selection |
| EduHub.Web/BackblazeStorage.cs | S3-compatible private upload and 20-minute signed GET URL |
| EduHub.Web/Controllers/PasswordsController.cs | Identity reset/change and SMTP recovery |
| EduHub.Web/Seed.cs | EnsureCreated, Identity roles, optional demo seed |
| EduHub.Web/VideoProcessing.cs | Optional FFmpeg encoding and first-course cover generation |
| EduHub.Web/CertificatePdf.cs | Unicode PDF certificate from verified stored record |
| EduHub.Web/Program.cs | Dependency injection, authentication, CSRF, route setup |
| frontend/src/main.jsx | App entry and route definitions |
| frontend/src/common.jsx | Shared state and small reusable components |
| frontend/src/layout.jsx | Navigation and application layouts |
| frontend/src/pages/Catalog.jsx | Public course discovery, cart, favorites |
| frontend/src/pages/Account.jsx | Sign-in and password management |
| frontend/src/pages/Learning.jsx | Student classroom, quizzes, certificates, history |
| frontend/src/pages/Instructor.jsx | Instructor dashboard and course authoring |
| frontend/src/pages/Admin.jsx | Admin dashboard and user management |
| frontend/src/features | Dedicated interactive features, including VideoPlayer and BulkUpload |
| frontend/src/api.js | Same-origin API client and CSRF tokens |
| database/Upgrade-Features.sql | Additive upgrade of existing SQL Server schema |
| tests/EduHub.Tests | Unit and isolated repository tests |
| .github/workflows/ci.yml | Build/test/audit on push and pull request |

## Explain one request end to end
React calls an API endpoint with an auth cookie and CSRF token for writes. MVC controller checks role and input. Service checks ownership and business rules. Repository exposes EF Core queries; Unit of Work saves changes. The API returns JSON and React updates the view. Stripe payment fulfillment happens only after a signed webhook with a matching stored amount/currency/session; browser redirect alone cannot enroll the student. For a PDF certificate, the code resolves a stored verification record, formats a Unicode PDF, and downloads it. For uploaded videos, the application checks instructor ownership and draft status before optional transcoding and upload; playback checks enrollment or ownership before granting a short-lived Azure read SAS, B2 presigned URL, or local streaming.


## Important details from the final source

- `frontend/src/common.jsx` uses localStorage for cart/favorite lists; payment, enrollment, lesson progress and other durable records are persisted server-side.
- `PaymentsController.cs` uses Stripe HTTP requests and HMAC signature verification; it processes paid completed and expired Checkout events, not all Stripe event types. `CheckoutService` selects StandardPricing or DiscountPricing, and `Rules.Cents` rounds server prices.
- `StudyService.cs` checks enrollment or instructor ownership for posts; Student questions, Instructor answers/announcements, notification on announcement. `IProgressObserver` and `ProgressNotificationObserver` demonstrate a direct notification observer, not a distributed event bus.
- `QuizGrading.cs` grades Choice/Boolean/Text answers; text matching trims and ignores case rather than using AI grading.
- `AdminManagementController.cs` manages analytics, coupons and non-admin accounts. Admin promotion is explicitly refused by the current account action.
- `Program.cs` registers DI, Identity, EF, global antiforgery and password-related rate limiting; serves static frontend and API. It does not contain HTTPS-redirection middleware.
- `database/Upgrade-Features.sql` is additive with a transaction; `Seed.Initialize` does not migrate existing databases.

See [API.md](API.md) for the controller route inventory and [ERD.md](ERD.md) for the model. This source review is not an executed test.
