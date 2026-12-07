// Define the main database entities and their Entity Framework mappings.
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace EduHub.Data;
// Define the application user type.
public class ApplicationUser : IdentityUser
{
    // Display name of the user.
    public string FullName { get; set; } = "";
}
// Define the category type.
public class Category
{
    // Unique record identifier.
    public int Id { get; set; }
    // Name shown to users.
    public string Name { get; set; } = "";
}
// Define the course type.
public class Course
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the instructor who owns this course.
    public string InstructorId { get; set; } = "";
    // Store the instructor value.
    public ApplicationUser Instructor { get; set; } = null!;
    // Store the category id value.
    public int CategoryId { get; set; }
    // Related category record.
    public Category Category { get; set; } = null!;
    // Store the title value.
    public string Title { get; set; } = "";
    // Store the description value.
    public string Description { get; set; } = "";
    // Store the level value.
    public string Level { get; set; } = "Beginner";
    // Course price.
    public decimal Price { get; set; }
    // Current workflow status.
    public string Status { get; set; } = "Draft";
    // URL of the course thumbnail.
    public string ThumbnailUrl { get; set; } = "";
    // Time when this record was created.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    // Store the sections value.
    public List<Section> Sections { get; set; } = new();
}
// Define the section type.
public class Section
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related course.
    public int CourseId { get; set; }
    // Related course record.
    public Course Course { get; set; } = null!;
    // Store the title value.
    public string Title { get; set; } = "";
    // Position used when displaying items.
    public int SortOrder { get; set; }
    // Lessons belonging to this section.
    public List<Lesson> Lessons { get; set; } = new();
}
// Define the lesson type.
public class Lesson
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related section.
    public int SectionId { get; set; }
    // Related section record.
    public Section Section { get; set; } = null!;
    // Store the title value.
    public string Title { get; set; } = "";
    // URL of the lesson video.
    public string VideoUrl { get; set; } = "";
    // Key used to find the uploaded media.
    public string StorageKey { get; set; } = "";
    // Video duration in seconds.
    public int DurationSeconds { get; set; }
    // Position used to order items.
    public int SortOrder { get; set; }
}
// Define the enrollment type.
public class Enrollment
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related student account.
    public string StudentId { get; set; } = "";
    // Store the student value.
    public ApplicationUser Student { get; set; } = null!;
    // ID of the related course.
    public int CourseId { get; set; }
    // Related course record.
    public Course Course { get; set; } = null!;
    // Store the enrolled at value.
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
}
// Define the lesson progress type.
public class LessonProgress
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related enrollment.
    public int EnrollmentId { get; set; }
    // Related enrollment record.
    public Enrollment Enrollment { get; set; } = null!;
    // ID of the related lesson.
    public int LessonId { get; set; }
    // Related lesson record.
    public Lesson Lesson { get; set; } = null!;
    // Time when the lesson was completed.
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}
// Define the quiz type.
public class Quiz
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related course.
    public int CourseId { get; set; }
    // Related course record.
    public Course Course { get; set; } = null!;
    // Minimum percentage required to pass.
    public int PassPercent { get; set; } = 60;
    // Store the questions value.
    public List<Question> Questions { get; set; } = new();
}
// Define the question type.
public class Question
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related quiz.
    public int QuizId { get; set; }
    // Related quiz record.
    public Quiz Quiz { get; set; } = null!;
    // Store the text value.
    public string Text { get; set; } = "";
    // Store the option a value.
    public string OptionA { get; set; } = "";
    // Store the option b value.
    public string OptionB { get; set; } = "";
    // Store the option c value.
    public string OptionC { get; set; } = "";
    // Store the option d value.
    public string OptionD { get; set; } = "";
    // Index of the correct answer option.
    public int CorrectOption { get; set; }
    // Store the kind value.
    public string Kind { get; set; } = "Choice";
    // Expected text answer.
    public string CorrectText { get; set; } = "";
    // Explanation shown with the answer.
    public string Explanation { get; set; } = "";
}
// Define the quiz attempt type.
public class QuizAttempt
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related quiz.
    public int QuizId { get; set; }
    // Related quiz record.
    public Quiz Quiz { get; set; } = null!;
    // ID of the student associated with this record.
    public string StudentId { get; set; } = "";
    // Store the student value.
    public ApplicationUser Student { get; set; } = null!;
    // Store the score value.
    public int Score { get; set; }
    // Whether the attempt met the passing score.
    public bool Passed { get; set; }
    // Time when the quiz was attempted.
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
}
// Define the certificate type.
public class Certificate
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related enrollment.
    public int EnrollmentId { get; set; }
    // Related enrollment record.
    public Enrollment Enrollment { get; set; } = null!;
    // Code used to verify the certificate.
    public string VerificationCode { get; set; } = "";
    // Time when the certificate was issued.
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
}
// Define the review type.
public class Review
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related course.
    public int CourseId { get; set; }
    // Related course record.
    public Course Course { get; set; } = null!;
    // ID of the student associated with this record.
    public string StudentId { get; set; } = "";
    // Store the student value.
    public ApplicationUser Student { get; set; } = null!;
    // Numeric course rating.
    public int Rating { get; set; }
    // Written review text.
    public string Comment { get; set; } = "";
}
// Define the payment type.
public class Payment
{
    // Unique record identifier.
    public int Id { get; set; }
    // ID of the related course.
    public int CourseId { get; set; }
    // Related course record.
    public Course Course { get; set; } = null!;
    // ID of the student associated with this record.
    public string StudentId { get; set; } = "";
    // Store the student value.
    public ApplicationUser Student { get; set; } = null!;
    // Payment amount in the smallest currency unit.
    public long AmountCents { get; set; }
    // Currency code for the payment.
    public string Currency { get; set; } = "egp";
    // Current state of this record.
    public string Status { get; set; } = "Pending";
    // Stripe Checkout session identifier.
    public string StripeSessionId { get; set; } = "";
    // Time when this record was created.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
// Define the app db context type.
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    // Handle base.
    public AppDbContext(DbContextOptions<AppDbContext> options):base(options)
    {
    }
    // Expose category records for database queries.
    public DbSet<Category> Categories => Set<Category>();
    // Expose course records for database queries.
    public DbSet<Course> Courses => Set<Course>();
    // Expose section records for database queries.
    public DbSet<Section> Sections => Set<Section>();
    // Expose lesson records for database queries.
    public DbSet<Lesson> Lessons => Set<Lesson>();
    // Expose enrollment records for database queries.
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    // Expose lesson progress records for database queries.
    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();
    // Expose quiz records for database queries.
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    // Expose question records for database queries.
    public DbSet<Question> Questions => Set<Question>();
    // Expose quiz attempt records for database queries.
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    // Expose certificate records for database queries.
    public DbSet<Certificate> Certificates => Set<Certificate>();
    // Expose review records for database queries.
    public DbSet<Review> Reviews => Set<Review>();
    // Expose payment records for database queries.
    public DbSet<Payment> Payments => Set<Payment>();
    // Configure tables, relationships, indexes and constraints.
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        // Set the maximum length of this database field.
        b.Entity<ApplicationUser>().Property(x => x.Id).HasMaxLength(128);
        // Set the maximum length of this database field.
        b.Entity<IdentityRole>().Property(x => x.Id).HasMaxLength(128);
        // Set the maximum length of this database field.
        b.Entity<IdentityUserLogin<string>>().Property(x => x.LoginProvider).HasMaxLength(128);
        // Set the maximum length of this database field.
        b.Entity<IdentityUserLogin<string>>().Property(x => x.ProviderKey).HasMaxLength(128);
        // Set the maximum length of this database field.
        b.Entity<IdentityUserToken<string>>().Property(x => x.LoginProvider).HasMaxLength(128);
        // Set the maximum length of this database field.
        b.Entity<IdentityUserToken<string>>().Property(x => x.Name).HasMaxLength(128);
        // Map this entity to its SQL Server table.
        b.Entity<Category>().ToTable("Categories");
        // Map this entity to its SQL Server table.
        b.Entity<Course>().ToTable("Courses");
        // Map this entity to its SQL Server table.
        b.Entity<Section>().ToTable("Sections");
        // Map this entity to its SQL Server table.
        b.Entity<Lesson>().ToTable("Lessons");
        // Map this entity to its SQL Server table.
        b.Entity<Enrollment>().ToTable("Enrollments");
        // Map this entity to its SQL Server table.
        b.Entity<LessonProgress>().ToTable("LessonProgress");
        // Map this entity to its SQL Server table.
        b.Entity<Quiz>().ToTable("Quizzes");
        // Map this entity to its SQL Server table.
        b.Entity<Question>().ToTable("Questions");
        // Map this entity to its SQL Server table.
        b.Entity<QuizAttempt>().ToTable("QuizAttempts");
        // Map this entity to its SQL Server table.
        b.Entity<Certificate>().ToTable("Certificates");
        // Map this entity to its SQL Server table.
        b.Entity<Review>().ToTable("Reviews");
        // Map this entity to its SQL Server table.
        b.Entity<Payment>().ToTable("Payments");
        // Set the precision and scale of the numeric field.
        b.Entity<Course>().Property(c => c.Price).HasPrecision(12, 2);
        // Configure an index for this entity. Enforce uniqueness.
        b.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        // Set the maximum length of this database field.
        b.Entity<Category>().Property(c => c.Name).HasMaxLength(100);
        // Configure the relationship and its foreign key.
        b.Entity<Course>().HasOne(c => c.Instructor).WithMany().HasForeignKey(c => c.InstructorId).OnDelete(DeleteBehavior.Restrict);
        // Configure the relationship and its foreign key.
        b.Entity<Course>().HasOne(c => c.Category).WithMany().HasForeignKey(c => c.CategoryId).OnDelete(DeleteBehavior.Restrict);
        // Configure an index for this entity.
        b.Entity<Enrollment>().HasIndex(e => new
        {
            e.StudentId,
            e.CourseId
        }).IsUnique();
        // Configure an index for this entity.
        b.Entity<LessonProgress>().HasIndex(p => new
        {
            p.EnrollmentId,
            p.LessonId
        }).IsUnique();
        // Configure the relationship and its foreign key.
        b.Entity<LessonProgress>().HasOne(p => p.Lesson).WithMany().HasForeignKey(p => p.LessonId).OnDelete(DeleteBehavior.Restrict);
        // Configure an index for this entity. Enforce uniqueness.
        b.Entity<Quiz>().HasIndex(q => q.CourseId).IsUnique();
        // Configure an index for this entity. Enforce uniqueness.
        b.Entity<Certificate>().HasIndex(c => c.EnrollmentId).IsUnique();
        // Set the maximum length of this database field.
        b.Entity<Certificate>().Property(c => c.VerificationCode).HasMaxLength(64);
        // Configure an index for this entity. Enforce uniqueness.
        b.Entity<Certificate>().HasIndex(c => c.VerificationCode).IsUnique();
        // Configure an index for this entity.
        b.Entity<Review>().HasIndex(r => new
        {
            r.CourseId,
            r.StudentId
        }).IsUnique();
        // Set the maximum length of this database field.
        b.Entity<Payment>().Property(p => p.StripeSessionId).HasMaxLength(255);
        // Configure an index for this entity.
        b.Entity<Payment>().HasIndex(p => new
        {
            p.StripeSessionId,
            p.CourseId
        }).IsUnique();
        // Map this entity to its SQL Server table.
        b.Entity<Coupon>().ToTable("Coupons").HasKey(x => x.Code);
        // Set the maximum length of this database field.
        b.Entity<Coupon>().Property(x => x.Code).HasMaxLength(40);
        // Map this entity to its SQL Server table.
        b.Entity<LessonNote>().ToTable("LessonNotes").HasKey(x => new
        {
            x.StudentId,
            x.LessonId
        });
        // Set the maximum length of this database field.
        b.Entity<LessonNote>().Property(x => x.StudentId).HasMaxLength(128);
        // Map this entity to its SQL Server table.
        b.Entity<CoursePost>().ToTable("CoursePosts");
        // Set the maximum length of this database field.
        b.Entity<CoursePost>().Property(x => x.AuthorId).HasMaxLength(128);
        // Configure the relationship and its foreign key.
        b.Entity<CoursePost>().HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        // Map this entity to its SQL Server table.
        b.Entity<ReviewVote>().ToTable("ReviewVotes").HasKey(x => new
        {
            x.ReviewId,
            x.StudentId
        });
        // Set the maximum length of this database field.
        b.Entity<ReviewVote>().Property(x => x.StudentId).HasMaxLength(128);
        // Map this entity to its SQL Server table.
        b.Entity<LearningNotification>().ToTable("LearningNotifications");
        // Set the maximum length of this database field.
        b.Entity<LearningNotification>().Property(x => x.StudentId).HasMaxLength(128);
        // Restrict user deletion and direct course deletion when dependent records exist; avoid SQL Server multiple cascade paths.
        b.Entity<Enrollment>().HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.Restrict);
        // Configure the relationship and its foreign key.
        b.Entity<Enrollment>().HasOne(e => e.Course).WithMany().HasForeignKey(e => e.CourseId).OnDelete(DeleteBehavior.Restrict);
        // Configure the relationship and its foreign key.
        b.Entity<QuizAttempt>().HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.Restrict);
        // Configure the relationship and its foreign key.
        b.Entity<Review>().HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.Restrict);
        // Configure the relationship and its foreign key.
        b.Entity<Review>().HasOne(e => e.Course).WithMany().HasForeignKey(e => e.CourseId).OnDelete(DeleteBehavior.Restrict);
        // Configure the relationship and its foreign key.
        b.Entity<Payment>().HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.Restrict);
        // Configure the relationship and its foreign key.
        b.Entity<Payment>().HasOne(e => e.Course).WithMany().HasForeignKey(e => e.CourseId).OnDelete(DeleteBehavior.Restrict);
    }
}
