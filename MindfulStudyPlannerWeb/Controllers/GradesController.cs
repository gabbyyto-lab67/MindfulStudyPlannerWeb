using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class GradesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public GradesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Grades/Exam/5 — показва всички ученици за даден изпит с техните оценки
        public async Task<IActionResult> Exam(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            // Проверяваме дали изпитът е на учителя
            var exam = await _context.Exams
                .Include(e => e.Classroom)
                    .ThenInclude(c => c.ClassroomStudents)
                        .ThenInclude(cs => cs.Student)
                .FirstOrDefaultAsync(e => e.Id == id && e.Classroom != null && e.Classroom.TeacherId == userId);

            if (exam == null) return NotFound();

            // Само след изпита може да се дават оценки
            if (exam.ScheduledDate > DateTime.Now)
            {
                TempData["Error"] = "Grades can only be given after the exam date has passed.";
                return RedirectToAction("Index", "Exams");
            }

            // Взимаме всички съществуващи оценки за този изпит
            var existingGrades = await _context.ExamGrades
                .Where(eg => eg.ExamId == id)
                .ToListAsync();

            ViewBag.Exam = exam;
            ViewBag.ExistingGrades = existingGrades;

            return View(exam.Classroom?.ClassroomStudents?.Select(cs => cs.Student).ToList()
                         ?? new List<ApplicationUser>());
        }

        // POST: Grades/Save — записва оценките
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(int examId, Dictionary<string, int> grades)
        {
            var userId = _userManager.GetUserId(User);

            var exam = await _context.Exams
                .Include(e => e.Classroom)
                .FirstOrDefaultAsync(e => e.Id == examId && e.Classroom != null && e.Classroom.TeacherId == userId);

            if (exam == null) return NotFound();

            foreach (var entry in grades)
            {
                var studentId = entry.Key;
                var gradeValue = entry.Value;

                if (gradeValue < 2 || gradeValue > 6) continue;

                // Проверяваме дали вече има оценка
                var existing = await _context.ExamGrades
                    .FirstOrDefaultAsync(eg => eg.ExamId == examId && eg.StudentId == studentId);

                if (existing != null)
                {
                    // Обновяваме
                    existing.Grade = gradeValue;
                    _context.Update(existing);
                }
                else
                {
                    // Добавяме нова
                    _context.ExamGrades.Add(new ExamGrade
                    {
                        ExamId = examId,
                        StudentId = studentId,
                        Grade = gradeValue
                    });
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Exam), new { id = examId });
        }
    }
}
