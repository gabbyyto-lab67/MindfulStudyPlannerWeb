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
    public class MyClassController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MyClassController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Връща всички стаи в които е записан ученикът
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var classrooms = await _context.Classrooms
                .Include(c => c.Teacher)
                .Include(c => c.ClassroomStudents)
                    .ThenInclude(cs => cs.Student)
                .Include(c => c.Exams)
                    .ThenInclude(e => e.Subject)
                // Филтрираме само стаите на този ученик
                .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == user.Id))
                .ToListAsync();

            return View(classrooms);
        }
    }
}
