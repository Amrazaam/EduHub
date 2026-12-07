// Create missing roles and optional demo data.
using EduHub.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace EduHub.Web;
// Define the seed type.
public static class Seed
{
    // Prepare the database, roles and optional demo records.
    public static async Task Initialize(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        // Prepare the db value.
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Wait for this operation to complete.
        await db.Database.EnsureCreatedAsync();
        // Prepare the roles value.
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        // Prepare the users value.
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        // Process each item in the collection.
        foreach (var role in new[]
        {
            "Student",
            "Instructor",
            "Admin"
        })if (!await roles.RoleExistsAsync(role))
        {
            // Load r from the asynchronous operation.
            var r = await roles.CreateAsync(new IdentityRole(role));
            // Check this condition before running the next operation.
            if (!r.Succeeded)
                throw new InvalidOperationException(string.Join(";", r.Errors.Select(e => e.Description)));
        }
        // Stop here if this condition is met.
        if (!config.GetValue<bool>("Demo:Seed"))
            return;
        // Create password for this operation.
        var password = config["Demo:Password"] ?? throw new InvalidOperationException("Demo password required.");
        // Handle ensure.
        async Task<ApplicationUser> Ensure(string email, string name, string role)
        {
            // Load u from the asynchronous operation.
            var u = await users.FindByEmailAsync(email);
            // Check this condition before running the next operation.
            if (u == null)
            {
                u = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = name,
                    EmailConfirmed = true
                };
                // Load r from the asynchronous operation.
                var r = await users.CreateAsync(u, password);
                // Check this condition before running the next operation.
                if (!r.Succeeded)
                    throw new InvalidOperationException(string.Join(";", r.Errors.Select(e => e.Description)));
                // Check the database or service result before continuing.
                if (!await users.IsInRoleAsync(u, role))
                {
                    // Load role result from the asynchronous operation.
                    var roleResult = await users.AddToRoleAsync(u, role);
                    // Check this condition before running the next operation.
                    if (!roleResult.Succeeded)
                        throw new InvalidOperationException("Cannot assign role.");
                }
            }
            // Return the result to the caller.
            return u;
        }
        // Load instructor from the asynchronous operation.
        var instructor = await Ensure("instructor@eduhub.demo", "Alex Morgan", "Instructor");
        // Wait for this operation to complete.
        await Ensure("student@eduhub.demo", "Jamie Taylor", "Student");
        // Wait for this operation to complete.
        await Ensure("admin@eduhub.demo", "EduHub Admin", "Admin");
        // Check the database or service result before continuing.
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(new Category
            {
                Name = "Development"
            }, new Category
            {
                Name = "Design"
            }, new Category
            {
                Name = "Business"
            }, new Category
            {
                Name = "Languages"
            }, new Category
            {
                Name = "Data Science"
            }, new Category
            {
                Name = "Media"
            });
            // Persist the pending database changes.
            await db.SaveChangesAsync();
        }
        // Check the database or service result before continuing.
        if (!await db.Courses.AnyAsync())
        {
            // Load dev from the asynchronous operation.
            var dev = await db.Categories.FirstAsync(c => c.Name == "Development");
            // Load design from the asynchronous operation.
            var design = await db.Categories.FirstAsync(c => c.Name == "Design");
            // Prepare the video value.
            const string video = "";
            // Create c for this operation.
            var c = new Course
            {
                InstructorId = instructor.Id,
                CategoryId = dev.Id,
                Title = "C# Fundamentals",
                Description = "Learn the foundations of C# and build confidence with variables, control flow and object-oriented programming. Sample media is a short demo clip.",
                Price = 0,
                Level = "Beginner",
                Status = "Published",
                Sections = new()
                {
                    new Section
                    {
                        Title = "Getting started",
                        SortOrder = 1,
                        Lessons = new()
                        {
                            new Lesson
                            {
                                Title = "Welcome to C#",
                                VideoUrl = video,
                                StorageKey = "demo.mp4",
                                DurationSeconds = 5,
                                SortOrder = 1
                            },
                            new Lesson
                            {
                                Title = "Variables and types",
                                VideoUrl = video,
                                StorageKey = "demo.mp4",
                                DurationSeconds = 5,
                                SortOrder = 2
                            }
                        }
                    }
                }
            };
            db.Courses.Add(c);
            db.Courses.Add(new Course
            {
                InstructorId = instructor.Id,
                CategoryId = design.Id,
                Title = "UI Design Essentials",
                Description = "Discover layout, spacing, typography and practical design principles. Sample media is a short demo clip.",
                Price = 0,
                Level = "Beginner",
                Status = "Published",
                Sections = new()
                {
                    new Section
                    {
                        Title = "Design basics",
                        SortOrder = 1,
                        Lessons = new()
                        {
                            new Lesson
                            {
                                Title = "Introduction to visual hierarchy",
                                VideoUrl = video,
                                StorageKey = "demo.mp4",
                                DurationSeconds = 5,
                                SortOrder = 1
                            }
                        }
                    }
                }
            });
            // Process each item in the collection.
            foreach (var item in new[]
            {
                (Title:"تعلم تطوير الويب من الصفر للاحتراف", Category:"Development", Price:499m),
                (Title:"أساسيات تصميم واجهات المستخدم UI/UX", Category:"Design", Price:399m),
                (Title:"الإنجليزية للمحادثة اليومية بثقة", Category:"Languages", Price:299m),
                (Title:"إدارة المشاريع والتسويق الرقمي", Category:"Business", Price:549m),
                (Title:"بايثون لتحليل البيانات للمبتدئين", Category:"Data Science", Price:449m),
                (Title:"أساسيات التصوير والمونتاج", Category:"Media", Price:349m)
            })
            {
                // Load cat from the asynchronous operation.
                var cat = await db.Categories.FirstAsync(x => x.Name == item.Category);
                db.Courses.Add(new Course
                {
                    InstructorId = instructor.Id,
                    CategoryId = cat.Id,
                    Title = item.Title,
                    Description = "كورس تجريبي للتعرف على المنصة ومحتوى الدروس. الفيديو المرفق عينة قصيرة لا تمثل دورة كاملة.",
                    Price = item.Price,
                    Level = "Beginner",
                    Status = "Published",
                    Sections = new()
                    {
                        new Section
                        {
                            Title = "مقدمة وأساسيات",
                            SortOrder = 1,
                            Lessons = new()
                            {
                                new Lesson
                                {
                                    Title = "الدرس الأول — فيديو تجريبي",
                                    StorageKey = "demo.mp4",
                                    DurationSeconds = 5,
                                    SortOrder = 1
                                }
                            }
                        }
                    }
                });
            }
            // Persist the pending database changes.
            await db.SaveChangesAsync();
            db.Quizzes.Add(new Quiz
            {
                CourseId = c.Id,
                PassPercent = 60,
                Questions = new()
                {
                    new Question
                    {
                        Text = "Which keyword declares an integer in C#?",
                        OptionA = "int",
                        OptionB = "string",
                        OptionC = "bool",
                        OptionD = "float",
                        CorrectOption = 0
                    },
                    new Question
                    {
                        Text = "Which type stores true or false?",
                        OptionA = "decimal",
                        OptionB = "bool",
                        OptionC = "int",
                        OptionD = "char",
                        CorrectOption = 1
                    }
                }
            });
            // Persist the pending database changes.
            await db.SaveChangesAsync();
        }
    }
}
