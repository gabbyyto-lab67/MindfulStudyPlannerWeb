using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Зарежда различен dashboard според ролята
        public async Task<IActionResult> Index()
        {
            // Ако не е влязъл - показваме началната страница
            if (!User.Identity?.IsAuthenticated ?? true)
                return View();

            var userId = _userManager.GetUserId(User);

            if (User.IsInRole("Teacher"))
            {
                // Взимаме стаите на учителя с ученици и изпити
                var classrooms = await _context.Classrooms
                    .Include(c => c.ClassroomStudents)
                    .Include(c => c.Exams)
                    .Where(c => c.TeacherId == userId)
                    .ToListAsync();

                ViewBag.Classrooms = classrooms;
                ViewBag.ClassroomCount = classrooms.Count;
                // Броим всички ученици от всички стаи
                ViewBag.StudentCount = classrooms.Sum(c => c.ClassroomStudents?.Count ?? 0);
                ViewBag.ExamCount = classrooms.SelectMany(c => c.Exams ?? new List<Exam>()).Count(e => !e.IsDeleted);
                ViewBag.DelayedCount = classrooms.SelectMany(c => c.Exams ?? new List<Exam>()).Count(e => !e.IsDeleted && e.ScheduledDate > e.OriginalDate);
            }
            else
            {
                // Данни за ученика
                var subjects = await _context.Subjects
                    .Where(s => s.UserId == userId)
                    .ToListAsync();

                // Само следващите 5 изпита
                var exams = await _context.Exams
                    .Include(e => e.Subject)
                    .Where(e => e.Subject != null && e.Subject.UserId == userId && !e.IsDeleted && e.ScheduledDate >= DateTime.Now)
                    .OrderBy(e => e.ScheduledDate)
                    .Take(5)
                    .ToListAsync();

                var sessions = await _context.StudySessions
                    .Where(s => s.UserId == userId)
                    .ToListAsync();

                // Показваме само първата стая в статистиката
                var firstClassroom = await _context.Classrooms
                    .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == userId))
                    .FirstOrDefaultAsync();

                ViewBag.SubjectCount = subjects.Count;
                ViewBag.ExamCount = exams.Count;
                ViewBag.SessionCount = sessions.Count;
                ViewBag.ClassName = firstClassroom?.Name;
                ViewBag.UpcomingExams = exams;
            }

            return View();
        }

        public IActionResult Privacy() => View();
    }
}
