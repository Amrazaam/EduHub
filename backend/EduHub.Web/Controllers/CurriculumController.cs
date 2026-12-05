using EduHub.Data;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EduHub.Web.Controllers;
public record OrderInput(int[] Ids);

[ApiController, Authorize(Roles = "Instructor"), Route("api/curriculum")]
public class CurriculumController(LearningService learning, IUnitOfWork unit) : ControllerBase
{
    private string U => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpPut("courses/{id:int}/sections")]
    public async Task<IActionResult> Sections(int id, OrderInput input)
    {
        var course = await learning.Own(id, U);
        if (course.Status != "Draft") throw new AppError("Return course to draft before editing.");
        Check(input.Ids, course.Sections.Select(x => x.Id));
        foreach (var section in course.Sections) section.SortOrder = Array.IndexOf(input.Ids, section.Id);
        await unit.SaveAsync(); return Ok();
    }
    [HttpPut("sections/{id:int}/lessons")]
    public async Task<IActionResult> Lessons(int id, OrderInput input)
    {
        var section = await unit.Repo<Section>().Query().Include(x => x.Course).Include(x => x.Lessons).SingleOrDefaultAsync(x => x.Id == id);
        if (section == null || section.Course.InstructorId != U) return NotFound();
        if (section.Course.Status != "Draft") throw new AppError("Return course to draft before editing.");
        Check(input.Ids, section.Lessons.Select(x => x.Id));
        foreach (var lesson in section.Lessons) lesson.SortOrder = Array.IndexOf(input.Ids, lesson.Id);
        await unit.SaveAsync(); return Ok();
    }
    private static void Check(int[] ids, IEnumerable<int> expected)
    {
        if (ids == null || !ids.OrderBy(x=>x).SequenceEqual(expected.OrderBy(x=>x))) throw new AppError("The curriculum changed. Refresh and try again.");
    }
}
