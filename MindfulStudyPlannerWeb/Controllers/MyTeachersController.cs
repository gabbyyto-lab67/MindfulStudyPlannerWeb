using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Controllers
{
    // Само ученици имат достъп
    [Authorize(Roles = "Student")]
    public class MyTeachersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MyTeachersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Взима учителите от всички стаи на ученика
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            // Намираме всички стаи на ученика и взимаме учителите им
            var teachers = await _context.Classrooms
                .Include(c => c.Teacher)
                .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == user.Id))
                .Select(c => c.Teacher)
                .Distinct() // Без повторения ако един учител има няколко стаи
                .ToListAsync();

            return View(teachers);
        }
    }
}
