using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentModel = Hafiz.Models.Student;

namespace Hafiz.Areas.Student.Controllers
{
    [Authorize(Roles = "Student")]
    [Area("Student")]
    public class ProfileController : Controller
    {
        private readonly IStudentService _studentService;
        private readonly IStudentSanadService _studentSanadService;

        public ProfileController(
            IStudentService studentService,
            IStudentSanadService studentSanadService)
        {
            _studentService = studentService;
            _studentSanadService = studentSanadService;
        }

        public async Task<IActionResult> Index()
        {
            Guid userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            StudentModel? student = await _studentService.GetStudentByUserIdAsync(userId);
            
            if (student == null)
            {
                return NotFound("Student profile not found.");
            }

            ViewBag.SanadProfile = await _studentSanadService.GetStudentProfileAsync(student.UserId);

            return View(student);
        }
    }
}
