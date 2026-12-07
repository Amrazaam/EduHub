// Handle HTTP requests for study.
using EduHub.Data;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
namespace EduHub.Web.Controllers;
// Define the note input request model.
public record NoteInput([StringLength(4000)] string Text, bool Bookmarked);
// Define the post input request model.
public record PostInput([Required, StringLength(30)] string Kind, int? ParentId, [Required, StringLength(2000)] string Text);
[ApiController, Authorize, Route("api/study")]
// Define the study controller type.
public class StudyController(StudyService study, IUnitOfWork unit) : ControllerBase
{
    private string Id => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [Authorize(Roles = "Student"), HttpGet("notes/{lesson:int}")]
    // Handle note.
    public Task<LessonNote> Note(int lesson) => study.Note(Id, lesson);
    [Authorize(Roles = "Student"), HttpPut("notes/{lesson:int}")]
    // Handle save.
    public async Task<IActionResult> Save(int lesson, NoteInput input)
    {
        // Wait for this operation to complete.
        await study.SaveNote(Id, lesson, input.Text ?? "", input.Bookmarked);
        // Return the result to the caller.
        return Ok();
    }
    [Authorize(Roles = "Student,Instructor"), HttpGet("courses/{course:int}/posts")]
    // Handle posts.
    public Task<object> Posts(int course) => study.Posts(course, Id, User.IsInRole("Instructor"));
    [Authorize(Roles = "Student,Instructor"), HttpPost("courses/{course:int}/posts")]
    // Handle post.
    public async Task<IActionResult> Post(int course, PostInput input)
    {
        // Wait for this operation to complete.
        await study.Post(course, Id, User.IsInRole("Instructor"), input.Kind, input.ParentId, input.Text);
        // Return the result to the caller.
        return Ok();
    }
    [Authorize(Roles = "Student"), HttpGet("bookmarks")]
    // Handle bookmarks.
    public async Task<IActionResult> Bookmarks()
    {
        // Prepare the enrollments value.
        var enrollments = unit.Repo<Enrollment>().Query();
        // Return the result to the caller.
        return Ok(await (from note in unit.Repo<LessonNote>().Query()
        join lesson in unit.Repo<Lesson>().Query() on note.LessonId equals lesson.Id
        where note.StudentId == Id && note.Bookmarked && enrollments.Any(e => e.StudentId == Id && e.CourseId == lesson.Section.CourseId)
        select new
        {
            lesson.Id,
            lesson.Title,
            courseId = lesson.Section.CourseId,
            course = lesson.Section.Course.Title
        }).ToListAsync());
    }
    [Authorize(Roles = "Student"), HttpGet("notifications")]
    // Handle notifications.
    public async Task<IActionResult> Notifications() => Ok(await unit.Repo<LearningNotification>().Query().Where(x => x.StudentId == Id).OrderByDescending(x => x.Id).Take(100).Select(x => new
    {
        x.Id,
        x.Text,
        x.Read,
        x.CreatedAt
    }).ToListAsync());
    [Authorize(Roles = "Student"), HttpPost("notifications/read")]
    // Handle read.
    public async Task<IActionResult> Read()
    {
        // Process each item in the collection.
        foreach (var item in await unit.Repo<LearningNotification>().Query().Where(x => x.StudentId == Id && !x.Read).ToListAsync())
            item.Read = true;
        // Persist the pending database changes.
        await unit.SaveAsync();
        // Return the result to the caller.
        return Ok();
    }
    [Authorize(Roles = "Student"), HttpPost("reviews/{review:int}/helpful")]
    // Handle vote.
    public async Task<IActionResult> Vote(int review)
    {
        // Load row from the asynchronous operation.
        var row = await unit.Repo<Review>().Query().Include(x => x.Course).SingleOrDefaultAsync(x => x.Id == review && x.Course.Status == "Published");
        // Reject the request when this validation fails.
        if (row == null || row.StudentId == Id)
            throw new AppError("Review not available for voting.");
        // Load vote from the asynchronous operation.
        var vote = await unit.Repo<ReviewVote>().Query().SingleOrDefaultAsync(x => x.ReviewId == review && x.StudentId == Id);
        // Check this condition before running the next operation.
        if (vote == null)
            unit.Repo<ReviewVote>().Add(new ReviewVote
        {
            ReviewId = review,
            StudentId = Id
        });
        else unit.Repo<ReviewVote>().Remove(vote);
        // Persist the pending database changes.
        await unit.SaveAsync();
        // Return the result to the caller.
        return Ok();
    }
}
