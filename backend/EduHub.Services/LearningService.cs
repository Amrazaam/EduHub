// Handle course management, enrollment, progress, quizzes and certificates.
using EduHub.Data;
using Microsoft.EntityFrameworkCore;
namespace EduHub.Services;
// Define the learning service type.
public sealed class LearningService(IUnitOfWork u, IProgressObserver observer)
{
    IQueryable<T> Q<T>() where T:class => u.Repo<T>().Query();
    // Handle get course.
    public async Task<Course> GetCourse(int id) => await Q<Course>().Include(c => c.Instructor).Include(c => c.Category).Include(c => c.Sections).ThenInclude(s => s.Lessons).AsSplitQuery().FirstOrDefaultAsync(c => c.Id == id) ?? throw new AppError("Course not found.", 404);
    // Load the course and check instructor ownership.
    public async Task<Course> Own(int id, string user)
    {
        // Load the requested course from the database.
        var c = await GetCourse(id);
        // Reject the request when this validation fails.
        if (c.InstructorId != user)
            throw new AppError("Not your course.", 403);
        // Return the result to the caller.
        return c;
    }
    // Find the student enrollment or reject access.
    public async Task<Enrollment> Enrolled(int id, string user) => await Q<Enrollment>().FirstOrDefaultAsync(e => e.CourseId == id && e.StudentId == user) ?? throw new AppError("Enroll in this course first.", 403);
    // Handle categories.
    public async Task<object> Categories() => await Q<Category>().OrderBy(c => c.Name).Select(c => new
    {
        c.Id,
        c.Name
    }).ToListAsync();
    // Filter published courses using the supplied search options.
    public async Task<object> Browse(string? search, int? category, string? level)
    {
        // Start with a query for published courses.
        var q = Q<Course>().Where(c => c.Status == "Published");
        // Check this condition before running the next operation.
        if (!string.IsNullOrWhiteSpace(search))
        {
            // Remove extra spaces from the search text.
            var s = search.Trim();
            q = q.Where(c => c.Title.Contains(s) || c.Description.Contains(s));
        }
        // Apply the selected category filter when provided.
        if (category.HasValue)
            q = q.Where(c => c.CategoryId == category);
        // Apply the selected difficulty level filter.
        if (!string.IsNullOrWhiteSpace(level))
            q = q.Where(c => c.Level == level);
        // Return the result to the caller.
        return await Cards(q);
    }
    // Handle instructors.
    public async Task<object> Instructors()
    {
        // Load rows from the asynchronous operation.
        var rows = await Q<Course>().Where(c => c.Status == "Published").Include(c => c.Instructor).ToListAsync();
        // Return the result to the caller.
        return rows.GroupBy(c => new
        {
            c.InstructorId,
            c.Instructor.FullName
        }).Select(g => new
        {
            id = g.Key.InstructorId,
            name = g.Key.FullName,
            courses = g.Count()
        }).ToList();
    }
    // Handle instructor students.
    public async Task<object> InstructorStudents(string user)
    {
        // Load rows from the asynchronous operation.
        var rows = await Q<Enrollment>().Where(e => e.Course.InstructorId == user).Include(e => e.Student).Include(e => e.Course).ToListAsync();
        // Create result for this operation.
        var result = new List<object>();
        // Process each item in the collection.
        foreach (var e in rows)
            result.Add(new
        {
            e.Id,
            student = e.Student.FullName,
            course = e.Course.Title,
            e.EnrolledAt,
            progress = await Progress(e.CourseId, e.StudentId)
        });
        // Return the result to the caller.
        return result;
    }
    // Handle instructor revenue.
    public async Task<object> InstructorRevenue(string user)
    {
        // Return the result to the caller.
        return await Q<Payment>().Where(p => p.Course.InstructorId == user && p.Status == "Paid").OrderByDescending(p => p.CreatedAt).Select(p => new
        {
            p.Id,
            course = p.Course.Title,
            p.AmountCents,
            p.Currency,
            p.Status,
            p.CreatedAt
        }).ToListAsync();
    }
    // Return courses owned by the signed-in instructor.
    public async Task<object> Mine(string user) => await Cards(Q<Course>().Where(c => c.InstructorId == user));
    // Build course cards with lesson counts and ratings.
    async Task<object> Cards(IQueryable<Course> q)
    {
        // Load courses from the asynchronous operation.
        var courses = await q.Include(c => c.Category).Include(c => c.Instructor).OrderByDescending(c => c.Id).ToListAsync();
        // Prepare the ids value.
        var ids = courses.Select(c => c.Id).ToList();
        // Load lessons from the asynchronous operation.
        var lessons = await Q<Lesson>().Where(l => ids.Contains(l.Section.CourseId)).Select(l => l.Section.CourseId).ToListAsync();
        // Load rev from the asynchronous operation.
        var rev = await Q<Review>().Where(r => ids.Contains(r.CourseId)).ToListAsync();
        // Return the result to the caller.
        return courses.Select(c => new
        {
            c.Id,
            c.Title,
            c.Description,
            c.Price,
            c.Level,
            c.ThumbnailUrl,
            c.Status,
            category = c.Category.Name,
            c.CategoryId,
            instructor = c.Instructor.FullName,
            lessonCount = lessons.Count(i => i == c.Id),
            rating = rev.Where(r => r.CourseId == c.Id).Select(r => (double)r.Rating).DefaultIfEmpty(0).Average()
        }).ToList();
    }
    // Return course details according to the caller's access.
    public async Task<object> Details(int id, string? user, bool admin)
    {
        // Load the requested course from the database.
        var c = await GetCourse(id);
        // Prepare the owner value.
        bool owner = c.InstructorId == user;
        // Load enrolled from the asynchronous operation.
        bool enrolled = user != null && await Q<Enrollment>().AnyAsync(e => e.CourseId == id && e.StudentId == user);
        // Reject the request when this validation fails.
        if (c.Status != "Published" && !owner && !admin && !enrolled)
            throw new AppError("Course not found.", 404);
        // Prepare the votes value.
        var votes = Q<ReviewVote>();
        // Load reviews from the asynchronous operation.
        var reviews = await Q<Review>().Where(r => r.CourseId == id).Include(r => r.Student).Select(r => new
        {
            r.Id,
            r.Rating,
            r.Comment,
            student = r.Student.FullName,
            helpful = votes.Count(v => v.ReviewId == r.Id)
        }).ToListAsync();
        // Return the result to the caller.
        return new
        {
            c.Id,
            c.Title,
            c.Description,
            c.Level,
            c.Price,
            c.Status,
            c.ThumbnailUrl,
            c.CategoryId,
            category = c.Category.Name,
            instructor = c.Instructor.FullName,
            owner,
            enrolled,
            sections = c.Sections.OrderBy(s => s.SortOrder).Select(s => new
            {
                s.Id,
                s.Title,
                s.SortOrder,
                lessons = s.Lessons.OrderBy(l => l.SortOrder).Select(l => new
                {
                    l.Id,
                    l.Title,
                    l.SortOrder,
                    l.DurationSeconds,
                    videoUrl = owner?l.VideoUrl:null,
                    hasUpload = owner && !string.IsNullOrEmpty(l.StorageKey)
                })
            }),
            reviews
        };
    }
    // Create or update an editable course.
    public async Task<int> SaveCourse(string user, CourseInput x, int? id = null)
    {
        // Reject the request when this validation fails.
        if (!await Q<Category>().AnyAsync(c => c.Id == x.CategoryId))
            throw new AppError("Select a category.");
        // Load c from the asynchronous operation.
        var c = id.HasValue?await Own(id.Value, user):new Course
        {
            InstructorId = user
        };
        // Reject the request when this validation fails.
        if (c.Status == "Published" || c.Status == "Pending")
            throw new AppError("Unpublish or return the course to draft before editing.");
        // Set title.
        c.Title = x.Title.Trim();
        // Set description.
        c.Description = x.Description.Trim();
        // Set category id.
        c.CategoryId = x.CategoryId;
        // Set level.
        c.Level = x.Level;
        // Set price.
        c.Price = x.Price;
        // Set thumbnail url.
        c.ThumbnailUrl = x.ThumbnailUrl == c.ThumbnailUrl?c.ThumbnailUrl:Rules.HttpsUrl(x.ThumbnailUrl);
        // Check this condition before running the next operation.
        if (!id.HasValue)
            u.Repo<Course>().Add(c);
        // Persist the pending database changes.
        await u.SaveAsync();
        // Return the result to the caller.
        return c.Id;
    }
    // Validate and change the course publication status.
    public async Task SetStatus(int id, string user, bool admin, string status)
    {
        // Load the requested course from the database.
        var c = admin?await GetCourse(id):await Own(id, user);
        // Reject the request when this validation fails.
        if (admin?status is not ("Published" or "Draft"):status is not ("Pending" or "Draft"))
            throw new AppError("Invalid status.");
        // Reject the request when this validation fails.
        if ((status is "Published" or "Pending") && !c.Sections.SelectMany(s => s.Lessons).Any())
            throw new AppError("Add at least one lesson.");
        // Reject the request when this validation fails.
        if (status == "Published" && c.Sections.SelectMany(s => s.Lessons).Any(l => string.IsNullOrEmpty(l.VideoUrl) && string.IsNullOrEmpty(l.StorageKey)))
            throw new AppError("Every lesson needs a video.");
        // Set status.
        c.Status = status;
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Handle delete course.
    public async Task DeleteCourse(int id, string user)
    {
        // Load c from the asynchronous operation.
        var c = await Own(id, user);
        // Reject the request when this validation fails.
        if (c.Status != "Draft" || await Q<Enrollment>().AnyAsync(e => e.CourseId == id) || await Q<Payment>().AnyAsync(p => p.CourseId == id))
            throw new AppError("Only unused draft courses can be deleted.");
        u.Repo<Course>().Remove(c);
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Handle save section.
    public async Task<int> SaveSection(int courseId, string user, SectionInput x, int? sectionId = null)
    {
        // Load c from the asynchronous operation.
        var c = await Own(courseId, user);
        Editable(c);
        // Create s for this operation.
        var s = sectionId.HasValue?c.Sections.FirstOrDefault(s => s.Id == sectionId) ?? throw new AppError("Section not found.", 404):new Section
        {
            CourseId = courseId
        };
        // Set title.
        s.Title = x.Title.Trim();
        // Set sort order.
        s.SortOrder = x.SortOrder;
        // Check this condition before running the next operation.
        if (!sectionId.HasValue)
            u.Repo<Section>().Add(s);
        // Persist the pending database changes.
        await u.SaveAsync();
        // Return the result to the caller.
        return s.Id;
    }
    // Handle delete section.
    public async Task DeleteSection(int id, string user)
    {
        // Load s from the asynchronous operation.
        var s = await Q<Section>().Include(s => s.Course).Include(s => s.Lessons).SingleOrDefaultAsync(s => s.Id == id) ?? throw new AppError("Section not found.", 404);
        // Reject the request when this validation fails.
        if (s.Course.InstructorId != user)
            throw new AppError("Forbidden", 403);
        Editable(s.Course);
        // Prepare the ids value.
        var ids = s.Lessons.Select(l => l.Id).ToList();
        // Reject the request when this validation fails.
        if (await Q<LessonProgress>().AnyAsync(p => ids.Contains(p.LessonId)))
            throw new AppError("Section contains completed lessons.");
        u.Repo<Section>().Remove(s);
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Handle editable.
    static void Editable(Course c)
    {
        // Reject the request when this validation fails.
        if (c.Status != "Draft")
            throw new AppError("Return course to draft before editing.");
    }
    // Handle save lesson.
    public async Task<int> SaveLesson(int sectionId, string user, LessonInput x, int? lessonId = null)
    {
        // Load s from the asynchronous operation.
        var s = await Q<Section>().Include(s => s.Course).Include(s => s.Lessons).SingleOrDefaultAsync(s => s.Id == sectionId) ?? throw new AppError("Section not found.", 404);
        // Reject the request when this validation fails.
        if (s.Course.InstructorId != user)
            throw new AppError("Forbidden", 403);
        Editable(s.Course);
        // Create l for this operation.
        var l = lessonId.HasValue?s.Lessons.FirstOrDefault(l => l.Id == lessonId) ?? throw new AppError("Lesson not found.", 404):new Lesson
        {
            SectionId = sectionId
        };
        // Set title.
        l.Title = x.Title.Trim();
        // Set video url.
        l.VideoUrl = Rules.HttpsUrl(x.VideoUrl);
        // Set duration seconds.
        l.DurationSeconds = x.DurationSeconds;
        // Set sort order.
        l.SortOrder = x.SortOrder;
        // Check this condition before running the next operation.
        if (!lessonId.HasValue)
            u.Repo<Lesson>().Add(l);
        // Persist the pending database changes.
        await u.SaveAsync();
        // Return the result to the caller.
        return l.Id;
    }
    // Handle get lesson.
    public async Task<Lesson> GetLesson(int id) => await Q<Lesson>().Include(l => l.Section).ThenInclude(s => s.Course).SingleOrDefaultAsync(l => l.Id == id) ?? throw new AppError("Lesson not found.", 404);
    // Handle own lesson.
    public async Task<Lesson> OwnLesson(int id, string user)
    {
        // Load l from the asynchronous operation.
        var l = await GetLesson(id);
        // Reject the request when this validation fails.
        if (l.Section.Course.InstructorId != user)
            throw new AppError("Forbidden", 403);
        Editable(l.Section.Course);
        // Return the result to the caller.
        return l;
    }
    // Handle set thumbnail.
    public async Task SetThumbnail(int id, string user, string key)
    {
        // Load course from the asynchronous operation.
        var course = await Own(id, user);
        Editable(course);
        // Set thumbnail url.
        course.ThumbnailUrl = $"/api/media/thumbnail/{id}?key={key}";
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Handle set storage.
    public async Task SetStorage(int id, string user, string key)
    {
        // Load l from the asynchronous operation.
        var l = await OwnLesson(id, user);
        // Set storage key.
        l.StorageKey = key;
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Handle delete lesson.
    public async Task DeleteLesson(int id, string user)
    {
        // Load l from the asynchronous operation.
        var l = await OwnLesson(id, user);
        // Reject the request when this validation fails.
        if (await Q<LessonProgress>().AnyAsync(p => p.LessonId == id))
            throw new AppError("Lesson has progress records.");
        u.Repo<Lesson>().Remove(l);
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Allow direct enrollment only for a published free course.
    public async Task EnrollFree(int id, string user)
    {
        // Load the requested course from the database.
        var c = await GetCourse(id);
        // Reject the request when this validation fails.
        if (c.Status != "Published" || c.Price != 0)
            throw new AppError("Only published free courses can be enrolled directly.");
        // Wait for this operation to complete.
        await GrantEnrollment(id, user);
    }
    // Create an enrollment only if one does not already exist.
    public async Task GrantEnrollment(int id, string user)
    {
        // Check the database or service result before continuing.
        if (!await Q<Enrollment>().AnyAsync(e => e.StudentId == user && e.CourseId == id))
        {
            u.Repo<Enrollment>().Add(new Enrollment
            {
                StudentId = user,
                CourseId = id
            });
            // Persist the pending database changes.
            await u.SaveAsync();
        }
    }
    // Handle my learning.
    public async Task<object> MyLearning(string user)
    {
        // Load rows from the asynchronous operation.
        var rows = await Q<Enrollment>().Where(e => e.StudentId == user).Include(e => e.Course).ThenInclude(c => c.Instructor).ToListAsync();
        // Create data for this operation.
        var data = new List<object>();
        // Process each item in the collection.
        foreach (var e in rows)
        {
            // Load p from the asynchronous operation.
            var p = await Progress(e.CourseId, user);
            data.Add(new
            {
                e.CourseId,
                e.Course.Title,
                e.Course.ThumbnailUrl,
                instructor = e.Course.Instructor.FullName,
                progress = p
            });
        }
        // Return the result to the caller.
        return data;
    }
    // Calculate the percentage of completed lessons.
    public async Task<int> Progress(int id, string user)
    {
        // Load e from the asynchronous operation.
        var e = await Enrolled(id, user);
        // Load total from the asynchronous operation.
        int total = await Q<Lesson>().CountAsync(l => l.Section.CourseId == id);
        // Load completed from the asynchronous operation.
        int completed = await Q<LessonProgress>().CountAsync(p => p.EnrollmentId == e.Id && p.Lesson.Section.CourseId == id);
        // Return the result to the caller.
        return Rules.Percent(completed, total);
    }
    // Handle learn.
    public async Task<object> Learn(int id, string user)
    {
        // Load e from the asynchronous operation.
        var e = await Enrolled(id, user);
        // Load the requested course from the database.
        var c = await GetCourse(id);
        // Load done from the asynchronous operation.
        var done = await Q<LessonProgress>().Where(p => p.EnrollmentId == e.Id).Select(p => p.LessonId).ToListAsync();
        // Load has quiz from the asynchronous operation.
        bool hasQuiz = await Q<Quiz>().AnyAsync(q => q.CourseId == id);
        // Load passed from the asynchronous operation.
        bool passed = await Q<QuizAttempt>().AnyAsync(a => a.StudentId == user && a.Quiz.CourseId == id && a.Passed);
        // Load cert from the asynchronous operation.
        var cert = await Q<Certificate>().FirstOrDefaultAsync(c => c.EnrollmentId == e.Id);
        // Return the result to the caller.
        return new
        {
            c.Id,
            c.Title,
            progress = await Progress(id, user),
            hasQuiz,
            passed,
            certificateCode = cert?.VerificationCode,
            sections = c.Sections.OrderBy(s => s.SortOrder).Select(s => new
            {
                s.Id,
                s.Title,
                lessons = s.Lessons.OrderBy(l => l.SortOrder).Select(l => new
                {
                    l.Id,
                    l.Title,
                    l.DurationSeconds,
                    completed = done.Contains(l.Id),
                    videoUrl = !string.IsNullOrEmpty(l.StorageKey)?$"/api/media/{l.Id}":l.VideoUrl,
                    videoType = (!string.IsNullOrEmpty(l.StorageKey)?l.StorageKey:l.VideoUrl).Split('?')[0].EndsWith(".webm", StringComparison.OrdinalIgnoreCase)?"video/webm":"video/mp4"
                })
            })
        };
    }
    // Record lesson completion and update learning progress.
    public async Task Complete(int lessonId, string user)
    {
        // Load l from the asynchronous operation.
        var l = await GetLesson(lessonId);
        // Load e from the asynchronous operation.
        var e = await Enrolled(l.Section.CourseId, user);
        // Check the database or service result before continuing.
        if (!await Q<LessonProgress>().AnyAsync(p => p.EnrollmentId == e.Id && p.LessonId == lessonId))
        {
            u.Repo<LessonProgress>().Add(new LessonProgress
            {
                EnrollmentId = e.Id,
                LessonId = lessonId
            });
            observer.Completed(user, l.Title);
            // Persist the pending database changes.
            await u.SaveAsync();
        }
    }
    // Handle media access.
    public async Task<bool> MediaAccess(Lesson l, string user, bool admin) => admin || l.Section.Course.InstructorId == user || await Q<Enrollment>().AnyAsync(e => e.CourseId == l.Section.CourseId && e.StudentId == user);
    // Handle instructor quiz.
    public async Task<object> InstructorQuiz(int id, string user)
    {
        // Wait for this operation to complete.
        await Own(id, user);
        // Load q from the asynchronous operation.
        var q = await Q<Quiz>().Include(q => q.Questions).FirstOrDefaultAsync(q => q.CourseId == id);
        // Return the result to the caller.
        return q == null?new
        {
            passPercent = 60,
            questions = Array.Empty<object>()
        }
        :new
        {
            q.PassPercent,
            questions = q.Questions.Select(x => new
            {
                x.Text,
                x.OptionA,
                x.OptionB,
                x.OptionC,
                x.OptionD,
                x.CorrectOption,
                x.Kind,
                x.CorrectText,
                x.Explanation
            }).Cast<object>().ToArray()
        };
    }
    // Handle save quiz.
    public async Task SaveQuiz(int id, string user, QuizInput input)
    {
        // Load c from the asynchronous operation.
        var c = await Own(id, user);
        Editable(c);
        // Load q from the asynchronous operation.
        var q = await Q<Quiz>().Include(q => q.Questions).FirstOrDefaultAsync(q => q.CourseId == id);
        // Reject the request when this validation fails.
        if (q != null && await Q<QuizAttempt>().AnyAsync(a => a.QuizId == q.Id))
            throw new AppError("Quiz has attempts and cannot be replaced.");
        // Check this condition before running the next operation.
        if (q == null)
        {
            q = new Quiz
            {
                CourseId = id
            };
            u.Repo<Quiz>().Add(q);
        }
        else foreach (var x in q.Questions.ToList())u.Repo<Question>().Remove(x);
        // Set pass percent.
        q.PassPercent = input.PassPercent;
        // Set questions.
        q.Questions = input.Questions.Select(QuizGrading.CreateQuestion).ToList();
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Handle take quiz.
    public async Task<object> TakeQuiz(int id, string user)
    {
        // Wait for this operation to complete.
        await Enrolled(id, user);
        // Load q from the asynchronous operation.
        var q = await Q<Quiz>().Include(q => q.Questions).FirstOrDefaultAsync(q => q.CourseId == id) ?? throw new AppError("Quiz not found.", 404);
        // Return the result to the caller.
        return new
        {
            q.Id,
            q.PassPercent,
            questions = q.Questions.OrderBy(x => x.Id).Select(x => new
            {
                x.Id,
                x.Text,
                x.Kind,
                options = x.Kind == "Text"?Array.Empty<string>():x.Kind == "Boolean"?new[]
                {
                    x.OptionA,
                    x.OptionB
                }
                :new[]
                {
                    x.OptionA,
                    x.OptionB,
                    x.OptionC,
                    x.OptionD
                }
            })
        };
    }
    // Handle submit quiz.
    public async Task<object> SubmitQuiz(int id, string user, QuizSubmission input)
    {
        // Wait for this operation to complete.
        await Enrolled(id, user);
        // Load q from the asynchronous operation.
        var q = await Q<Quiz>().Include(q => q.Questions).FirstOrDefaultAsync(q => q.CourseId == id) ?? throw new AppError("Quiz not found.", 404);
        // Reject the request when this validation fails.
        if (q.Questions.Count == 0 || q.Questions.Any(x => !input.Answers.TryGetValue(x.Id, out var a) || !QuizGrading.Valid(x, a)))
            throw new AppError("Answer every question.");
        // Prepare the score value.
        int score = Rules.Percent(q.Questions.Count(x => QuizGrading.Correct(x, input.Answers[x.Id])), q.Questions.Count);
        // Create attempt for this operation.
        var attempt = new QuizAttempt
        {
            QuizId = q.Id,
            StudentId = user,
            Score = score,
            Passed = score >= q.PassPercent
        };
        u.Repo<QuizAttempt>().Add(attempt);
        // Persist the pending database changes.
        await u.SaveAsync();
        // Return the result to the caller.
        return new
        {
            score,
            attempt.Passed,
            q.PassPercent,
            feedback = q.Questions.Select(x => new
            {
                x.Id,
                correct = QuizGrading.Correct(x, input.Answers[x.Id]),
                x.Explanation
            })
        };
    }
    // Issue a certificate after checking completion requirements.
    public async Task<string> IssueCertificate(int id, string user)
    {
        // Load e from the asynchronous operation.
        var e = await Enrolled(id, user);
        // Reject the request when this validation fails.
        if (await Progress(id, user) != 100)
            throw new AppError("Complete all lessons first.");
        // Load quiz from the asynchronous operation.
        var quiz = await Q<Quiz>().FirstOrDefaultAsync(q => q.CourseId == id);
        // Reject the request when this validation fails.
        if (quiz != null && !await Q<QuizAttempt>().AnyAsync(a => a.QuizId == quiz.Id && a.StudentId == user && a.Passed))
            throw new AppError("Pass the quiz first.");
        // Load cert from the asynchronous operation.
        var cert = await Q<Certificate>().FirstOrDefaultAsync(c => c.EnrollmentId == e.Id);
        // Check this condition before running the next operation.
        if (cert == null)
        {
            cert = new Certificate
            {
                EnrollmentId = e.Id,
                VerificationCode = Guid.NewGuid().ToString("N")
            };
            u.Repo<Certificate>().Add(cert);
            // Persist the pending database changes.
            await u.SaveAsync();
        }
        // Return the result to the caller.
        return cert.VerificationCode;
    }
    // Handle certificate.
    public async Task<Certificate> Certificate(string code) => await Q<Certificate>().Include(c => c.Enrollment).ThenInclude(e => e.Student).Include(c => c.Enrollment).ThenInclude(e => e.Course).FirstOrDefaultAsync(c => c.VerificationCode == code) ?? throw new AppError("Certificate not found.", 404);
    // Handle review.
    public async Task Review(int id, string user, ReviewInput input)
    {
        // Wait for this operation to complete.
        await Enrolled(id, user);
        // Load r from the asynchronous operation.
        var r = await Q<Review>().FirstOrDefaultAsync(r => r.CourseId == id && r.StudentId == user);
        // Check this condition before running the next operation.
        if (r == null)
        {
            r = new Review
            {
                CourseId = id,
                StudentId = user
            };
            u.Repo<Review>().Add(r);
        }
        // Set rating.
        r.Rating = input.Rating;
        // Set comment.
        r.Comment = input.Comment.Trim();
        // Persist the pending database changes.
        await u.SaveAsync();
    }
    // Handle admin stats.
    public async Task<object> AdminStats() => new
    {
        users = await Q<ApplicationUser>().CountAsync(),
        courses = await Q<Course>().CountAsync(),
        published = await Q<Course>().CountAsync(c => c.Status == "Published"),
        enrollments = await Q<Enrollment>().CountAsync(),
        certificates = await Q<Certificate>().CountAsync(),
        payments = await Q<Payment>().Where(p => p.Status == "Paid").Select(p => p.StripeSessionId).Distinct().CountAsync(),
        courseList = await Cards(Q<Course>())
    };
    // Handle users.
    public async Task<object> Users() => await Q<ApplicationUser>().Select(x => new
    {
        x.Id,
        x.FullName,
        x.Email
    }).ToListAsync();
    // Handle add category.
    public async Task AddCategory(string name)
    {
        // Reject the request when this validation fails.
        if (await Q<Category>().AnyAsync(c => c.Name == name))
            throw new AppError("Category exists.");
        u.Repo<Category>().Add(new Category
        {
            Name = name.Trim()
        });
        // Persist the pending database changes.
        await u.SaveAsync();
    }
}
