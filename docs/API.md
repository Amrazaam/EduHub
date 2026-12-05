# MVC controller routes

All routes prefix `/api`. POST/PUT/DELETE require antiforgery header `X-CSRF-TOKEN` fetched at `GET /auth/csrf`, with same-origin auth and CSRF cookies. Stripe webhook is exempt but checks signature. Roles enforced on server.

| Group | Routes |
|---|---|
| Auth | GET /auth/me, /auth/csrf; POST /auth/register, /auth/login, /auth/logout; PUT /auth/profile |
| Public | GET /instructors, /categories, /courses?search=&category=&level=, /courses/{id}, /certificates/{code}, /certificates/{code}/pdf |
| Instructor | GET /instructor/students, /instructor/revenue; GET/POST /instructor/courses; PUT/DELETE /instructor/courses/{id}; POST /instructor/courses/{id}/status/{status} |
| Curriculum | POST /instructor/courses/{id}/sections; PUT /instructor/courses/{id}/sections/{sid}; DELETE /instructor/sections/{sid}; POST /instructor/sections/{sid}/lessons; PUT /instructor/sections/{sid}/lessons/{lid}; DELETE /instructor/lessons/{lid} |
| Instructor quiz | GET/PUT /instructor/courses/{id}/quiz |
| Media | POST /media/{lessonId} multipart field `file`; GET /media/{lessonId} requires owner/admin/enrollment |
| Student | POST /courses/{id}/enroll, /courses/{id}/review; GET /student/courses, /student/courses/{id}/learn; POST /student/lessons/{id}/complete; GET/POST /student/courses/{id}/quiz; POST /student/courses/{id}/certificate |
| Admin | GET /admin/stats, /admin/users; POST /admin/categories, /admin/courses/{id}/status/{status} |
| Payments | POST /payments/checkout/{id}; GET /payments/history; POST /payments/webhook |

### Example request body
`POST /instructor/courses`: `{ "title":"C# 101", "description":"Introduction to C# programming.", "categoryId":1, "level":"Beginner", "price":0, "thumbnailUrl":"" }`
`POST /student/courses/1/quiz`: `{ "answers": { "1": 0, "2": 1 } }` (question IDs from GET quiz, answer indexes 0–3).
