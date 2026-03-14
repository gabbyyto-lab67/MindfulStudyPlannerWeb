using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Controllers
{
    [Authorize]
    public class ExamsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ExamsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Учителят вижда изпитите от своите стаи, ученикът - своите и тези от стаите му
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            List<Exam> exams;

            if (User.IsInRole("Teacher"))
            {
                exams = await _context.Exams
                    .Include(e => e.Subject)
                    .Include(e => e.Classroom)
                    .Where(e => e.Classroom != null && e.Classroom.TeacherId == userId && !e.IsDeleted)
                    .OrderBy(e => e.ScheduledDate)
                    .ToListAsync();
            }
            else
            {
                // Намираме в кои стаи е ученикът
                var studentClassroomIds = await _context.ClassroomStudents
                    .Where(cs => cs.StudentId == userId)
                    .Select(cs => cs.ClassroomId)
                    .ToListAsync();

                exams = await _context.Exams
                    .Include(e => e.Subject)
                    .Include(e => e.Classroom)
                    .Where(e => !e.IsDeleted &&
                               ((e.Subject != null && e.Subject.UserId == userId) ||
                               (e.ClassroomId != null && studentClassroomIds.Contains(e.ClassroomId.Value))))
                    .OrderBy(e => e.ScheduledDate)
                    .ToListAsync();
            }

            return View(exams);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var exam = await _context.Exams
                .Include(e => e.Subject)
                .Include(e => e.Classroom)
                .FirstOrDefaultAsync(e => e.Id == id);
            if (exam == null) return NotFound();
            return View(exam);
        }

        // Ученикът избира предмет, учителят избира стая
        [Authorize(Roles = "Student,Teacher")]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            if (User.IsInRole("Student"))
            {
                var subjects = await _context.Subjects
                    .Where(s => s.UserId == userId)
                    .ToListAsync();
                ViewBag.SubjectId = new SelectList(subjects, "Id", "Name");
            }
            else
            {
                // Учителят не избира предмет - само стая
                var classrooms = await _context.Classrooms
                    .Where(c => c.TeacherId == userId)
                    .ToListAsync();
                ViewBag.ClassroomId = new SelectList(classrooms, "Id", "Name");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student,Teacher")]
        public async Task<IActionResult> Create([Bind("Id,Title,OriginalDate,SubjectId,ClassroomId,Grade")] Exam exam)
        {
            var userId = _userManager.GetUserId(User);

            // ScheduledDate е същото като OriginalDate при създаване
            exam.ScheduledDate = exam.OriginalDate;
            exam.IsDeleted = false;

            ModelState.Remove("Subject");
            ModelState.Remove("Classroom");
            ModelState.Remove("ScheduledDate");

            // Учителят няма предмет - махаме валидацията
            if (User.IsInRole("Teacher"))
                ModelState.Remove("SubjectId");

            if (ModelState.IsValid)
            {
                _context.Add(exam);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Student"))
            {
                var subjects = await _context.Subjects.Where(s => s.UserId == userId).ToListAsync();
                ViewBag.SubjectId = new SelectList(subjects, "Id", "Name", exam.SubjectId);
            }
            else
            {
                var classrooms = await _context.Classrooms.Where(c => c.TeacherId == userId).ToListAsync();
                ViewBag.ClassroomId = new SelectList(classrooms, "Id", "Name", exam.ClassroomId);
            }

            return View(exam);
        }

        // Само учителят може да редактира - за да забави изпит
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            var exam = await _context.Exams
                .Include(e => e.Classroom)
                .FirstOrDefaultAsync(e => e.Id == id && e.Classroom.TeacherId == userId);
            if (exam == null) return NotFound();

            var classrooms = await _context.Classrooms.Where(c => c.TeacherId == userId).ToListAsync();
            ViewBag.ClassroomId = new SelectList(classrooms, "Id", "Name", exam.ClassroomId);
            return View(exam);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,OriginalDate,ScheduledDate,SubjectId,ClassroomId,IsDeleted")] Exam exam)
        {
            if (id != exam.Id) return NotFound();

            // Изпитът не може да се мести по-рано от оригиналната дата
            if (exam.ScheduledDate < exam.OriginalDate)
                ModelState.AddModelError("ScheduledDate", "Cannot schedule earlier than the original date.");

            ModelState.Remove("Subject");
            ModelState.Remove("Classroom");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(exam);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Exams.Any(e => e.Id == exam.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            var userId = _userManager.GetUserId(User);
            var classrooms = await _context.Classrooms.Where(c => c.TeacherId == userId).ToListAsync();
            ViewBag.ClassroomId = new SelectList(classrooms, "Id", "Name", exam.ClassroomId);
            return View(exam);
        }

        // Меко изтриване - само маркираме IsDeleted, не трием от базата
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            var exam = await _context.Exams
                .Include(e => e.Subject)
                .Include(e => e.Classroom)
                .FirstOrDefaultAsync(e => e.Id == id && e.Classroom.TeacherId == userId);
            if (exam == null) return NotFound();
            return View(exam);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            var exam = await _context.Exams
                .Include(e => e.Classroom)
                .FirstOrDefaultAsync(e => e.Id == id && e.Classroom.TeacherId == userId);

            if (exam != null)
            {
                // Меко изтриване - не трием записа
                exam.IsDeleted = true;
                _context.Update(exam);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
