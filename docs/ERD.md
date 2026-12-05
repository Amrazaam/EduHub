# Database design

```mermaid
erDiagram
 ASP_NET_USERS ||--o{ COURSES : instructs
 CATEGORIES ||--o{ COURSES : contains
 COURSES ||--o{ SECTIONS : has
 SECTIONS ||--o{ LESSONS : contains
 ASP_NET_USERS ||--o{ ENROLLMENTS : enrolls
 COURSES ||--o{ ENROLLMENTS : receives
 ENROLLMENTS ||--o{ LESSON_PROGRESS : tracks
 LESSONS ||--o{ LESSON_PROGRESS : completed
 COURSES ||--o| QUIZZES : offers
 QUIZZES ||--o{ QUESTIONS : contains
 QUIZZES ||--o{ QUIZ_ATTEMPTS : receives
 ASP_NET_USERS ||--o{ QUIZ_ATTEMPTS : attempts
 ENROLLMENTS ||--o| CERTIFICATES : earns
 COURSES ||--o{ REVIEWS : receives
 ASP_NET_USERS ||--o{ REVIEWS : writes
 COURSES ||--o{ PAYMENTS : paid_for
 ASP_NET_USERS ||--o{ PAYMENTS : purchases
 ASP_NET_USERS ||--o{ ASP_NET_USER_ROLES : has
 ASP_NET_ROLES ||--o{ ASP_NET_USER_ROLES : grants
```

| Table | Key fields and constraints |
|---|---|
| AspNetUsers | Id PK; FullName; normalized username unique; PasswordHash |
| AspNetRoles, AspNetUserRoles | Roles and composite user-role membership key |
| Categories | Id PK, unique Name |
| Courses | Id PK; InstructorId FK, CategoryId FK; Price; Status |
| Sections | Id PK; CourseId FK; SortOrder |
| Lessons | Id PK; SectionId FK; VideoUrl/StorageKey; DurationSeconds |
| Enrollments | Id PK; unique StudentId+CourseId |
| LessonProgress | Id PK; unique EnrollmentId+LessonId |
| Quizzes | Id PK; unique CourseId; PassPercent |
| Questions | Id PK; QuizId FK; four options; CorrectOption |
| QuizAttempts | Id PK; QuizId + StudentId FKs; Score, Passed |
| Certificates | Id PK; unique EnrollmentId and VerificationCode |
| Reviews | Id PK; unique CourseId+StudentId |
| Payments | Id PK; unique StripeSessionId, amount, status |

SQL Server uses nvarchar for Unicode strings, decimal(12,2) for Course.Price, datetime2 for timestamps, bit for booleans and bigint for amounts in minor units. Identity IDs use nvarchar(128). Identity owns claims, logins and tokens tables as well. FK delete behavior restricts removal where historical enrollment/progress/payment records exist. Role records are created in the database, not client controlled.
