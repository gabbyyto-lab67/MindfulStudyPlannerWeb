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

                // За учителя: зареждаме всички оценки за неговите изпити
                // Групирани по ExamId -> списък от оценки на студенти
                var examIds = exams.Select(e => e.Id).ToList();
                var allGrades = await _context.ExamGrades
                    .Include(eg => eg.Student)
                    .Where(eg => examIds.Contains(eg.ExamId))
                    .ToListAsync();

                // Подаваме ги към изгледа: Dictionary<examId, List<ExamGrade>>
                ViewBag.TeacherGrades = allGrades
                    .GroupBy(eg => eg.ExamId)
                    .ToDictionary(g => g.Key, g => g.ToList());
            }
            else
            {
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

                // За ученика: индивидуалната му оценка за всеки изпит
                var examIds = exams.Select(e => e.Id).ToList();
                var myGrades = await _context.ExamGrades
                    .Where(eg => eg.StudentId == userId && examIds.Contains(eg.ExamId))
                    .ToDictionaryAsync(eg => eg.ExamId, eg => eg.Grade);

                ViewBag.MyGrades = myGrades;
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

        [Authorize(Roles = "Student,Teacher")]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            if (User.IsInRole("Student"))
            {
                var subjects = await _context.Subjects.Where(s => s.UserId == userId).ToListAsync();
                ViewBag.SubjectId = new SelectList(subjects, "Id", "Name");
            }
            else
            {
                var classrooms = await _context.Classrooms.Where(c => c.TeacherId == userId).ToListAsync();
                ViewBag.ClassroomId = new SelectList(classrooms, "Id", "Name");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student,Teacher")]
        public async Task<IActionResult> Create([Bind("Id,Title,OriginalDate,SubjectId,ClassroomId")] Exam exam)
        {
            var userId = _userManager.GetUserId(User);
            exam.ScheduledDate = exam.OriginalDate;
            exam.IsDeleted = false;

            ModelState.Remove("Subject");
            ModelState.Remove("Classroom");
            ModelState.Remove("ScheduledDate");
            ModelState.Remove("Grade");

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

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            Exam exam = null;

            if (User.IsInRole("Teacher"))
            {
                exam = await _context.Exams
                    .Include(e => e.Classroom)
                    .FirstOrDefaultAsync(e => e.Id == id && e.Classroom != null && e.Classroom.TeacherId == userId);
            }
            else
            {
                exam = await _context.Exams
                    .Include(e => e.Subject)
                    .FirstOrDefaultAsync(e => e.Id == id && e.Subject != null && e.Subject.UserId == userId);

                if (exam == null)
                {
                    var studentClassroomIds = await _context.ClassroomStudents
                        .Where(cs => cs.StudentId == userId)
                        .Select(cs => cs.ClassroomId)
                        .ToListAsync();
                    exam = await _context.Exams
                        .FirstOrDefaultAsync(e => e.Id == id &&
                            e.ClassroomId != null && studentClassroomIds.Contains(e.ClassroomId.Value));
                }
            }

            if (exam == null) return NotFound();

            if (User.IsInRole("Teacher"))
            {
                var classrooms = await _context.Classrooms.Where(c => c.TeacherId == userId).ToListAsync();
                ViewBag.ClassroomId = new SelectList(classrooms, "Id", "Name", exam.ClassroomId);
            }

            return View(exam);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,OriginalDate,ScheduledDate,SubjectId,ClassroomId,IsDeleted,Grade")] Exam exam)
        {
            if (id != exam.Id) return NotFound();
            var userId = _userManager.GetUserId(User);

            // Учителят не може да мести изпита по-рано от оригиналната дата
            if (User.IsInRole("Teacher") && exam.ScheduledDate < exam.OriginalDate)
                ModelState.AddModelError("ScheduledDate", "Cannot schedule earlier than the original date.");

            // Проверяваме оценката само ако е въведена
            if (exam.Grade.HasValue && (exam.Grade < 2 || exam.Grade > 6))
                ModelState.AddModelError("Grade", "Grade must be between 2 and 6.");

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

            if (User.IsInRole("Teacher"))
            {
                var classrooms = await _context.Classrooms.Where(c => c.TeacherId == userId).ToListAsync();
                ViewBag.ClassroomId = new SelectList(classrooms, "Id", "Name", exam.ClassroomId);
            }
            return View(exam);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            Exam exam = null;

            if (User.IsInRole("Teacher"))
            {
                exam = await _context.Exams
                    .Include(e => e.Subject)
                    .Include(e => e.Classroom)
                    .FirstOrDefaultAsync(e => e.Id == id && e.Classroom != null && e.Classroom.TeacherId == userId);
            }
            else
            {
                exam = await _context.Exams
                    .Include(e => e.Subject)
                    .Include(e => e.Classroom)
                    .FirstOrDefaultAsync(e => e.Id == id && e.Subject != null && e.Subject.UserId == userId);
            }

            if (exam == null) return NotFound();
            return View(exam);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (User.IsInRole("Teacher"))
            {
                var exam = await _context.Exams
                    .Include(e => e.Classroom)
                    .FirstOrDefaultAsync(e => e.Id == id);

                if (exam != null && exam.Classroom?.TeacherId == userId)
                {
                    exam.IsDeleted = true;
                    _context.Update(exam);
                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                var exam = await _context.Exams
                    .Include(e => e.Subject)
                    .FirstOrDefaultAsync(e => e.Id == id && e.Subject != null && e.Subject.UserId == userId);

                if (exam != null)
                {
                    _context.Exams.Remove(exam);
                    await _context.SaveChangesAsync();
                }
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
