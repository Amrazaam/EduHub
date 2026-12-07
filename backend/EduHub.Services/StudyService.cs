// Handle notes, bookmarks, discussions, votes and learning notifications.
using EduHub.Data;
using Microsoft.EntityFrameworkCore;
namespace EduHub.Services;
// Define the study service type.
public sealed class StudyService(IUnitOfWork unit, LearningService learning)
{
    // Notes are private and only available to an enrolled student.
    public async Task<LessonNote> Note(string user, int lessonId)
    {
        // Load lesson from the asynchronous operation.
        var lesson = await learning.GetLesson(lessonId);
        // Wait for this operation to complete.
        await learning.Enrolled(lesson.Section.CourseId, user);
        // Return the result to the caller.
        return await unit.Repo<LessonNote>().Query().SingleOrDefaultAsync(x => x.StudentId == user && x.LessonId == lessonId)
        ?? new LessonNote
        {
            StudentId = user,
            LessonId = lessonId
        };
    }
    // Handle save note.
    public async Task SaveNote(string user, int lessonId, string text, bool bookmarked)
    {
        // Load note from the asynchronous operation.
        var note = await Note(user, lessonId);
        // Check the database or service result before continuing.
        if (!await unit.Repo<LessonNote>().Query().AnyAsync(x => x.StudentId == user && x.LessonId == lessonId))
        unit.Repo<LessonNote>().Add(note);
        // Set text.
        note.Text = text.Trim();
        // Set bookmarked.
        note.Bookmarked = bookmarked;
        // Persist the pending database changes.
        await unit.SaveAsync();
    }
    // Handle posts.
    public async Task<object> Posts(int courseId, string user, bool instructor)
    {
        // Wait for this operation to complete.
        await Access(courseId, user, instructor);
        // Return the result to the caller.
        return await unit.Repo<CoursePost>().Query().Where(x => x.CourseId == courseId)
        .OrderBy(x => x.CreatedAt).Select(x => new
        {
            x.Id,
            x.Kind,
            x.ParentId,
            x.Text,
            author = x.Author.FullName,
            x.CreatedAt
        }).ToListAsync();
    }
    // Handle post.
    public async Task Post(int courseId, string user, bool instructor, string kind, int? parentId, string text)
    {
        // Wait for this operation to complete.
        await Access(courseId, user, instructor);
        // Reject the request when this validation fails.
        if (instructor ? kind is not ("Announcement" or "Answer") : kind != "Question")
            throw new AppError("Invalid post type.");
        // Check the database or service result before continuing.
        if (kind == "Answer" && !await unit.Repo<CoursePost>().Query().AnyAsync(x => x.Id == parentId && x.CourseId == courseId && x.Kind == "Question"))
        // Report the error to the caller.
        throw new AppError("Question not found.");
        // Reject the request when this validation fails.
        if (kind != "Answer" && parentId != null)
            throw new AppError("Invalid parent.");
        unit.Repo<CoursePost>().Add(new CoursePost
        {
            CourseId = courseId,
            AuthorId = user,
            Kind = kind,
            ParentId = parentId,
            Text = text.Trim()
        });
        // Check this condition before running the next operation.
        if (kind == "Announcement")
        {
            // Load students from the asynchronous operation.
            var students = await unit.Repo<Enrollment>().Query().Where(x => x.CourseId == courseId).Select(x => x.StudentId).ToListAsync();
            // Process each item in the collection.
            foreach (var student in students)
                unit.Repo<LearningNotification>().Add(new LearningNotification
            {
                StudentId = student,
                Text = "إعلان جديد: " + text.Trim()
            });
        }
        // Persist the pending database changes.
        await unit.SaveAsync();
    }
    // Handle access.
    private async Task Access(int id, string user, bool instructor)
    {
        // Check the database or service result before continuing.
        if (instructor)
            await learning.Own(id, user);
        else await learning.Enrolled(id, user);
    }
}
// Observer: the learning service publishes a completion event; this observer adds a notification.
public interface IProgressObserver
{
    void Completed(string user, string title);
}
// Define the progress notification observer type.
public sealed class ProgressNotificationObserver(IUnitOfWork unit) : IProgressObserver
{
    // Handle completed.
    public void Completed(string user, string title) => unit.Repo<LearningNotification>().Add(new LearningNotification
    {
        StudentId = user,
        Text = "أتممت الدرس: " + title
    });
}
