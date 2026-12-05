# API reference - current source

This inventory is extracted from the controller route attributes and `Program.cs`. It is not an executed API contract test. Vite proxies `/api` to port 5080 locally; the hosted React build and API share an origin.

## Authentication and requests

Identity uses the `EduHub.Auth` HTTP-only cookie. For non-GET/HEAD requests, the React client obtains a token from GET `/api/auth/csrf` and sends `X-CSRF-TOKEN` along with same-origin cookies. The global antiforgery filter exempts the signed Stripe webhook. Controllers and services check roles, ownership and enrollment. Typical status codes: 400 invalid request, 401 unauthenticated, 403 forbidden, 404 missing, 409 database conflict, 429 rate limit, 503 integration unavailable. Not every endpoint returns JSON: videos, PDF certificates and receipts can return files or redirects.

## Route inventory

Route constraints such as `:int` mean integer IDs, not literal URL text.

| Controller | Method | Path |
|---|---|---|
| Program | GET | `/api/health` |
| AdminManagement | GET | `/api/manage/analytics` |
| AdminManagement | GET | `/api/manage/coupons` |
| AdminManagement | POST | `/api/manage/coupons` |
| AdminManagement | GET | `/api/manage/accounts` |
| AdminManagement | PUT | `/api/manage/accounts/{id}` |
| Auth | GET | `/api/auth/csrf` |
| Auth | GET | `/api/auth/me` |
| Auth | POST | `/api/auth/register` |
| Auth | POST | `/api/auth/login` |
| Auth | PUT | `/api/auth/profile` |
| Auth | POST | `/api/auth/logout` |
| Courses | GET | `/api/instructors` |
| Courses | GET | `/api/instructor/students` |
| Courses | GET | `/api/instructor/revenue` |
| Courses | GET | `/api/categories` |
| Courses | GET | `/api/courses` |
| Courses | GET | `/api/courses/{id:int}` |
| Courses | GET | `/api/instructor/courses` |
| Courses | POST | `/api/instructor/courses` |
| Courses | PUT | `/api/instructor/courses/{id:int}` |
| Courses | DELETE | `/api/instructor/courses/{id:int}` |
| Courses | POST | `/api/instructor/courses/{id:int}/status/{status}` |
| Courses | POST | `/api/instructor/courses/{id:int}/sections` |
| Courses | PUT | `/api/instructor/courses/{id:int}/sections/{sid:int}` |
| Courses | DELETE | `/api/instructor/sections/{id:int}` |
| Courses | POST | `/api/instructor/sections/{id:int}/lessons` |
| Courses | PUT | `/api/instructor/sections/{id:int}/lessons/{lid:int}` |
| Courses | DELETE | `/api/instructor/lessons/{id:int}` |
| Courses | GET | `/api/instructor/courses/{id:int}/quiz` |
| Courses | PUT | `/api/instructor/courses/{id:int}/quiz` |
| Courses | POST | `/api/courses/{id:int}/enroll` |
| Courses | GET | `/api/student/courses` |
| Courses | GET | `/api/student/courses/{id:int}/learn` |
| Courses | POST | `/api/student/lessons/{id:int}/complete` |
| Courses | GET | `/api/student/courses/{id:int}/quiz` |
| Courses | POST | `/api/student/courses/{id:int}/quiz` |
| Courses | POST | `/api/student/courses/{id:int}/certificate` |
| Courses | GET | `/api/certificates/{code}` |
| Courses | GET | `/api/certificates/{code}/pdf` |
| Courses | POST | `/api/courses/{id:int}/review` |
| Courses | GET | `/api/admin/stats` |
| Courses | GET | `/api/admin/users` |
| Courses | POST | `/api/admin/courses/{id:int}/status/{status}` |
| Courses | POST | `/api/admin/categories` |
| Curriculum | PUT | `/api/curriculum/courses/{id:int}/sections` |
| Curriculum | PUT | `/api/curriculum/sections/{id:int}/lessons` |
| Media | POST | `/api/media/{id:int}` |
| Media | GET | `/api/media/{id:int}` |
| Media | POST | `/api/media/thumbnail/{id:int}` |
| Media | GET | `/api/media/thumbnail/{id:int}` |
| Passwords | POST | `/api/auth/forgot-password` |
| Passwords | POST | `/api/auth/reset-password` |
| Passwords | POST | `/api/auth/change-password` |
| Passwords | POST | `/api/admin/users/{id}/reset-password` |
| Payments | GET | `/api/payments/status` |
| Payments | POST | `/api/payments/quote` |
| Payments | POST | `/api/payments/checkout/{id:int}` |
| Payments | POST | `/api/payments/checkout` |
| Payments | GET | `/api/payments/history` |
| Payments | POST | `/api/payments/history/{id:int}/cancel` |
| Payments | GET | `/api/payments/history/{id:int}/receipt` |
| Payments | POST | `/api/payments/webhook` |
| Study | GET | `/api/study/notes/{lesson:int}` |
| Study | PUT | `/api/study/notes/{lesson:int}` |
| Study | GET | `/api/study/courses/{course:int}/posts` |
| Study | POST | `/api/study/courses/{course:int}/posts` |
| Study | GET | `/api/study/bookmarks` |
| Study | GET | `/api/study/notifications` |
| Study | POST | `/api/study/notifications/read` |
| Study | POST | `/api/study/reviews/{review:int}/helpful` |

## Access and body examples

- Public: catalog, instructor discovery, categories, published course details, certificate verification/PDF, payment status and authentication entry points. Thumbnail reads check publication or ownership/admin status.
- Student: enroll, learn, complete, quiz, review, quote/checkout/history/receipt/cancel, notes, bookmarks, notifications and helpful votes. Course posts also accept instructors (with different allowed post types).
- Instructor: own courses, sections, lessons, quiz authoring, reorder, upload, student and revenue views. Media GET requires signed-in owner, enrolled student or admin as checked by the service.
- Admin: `/api/admin/*` and `/api/manage/*`; account changes and admin password reset require current admin password. Existing admins are protected from those management actions. Registration creates Students only.
- Forgot/reset are anonymous and rate limited; change password requires authentication. Recovery token validity is 30 minutes.

| Example | JSON body |
|---|---|
| POST `/api/payments/quote` or `/api/payments/checkout` | `{"courseIds":[1,2],"coupon":null}` |
| POST `/api/student/courses/1/quiz` | `{"answers":{"1":0,"2":"example"}}` |
| PUT `/api/study/notes/1` | `{"text":"Study note","bookmarked":true}` |
| POST `/api/study/courses/1/posts` | `{"kind":"Question","parentId":null,"text":"Question text"}` |
| POST `/api/auth/forgot-password` | `{"email":"student@example.com"}` |

Quiz answer keys are not sent in the student question response. Upload requests use multipart field `file`; video limit 100,000,000 bytes (MP4/WebM), thumbnail limit 5,000,000 bytes (JPEG/PNG); hosting limits may be lower. `GET /api/health` is a liveness endpoint, not a database or integration health test.

Sources: `Controllers/*.cs`, `Program.cs`, `Contracts.cs`, `CheckoutService.cs`, `frontend/src/api.js`.
