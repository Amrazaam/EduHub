using EduHub.Web;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace EduHub.Web.Controllers;
[ApiController,Route("api")]
public class CoursesController(LearningService svc, IConfiguration config):ControllerBase {
 string U=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
 [HttpGet("instructors")]public Task<object> Instructors()=>svc.Instructors();
 [Authorize(Roles="Instructor"),HttpGet("instructor/students")]public Task<object> InstructorStudents()=>svc.InstructorStudents(U);
 [Authorize(Roles="Instructor"),HttpGet("instructor/revenue")]public Task<object> InstructorRevenue()=>svc.InstructorRevenue(U);
 [HttpGet("categories")]public Task<object> Categories()=>svc.Categories();
 [HttpGet("courses")]public Task<object> Browse([FromQuery]string? search,[FromQuery]int? category,[FromQuery]string? level)=>svc.Browse(search,category,level);
 [HttpGet("courses/{id:int}")]public Task<object> Details(int id)=>svc.Details(id,U,User.IsInRole("Admin"));
 [Authorize(Roles="Instructor"),HttpGet("instructor/courses")]public Task<object> Mine()=>svc.Mine(U);
 [Authorize(Roles="Instructor"),HttpPost("instructor/courses")]public async Task<IActionResult> Create(CourseInput x)=>Ok(new{id=await svc.SaveCourse(U,x)});
 [Authorize(Roles="Instructor"),HttpPut("instructor/courses/{id:int}")]public async Task<IActionResult> Update(int id,CourseInput x)=>Ok(new{id=await svc.SaveCourse(U,x,id)});
 [Authorize(Roles="Instructor"),HttpDelete("instructor/courses/{id:int}")]public async Task<IActionResult> Delete(int id){await svc.DeleteCourse(id,U);return Ok();}
 [Authorize(Roles="Instructor"),HttpPost("instructor/courses/{id:int}/status/{status}")]public async Task<IActionResult> Status(int id,string status){await svc.SetStatus(id,U,false,status);return Ok();}
 [Authorize(Roles="Instructor"),HttpPost("instructor/courses/{id:int}/sections")]public async Task<IActionResult> Section(int id,SectionInput x)=>Ok(new{id=await svc.SaveSection(id,U,x)});
 [Authorize(Roles="Instructor"),HttpPut("instructor/courses/{id:int}/sections/{sid:int}")]public async Task<IActionResult> UpdateSection(int id,int sid,SectionInput x)=>Ok(new{id=await svc.SaveSection(id,U,x,sid)});
 [Authorize(Roles="Instructor"),HttpDelete("instructor/sections/{id:int}")]public async Task<IActionResult> DeleteSection(int id){await svc.DeleteSection(id,U);return Ok();}
 [Authorize(Roles="Instructor"),HttpPost("instructor/sections/{id:int}/lessons")]public async Task<IActionResult> Lesson(int id,LessonInput x)=>Ok(new{id=await svc.SaveLesson(id,U,x)});
 [Authorize(Roles="Instructor"),HttpPut("instructor/sections/{id:int}/lessons/{lid:int}")]public async Task<IActionResult> UpdateLesson(int id,int lid,LessonInput x)=>Ok(new{id=await svc.SaveLesson(id,U,x,lid)});
 [Authorize(Roles="Instructor"),HttpDelete("instructor/lessons/{id:int}")]public async Task<IActionResult> DeleteLesson(int id){await svc.DeleteLesson(id,U);return Ok();}
 [Authorize(Roles="Instructor"),HttpGet("instructor/courses/{id:int}/quiz")]public Task<object> InstructorQuiz(int id)=>svc.InstructorQuiz(id,U);
 [Authorize(Roles="Instructor"),HttpPut("instructor/courses/{id:int}/quiz")]public async Task<IActionResult> SaveQuiz(int id,QuizInput x){await svc.SaveQuiz(id,U,x);return Ok();}
 [Authorize(Roles="Student"),HttpPost("courses/{id:int}/enroll")]public async Task<IActionResult> Enroll(int id){await svc.EnrollFree(id,U);return Ok();}
 [Authorize(Roles="Student"),HttpGet("student/courses")]public Task<object> MyCourses()=>svc.MyLearning(U);
 [Authorize(Roles="Student"),HttpGet("student/courses/{id:int}/learn")]public Task<object> Learn(int id)=>svc.Learn(id,U);
 [Authorize(Roles="Student"),HttpPost("student/lessons/{id:int}/complete")]public async Task<IActionResult> Complete(int id){await svc.Complete(id,U);return Ok();}
 [Authorize(Roles="Student"),HttpGet("student/courses/{id:int}/quiz")]public Task<object> Quiz(int id)=>svc.TakeQuiz(id,U);
 [Authorize(Roles="Student"),HttpPost("student/courses/{id:int}/quiz")]public Task<object> Submit(int id,QuizSubmission x)=>svc.SubmitQuiz(id,U,x);
 [Authorize(Roles="Student"),HttpPost("student/courses/{id:int}/certificate")]public async Task<IActionResult> Certificate(int id)=>Ok(new{code=await svc.IssueCertificate(id,U)});
 [HttpGet("certificates/{code}")]public async Task<IActionResult> Verify(string code){var c=await svc.Certificate(code);return Ok(new{c.VerificationCode,c.IssuedAt,student=c.Enrollment.Student.FullName,course=c.Enrollment.Course.Title});}
 [HttpGet("certificates/{code}/pdf")]public async Task<IActionResult> Pdf(string code){var c=await svc.Certificate(code);return File(CertificatePdf.Make(c.Enrollment.Student.FullName,c.Enrollment.Course.Title,c.VerificationCode,c.IssuedAt,config),"application/pdf","EduHub-certificate.pdf");}
 [Authorize(Roles="Student"),HttpPost("courses/{id:int}/review")]public async Task<IActionResult> Review(int id,ReviewInput x){await svc.Review(id,U,x);return Ok();}
 [Authorize(Roles="Admin"),HttpGet("admin/stats")]public Task<object> Admin()=>svc.AdminStats();
 [Authorize(Roles="Admin"),HttpGet("admin/users")]public Task<object> Users()=>svc.Users();
 [Authorize(Roles="Admin"),HttpPost("admin/courses/{id:int}/status/{status}")]public async Task<IActionResult> AdminStatus(int id,string status){await svc.SetStatus(id,U,true,status);return Ok();}
 [Authorize(Roles="Admin"),HttpPost("admin/categories")]public async Task<IActionResult> AddCategory(CategoryInput x){await svc.AddCategory(x.Name);return Ok();}
}
