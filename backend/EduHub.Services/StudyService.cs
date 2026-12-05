using EduHub.Data;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Services;

public sealed class StudyService(IUnitOfWork unit, LearningService learning)
{
    // Notes are private and only available to an enrolled student.
    public async Task<LessonNote> Note(string user, int lessonId)
    {
        var lesson = await learning.GetLesson(lessonId);
        await learning.Enrolled(lesson.Section.CourseId, user);
        return await unit.Repo<LessonNote>().Query().SingleOrDefaultAsync(x => x.StudentId == user && x.LessonId == lessonId)
            ?? new LessonNote { StudentId = user, LessonId = lessonId };
    }

    public async Task SaveNote(string user, int lessonId, string text, bool bookmarked)
    {
        var note = await Note(user, lessonId);
        if (!await unit.Repo<LessonNote>().Query().AnyAsync(x => x.StudentId == user && x.LessonId == lessonId))
            unit.Repo<LessonNote>().Add(note);
        note.Text = text.Trim();
        note.Bookmarked = bookmarked;
        await unit.SaveAsync();
    }

    public async Task<object> Posts(int courseId, string user, bool instructor)
    {
        await Access(courseId, user, instructor);
        return await unit.Repo<CoursePost>().Query().Where(x => x.CourseId == courseId)
            .OrderBy(x => x.CreatedAt).Select(x => new { x.Id, x.Kind, x.ParentId, x.Text, author = x.Author.FullName, x.CreatedAt }).ToListAsync();
    }

    public async Task Post(int courseId, string user, bool instructor, string kind, int? parentId, string text)
    {
        await Access(courseId, user, instructor);
        if (instructor ? kind is not ("Announcement" or "Answer") : kind != "Question") throw new AppError("Invalid post type.");
        if (kind == "Answer" && !await unit.Repo<CoursePost>().Query().AnyAsync(x => x.Id == parentId && x.CourseId == courseId && x.Kind == "Question"))
            throw new AppError("Question not found.");
        if (kind != "Answer" && parentId != null) throw new AppError("Invalid parent.");
        unit.Repo<CoursePost>().Add(new CoursePost { CourseId = courseId, AuthorId = user, Kind = kind, ParentId = parentId, Text = text.Trim() });
        if (kind == "Announcement")
        {
            var students = await unit.Repo<Enrollment>().Query().Where(x => x.CourseId == courseId).Select(x => x.StudentId).ToListAsync();
            foreach (var student in students) unit.Repo<LearningNotification>().Add(new LearningNotification { StudentId = student, Text = "إعلان جديد: " + text.Trim() });
        }
        await unit.SaveAsync();
    }

    private async Task Access(int id, string user, bool instructor)
    {
        if (instructor) await learning.Own(id, user);
        else await learning.Enrolled(id, user);
    }
}

// Observer: the learning service publishes a completion event; this observer adds a notification.
public interface IProgressObserver
{
    void Completed(string user, string title);
}
public sealed class ProgressNotificationObserver(IUnitOfWork unit) : IProgressObserver
{
    public void Completed(string user, string title) => unit.Repo<LearningNotification>().Add(new LearningNotification { StudentId = user, Text = "أتممت الدرس: " + title });
}
