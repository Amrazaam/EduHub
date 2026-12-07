# Database design - current EF model

The current model contains 24 application and Identity tables (19 baseline tables plus five feature tables). This is a source-derived logical inventory, not a live database inspection. See `backend/EduHub.Data/Entities.cs`, `FeatureEntities.cs`, `EduHub_SQLServer.sql`, and `Upgrade-Features.sql`.

```mermaid
erDiagram
 AspNetUsers ||--o{ Courses : instructs
 Categories ||--o{ Courses : contains
 Courses ||--o{ Sections : has
 Sections ||--o{ Lessons : contains
 AspNetUsers ||--o{ Enrollments : enrolls
 Courses ||--o{ Enrollments : receives
 Enrollments ||--o{ LessonProgress : tracks
 Lessons ||--o{ LessonProgress : completed
 Courses ||--o| Quizzes : offers
 Quizzes ||--o{ Questions : contains
 Quizzes ||--o{ QuizAttempts : receives
 AspNetUsers ||--o{ QuizAttempts : attempts
 Enrollments ||--o| Certificates : earns
 Courses ||--o{ Reviews : receives
 AspNetUsers ||--o{ Reviews : writes
 Courses ||--o{ Payments : paid_for
 AspNetUsers ||--o{ Payments : purchases
 AspNetUsers ||--o{ AspNetUserRoles : has
 AspNetRoles ||--o{ AspNetUserRoles : grants
 AspNetUsers ||--o{ CoursePosts : authors
```

The following table includes logical reference columns. Not every reference is a database-enforced FK; the feature tables use service-level checks for several relationships.

| Table | Key / purpose |
|---|---|
| AspNetUsers | Identity user ID; name, normalized login/email, password hash |
| AspNetRoles | Role ID; Student, Instructor, Admin |
| AspNetUserRoles | Composite user-role membership |
| AspNetUserClaims, AspNetRoleClaims | Identity claims |
| AspNetUserLogins, AspNetUserTokens | Identity login/token data |
| Categories | Id; unique Name |
| Courses | Id; InstructorId, CategoryId; price, status |
| Sections | Id; CourseId, SortOrder |
| Lessons | Id; SectionId, StorageKey/VideoUrl, duration |
| Enrollments | Id; unique StudentId + CourseId |
| LessonProgress | Id; unique EnrollmentId + LessonId |
| Quizzes | Id; unique CourseId; pass percentage |
| Questions | Id; QuizId; Kind, choices, CorrectOption, CorrectText, Explanation |
| QuizAttempts | Id; QuizId, StudentId, score and passed flag |
| Certificates | Id; unique EnrollmentId and VerificationCode |
| Reviews | Id; unique CourseId + StudentId |
| Payments | Id; unique StripeSessionId + CourseId; amount in minor units, status |
| Coupons | Code (PK); Percent, Active |
| LessonNotes | Composite StudentId + LessonId; Text, Bookmarked |
| CoursePosts | Id; CourseId, AuthorId (FK), Kind, ParentId, Text, CreatedAt |
| ReviewVotes | Composite ReviewId + StudentId |
| LearningNotifications | Id; StudentId, Text, Read, CreatedAt |

## Schema management

`EduHub_SQLServer.sql` is a baseline script. `Upgrade-Features.sql` adds question fields and five tables, replaces single-session uniqueness with composite session/course uniqueness, and uses a transaction. It is guarded to run on the existing database named EduHub. Back up and review before running. It is not a general migration system. `Seed.Initialize` uses EF EnsureCreated (new databases only) and ensures roles; it does not upgrade a pre-existing schema. The `--write-sql` option exports the current EF create script without connecting to the database. The hosted database must be backed up independently; the local backup is not current hosted data.

Amounts are stored as integer minor units; course prices use decimal(12,2). SQL Server uses Unicode strings and UTC timestamps in application logic. Key uniqueness and restricted deletion preserve selected historical relationships; feature-table logical references should not be described as fully enforced FK constraints.


See [ERD.pdf](ERD.pdf) for the diagram. Start a new empty database using EF EnsureCreated, or run the baseline then the additive SQL script in SSMS; do not combine both approaches on an existing database. The scripts are not a live database backup. To export the current EF schema without connecting, run `dotnet run --project backend/EduHub.Web -- --write-sql` from the repository root.
