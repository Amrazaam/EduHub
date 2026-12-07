// Handle HTTP requests for curriculum.
using EduHub.Data;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace EduHub.Web.Controllers;
// Define the order input request model.
public record OrderInput(int[] Ids);
[ApiController, Authorize(Roles = "Instructor"), Route("api/curriculum")]
// Define the curriculum controller type.
public class CurriculumController(LearningService learning, IUnitOfWork unit) : ControllerBase
{
    private string U => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpPut("courses/{id:int}/sections")]
    // Handle sections.
    public async Task<IActionResult> Sections(int id, OrderInput input)
    {
        // Load course from the asynchronous operation.
        var course = await learning.Own(id, U);
        // Reject the request when this validation fails.
        if (course.Status != "Draft")
            throw new AppError("Return course to draft before editing.");
        Check(input.Ids, course.Sections.Select(x => x.Id));
        // Process each item in the collection.
        foreach (var section in course.Sections)
            section.SortOrder = Array.IndexOf(input.Ids, section.Id);
        // Persist the pending database changes.
        await unit.SaveAsync();
        // Return the result to the caller.
        return Ok();
    }
    [HttpPut("sections/{id:int}/lessons")]
    // Handle lessons.
    public async Task<IActionResult> Lessons(int id, OrderInput input)
    {
        // Load section from the asynchronous operation.
        var section = await unit.Repo<Section>().Query().Include(x => x.Course).Include(x => x.Lessons).SingleOrDefaultAsync(x => x.Id == id);
        // Stop here if this condition is met.
        if (section == null || section.Course.InstructorId != U)
            return NotFound();
        // Reject the request when this validation fails.
        if (section.Course.Status != "Draft")
            throw new AppError("Return course to draft before editing.");
        Check(input.Ids, section.Lessons.Select(x => x.Id));
        // Process each item in the collection.
        foreach (var lesson in section.Lessons)
            lesson.SortOrder = Array.IndexOf(input.Ids, lesson.Id);
        // Persist the pending database changes.
        await unit.SaveAsync();
        // Return the result to the caller.
        return Ok();
    }
    // Handle check.
    private static void Check(int[] ids, IEnumerable<int> expected)
    {
        // Reject the request when this validation fails.
        if (ids == null || !ids.OrderBy(x => x).SequenceEqual(expected.OrderBy(x => x)))
            throw new AppError("The curriculum changed. Refresh and try again.");
    }
}
