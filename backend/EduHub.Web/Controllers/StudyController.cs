using EduHub.Data;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace EduHub.Web.Controllers;

public record NoteInput([StringLength(4000)] string Text, bool Bookmarked);
public record PostInput([Required, StringLength(30)] string Kind, int? ParentId, [Required, StringLength(2000)] string Text);

[ApiController, Authorize, Route("api/study")]
public class StudyController(StudyService study, IUnitOfWork unit) : ControllerBase
{
    private string Id => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [Authorize(Roles = "Student"), HttpGet("notes/{lesson:int}")]
    public Task<LessonNote> Note(int lesson) => study.Note(Id, lesson);
    [Authorize(Roles = "Student"), HttpPut("notes/{lesson:int}")]
    public async Task<IActionResult> Save(int lesson, NoteInput input)
    {
        await study.SaveNote(Id, lesson, input.Text ?? "", input.Bookmarked);
        return Ok();
    }
    [Authorize(Roles = "Student,Instructor"), HttpGet("courses/{course:int}/posts")]
    public Task<object> Posts(int course) => study.Posts(course, Id, User.IsInRole("Instructor"));
    [Authorize(Roles = "Student,Instructor"), HttpPost("courses/{course:int}/posts")]
    public async Task<IActionResult> Post(int course, PostInput input)
    {
        await study.Post(course, Id, User.IsInRole("Instructor"), input.Kind, input.ParentId, input.Text);
        return Ok();
    }
    [Authorize(Roles = "Student"), HttpGet("bookmarks")]
    public async Task<IActionResult> Bookmarks() { var enrollments=unit.Repo<Enrollment>().Query(); return Ok(await (from note in unit.Repo<LessonNote>().Query()
        join lesson in unit.Repo<Lesson>().Query() on note.LessonId equals lesson.Id
        where note.StudentId == Id && note.Bookmarked && enrollments.Any(e => e.StudentId == Id && e.CourseId == lesson.Section.CourseId)
        select new { lesson.Id, lesson.Title, courseId=lesson.Section.CourseId, course=lesson.Section.Course.Title }).ToListAsync()); }
    [Authorize(Roles = "Student"), HttpGet("notifications")]
    public async Task<IActionResult> Notifications() => Ok(await unit.Repo<LearningNotification>().Query().Where(x => x.StudentId == Id).OrderByDescending(x => x.Id).Take(100).Select(x => new { x.Id, x.Text, x.Read, x.CreatedAt }).ToListAsync());
    [Authorize(Roles = "Student"), HttpPost("notifications/read")]
    public async Task<IActionResult> Read()
    {
        foreach (var item in await unit.Repo<LearningNotification>().Query().Where(x => x.StudentId == Id && !x.Read).ToListAsync()) item.Read = true;
        await unit.SaveAsync();
        return Ok();
    }
    [Authorize(Roles = "Student"), HttpPost("reviews/{review:int}/helpful")]
    public async Task<IActionResult> Vote(int review)
    {
        var row = await unit.Repo<Review>().Query().Include(x => x.Course).SingleOrDefaultAsync(x => x.Id == review && x.Course.Status == "Published");
        if (row == null || row.StudentId == Id) throw new AppError("Review not available for voting.");
        var vote = await unit.Repo<ReviewVote>().Query().SingleOrDefaultAsync(x => x.ReviewId == review && x.StudentId == Id);
        if (vote == null) unit.Repo<ReviewVote>().Add(new ReviewVote { ReviewId = review, StudentId = Id });
        else unit.Repo<ReviewVote>().Remove(vote);
        await unit.SaveAsync();
        return Ok();
    }
}
