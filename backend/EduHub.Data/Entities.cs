using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace EduHub.Data;
public class ApplicationUser : IdentityUser { public string FullName {get;set;} = ""; }
public class Category { public int Id {get;set;} public string Name {get;set;} = ""; }
public class Course { public int Id {get;set;} public string InstructorId {get;set;}=""; public ApplicationUser Instructor {get;set;}=null!; public int CategoryId {get;set;} public Category Category {get;set;}=null!; public string Title {get;set;}=""; public string Description {get;set;}=""; public string Level {get;set;}="Beginner"; public decimal Price {get;set;} public string Status {get;set;}="Draft"; public string ThumbnailUrl {get;set;}=""; public DateTime CreatedAt {get;set;}=DateTime.UtcNow; public List<Section> Sections {get;set;}=new(); }
public class Section { public int Id {get;set;} public int CourseId {get;set;} public Course Course {get;set;}=null!; public string Title {get;set;}=""; public int SortOrder {get;set;} public List<Lesson> Lessons {get;set;}=new(); }
public class Lesson { public int Id {get;set;} public int SectionId {get;set;} public Section Section {get;set;}=null!; public string Title {get;set;}=""; public string VideoUrl {get;set;}=""; public string StorageKey {get;set;}=""; public int DurationSeconds {get;set;} public int SortOrder {get;set;} }
public class Enrollment { public int Id {get;set;} public string StudentId {get;set;}=""; public ApplicationUser Student {get;set;}=null!; public int CourseId {get;set;} public Course Course {get;set;}=null!; public DateTime EnrolledAt {get;set;}=DateTime.UtcNow; }
public class LessonProgress { public int Id {get;set;} public int EnrollmentId {get;set;} public Enrollment Enrollment {get;set;}=null!; public int LessonId {get;set;} public Lesson Lesson {get;set;}=null!; public DateTime CompletedAt {get;set;}=DateTime.UtcNow; }
public class Quiz { public int Id {get;set;} public int CourseId {get;set;} public Course Course {get;set;}=null!; public int PassPercent {get;set;}=60; public List<Question> Questions {get;set;}=new(); }
public class Question { public int Id {get;set;} public int QuizId {get;set;} public Quiz Quiz {get;set;}=null!; public string Text {get;set;}=""; public string OptionA {get;set;}=""; public string OptionB {get;set;}=""; public string OptionC {get;set;}=""; public string OptionD {get;set;}=""; public int CorrectOption {get;set;} public string Kind {get;set;}="Choice"; public string CorrectText {get;set;}=""; public string Explanation {get;set;}=""; }
public class QuizAttempt { public int Id {get;set;} public int QuizId {get;set;} public Quiz Quiz {get;set;}=null!; public string StudentId {get;set;}=""; public ApplicationUser Student {get;set;}=null!; public int Score {get;set;} public bool Passed {get;set;} public DateTime AttemptedAt {get;set;}=DateTime.UtcNow; }
public class Certificate { public int Id {get;set;} public int EnrollmentId {get;set;} public Enrollment Enrollment {get;set;}=null!; public string VerificationCode {get;set;}=""; public DateTime IssuedAt {get;set;}=DateTime.UtcNow; }
public class Review { public int Id {get;set;} public int CourseId {get;set;} public Course Course {get;set;}=null!; public string StudentId {get;set;}=""; public ApplicationUser Student {get;set;}=null!; public int Rating {get;set;} public string Comment {get;set;}=""; }
public class Payment { public int Id {get;set;} public int CourseId {get;set;} public Course Course {get;set;}=null!; public string StudentId {get;set;}=""; public ApplicationUser Student {get;set;}=null!; public long AmountCents {get;set;} public string Currency {get;set;}="egp"; public string Status {get;set;}="Pending"; public string StripeSessionId {get;set;}=""; public DateTime CreatedAt {get;set;}=DateTime.UtcNow; }
public class AppDbContext : IdentityDbContext<ApplicationUser> {
 public AppDbContext(DbContextOptions<AppDbContext> options):base(options){} 
 public DbSet<Category> Categories => Set<Category>(); public DbSet<Course> Courses => Set<Course>(); public DbSet<Section> Sections => Set<Section>(); public DbSet<Lesson> Lessons => Set<Lesson>(); public DbSet<Enrollment> Enrollments => Set<Enrollment>(); public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>(); public DbSet<Quiz> Quizzes => Set<Quiz>(); public DbSet<Question> Questions => Set<Question>(); public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>(); public DbSet<Certificate> Certificates => Set<Certificate>(); public DbSet<Review> Reviews => Set<Review>(); public DbSet<Payment> Payments => Set<Payment>();
 protected override void OnModelCreating(ModelBuilder b){ base.OnModelCreating(b);
  b.Entity<ApplicationUser>().Property(x=>x.Id).HasMaxLength(128);
  b.Entity<IdentityRole>().Property(x=>x.Id).HasMaxLength(128);
  b.Entity<IdentityUserLogin<string>>().Property(x=>x.LoginProvider).HasMaxLength(128);
  b.Entity<IdentityUserLogin<string>>().Property(x=>x.ProviderKey).HasMaxLength(128);
  b.Entity<IdentityUserToken<string>>().Property(x=>x.LoginProvider).HasMaxLength(128);
  b.Entity<IdentityUserToken<string>>().Property(x=>x.Name).HasMaxLength(128);
  b.Entity<Category>().ToTable("Categories"); b.Entity<Course>().ToTable("Courses"); b.Entity<Section>().ToTable("Sections"); b.Entity<Lesson>().ToTable("Lessons"); b.Entity<Enrollment>().ToTable("Enrollments"); b.Entity<LessonProgress>().ToTable("LessonProgress"); b.Entity<Quiz>().ToTable("Quizzes"); b.Entity<Question>().ToTable("Questions"); b.Entity<QuizAttempt>().ToTable("QuizAttempts"); b.Entity<Certificate>().ToTable("Certificates"); b.Entity<Review>().ToTable("Reviews"); b.Entity<Payment>().ToTable("Payments"); 
  b.Entity<Course>().Property(c=>c.Price).HasPrecision(12,2);
  b.Entity<Category>().HasIndex(c=>c.Name).IsUnique(); b.Entity<Category>().Property(c=>c.Name).HasMaxLength(100);
  b.Entity<Course>().HasOne(c=>c.Instructor).WithMany().HasForeignKey(c=>c.InstructorId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Course>().HasOne(c=>c.Category).WithMany().HasForeignKey(c=>c.CategoryId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Enrollment>().HasIndex(e=>new{e.StudentId,e.CourseId}).IsUnique();
  b.Entity<LessonProgress>().HasIndex(p=>new{p.EnrollmentId,p.LessonId}).IsUnique(); b.Entity<LessonProgress>().HasOne(p=>p.Lesson).WithMany().HasForeignKey(p=>p.LessonId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Quiz>().HasIndex(q=>q.CourseId).IsUnique(); b.Entity<Certificate>().HasIndex(c=>c.EnrollmentId).IsUnique(); b.Entity<Certificate>().Property(c=>c.VerificationCode).HasMaxLength(64); b.Entity<Certificate>().HasIndex(c=>c.VerificationCode).IsUnique();
  b.Entity<Review>().HasIndex(r=>new{r.CourseId,r.StudentId}).IsUnique(); b.Entity<Payment>().Property(p=>p.StripeSessionId).HasMaxLength(255); b.Entity<Payment>().HasIndex(p=>new {p.StripeSessionId,p.CourseId}).IsUnique();
  b.Entity<Coupon>().ToTable("Coupons").HasKey(x=>x.Code);
  b.Entity<Coupon>().Property(x=>x.Code).HasMaxLength(40);
  b.Entity<LessonNote>().ToTable("LessonNotes").HasKey(x=>new{x.StudentId,x.LessonId});
  b.Entity<LessonNote>().Property(x=>x.StudentId).HasMaxLength(128);
  b.Entity<CoursePost>().ToTable("CoursePosts");
  b.Entity<CoursePost>().Property(x=>x.AuthorId).HasMaxLength(128);
  b.Entity<CoursePost>().HasOne(x=>x.Author).WithMany().HasForeignKey(x=>x.AuthorId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<ReviewVote>().ToTable("ReviewVotes").HasKey(x=>new{x.ReviewId,x.StudentId});
  b.Entity<ReviewVote>().Property(x=>x.StudentId).HasMaxLength(128);
  b.Entity<LearningNotification>().ToTable("LearningNotifications");
  b.Entity<LearningNotification>().Property(x=>x.StudentId).HasMaxLength(128);
  // Restrict user deletion and direct course deletion when dependent records exist; avoid SQL Server multiple cascade paths.
  b.Entity<Enrollment>().HasOne(e=>e.Student).WithMany().HasForeignKey(e=>e.StudentId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Enrollment>().HasOne(e=>e.Course).WithMany().HasForeignKey(e=>e.CourseId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<QuizAttempt>().HasOne(e=>e.Student).WithMany().HasForeignKey(e=>e.StudentId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Review>().HasOne(e=>e.Student).WithMany().HasForeignKey(e=>e.StudentId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Review>().HasOne(e=>e.Course).WithMany().HasForeignKey(e=>e.CourseId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Payment>().HasOne(e=>e.Student).WithMany().HasForeignKey(e=>e.StudentId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<Payment>().HasOne(e=>e.Course).WithMany().HasForeignKey(e=>e.CourseId).OnDelete(DeleteBehavior.Restrict);
 }
}
