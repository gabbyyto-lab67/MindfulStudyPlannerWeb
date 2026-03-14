using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class ClassroomsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ClassroomsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var classrooms = await _context.Classrooms
                .Include(c => c.ClassroomStudents)
                .Include(c => c.Exams)
                .Where(c => c.TeacherId == userId)
                .ToListAsync();
            return View(classrooms);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);

            var classroom = await _context.Classrooms
                .Include(c => c.ClassroomStudents)
                    .ThenInclude(cs => cs.Student)
                .Include(c => c.Exams)
                    .ThenInclude(e => e.Subject)
                .FirstOrDefaultAsync(c => c.Id == id && c.TeacherId == userId);

            if (classroom == null) return NotFound();
            return View(classroom);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name")] Classroom classroom)
        {
            var userId = _userManager.GetUserId(User);
            classroom.TeacherId = userId;
            ModelState.Remove("Teacher");
            ModelState.Remove("TeacherId");

            if (ModelState.IsValid)
            {
                _context.Add(classroom);
                await _context.SaveChangesAsync();

                // Автоматично създаваме предмет със същото име
                // Така учителските изпити могат да влизат в разписанието на ученика
                var subject = new Subject
                {
                    Name = classroom.Name,
                    DifficultyLevel = 2,
                    UserId = userId
                };
                _context.Subjects.Add(subject);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Classroom '{classroom.Name}' created with a matching subject.";
                return RedirectToAction(nameof(Index));
            }
            return View(classroom);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .FirstOrDefaultAsync(c => c.Id == id && c.TeacherId == userId);
            if (classroom == null) return NotFound();
            return View(classroom);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Classroom classroom)
        {
            if (id != classroom.Id) return NotFound();
            var userId = _userManager.GetUserId(User);
            classroom.TeacherId = userId;
            ModelState.Remove("Teacher");
            ModelState.Remove("TeacherId");

            if (ModelState.IsValid)
            {
                try { _context.Update(classroom); await _context.SaveChangesAsync(); }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Classrooms.Any(c => c.Id == classroom.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(classroom);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .Include(c => c.ClassroomStudents)
                .FirstOrDefaultAsync(c => c.Id == id && c.TeacherId == userId);
            if (classroom == null) return NotFound();
            return View(classroom);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .FirstOrDefaultAsync(c => c.Id == id && c.TeacherId == userId);
            if (classroom != null)
            {
                _context.Classrooms.Remove(classroom);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InviteStudent(int id, string email)
        {
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .FirstOrDefaultAsync(c => c.Id == id && c.TeacherId == userId);
            if (classroom == null) return NotFound();

            var student = await _userManager.FindByEmailAsync(email);
            if (student == null)
            {
                TempData["Error"] = $"No user found with email '{email}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (!await _userManager.IsInRoleAsync(student, "Student"))
            {
                TempData["Error"] = $"'{email}' is not a student account.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var already = await _context.ClassroomStudents
                .AnyAsync(cs => cs.StudentId == student.Id && cs.ClassroomId == id);
            if (already)
            {
                TempData["Error"] = $"{student.FullName} is already in this classroom.";
                return RedirectToAction(nameof(Details), new { id });
            }

            _context.ClassroomStudents.Add(new ClassroomStudent
            {
                StudentId = student.Id,
                ClassroomId = id
            });

            // Auto-create subject for student with same name as classroom
            var subjectExists = await _context.Subjects
                .AnyAsync(s => s.Name == classroom.Name && s.UserId == student.Id);
            if (!subjectExists)
            {
                _context.Subjects.Add(new Subject
                {
                    Name = classroom.Name,
                    DifficultyLevel = 2,
                    UserId = student.Id
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{student.FullName} has been added to {classroom.Name}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Синхронизира предметите за всички ученици в стаята
        // Извиква се веднъж за да оправи съществуващи ученици без предмет
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SyncSubjects(int id)
        {
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .Include(c => c.ClassroomStudents)
                .FirstOrDefaultAsync(c => c.Id == id && c.TeacherId == userId);
            if (classroom == null) return NotFound();

            foreach (var link in classroom.ClassroomStudents)
            {
                var exists = await _context.Subjects
                    .AnyAsync(s => s.Name == classroom.Name && s.UserId == link.StudentId);
                if (!exists)
                {
                    _context.Subjects.Add(new Subject
                    {
                        Name = classroom.Name,
                        DifficultyLevel = 2,
                        UserId = link.StudentId
                    });
                }
            }
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Subjects synced for all students in {classroom.Name}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int classroomId, string studentId)
        {
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .FirstOrDefaultAsync(c => c.Id == classroomId && c.TeacherId == userId);
            if (classroom == null) return NotFound();

            var link = await _context.ClassroomStudents
                .FirstOrDefaultAsync(cs => cs.StudentId == studentId && cs.ClassroomId == classroomId);
            if (link != null)
            {
                _context.ClassroomStudents.Remove(link);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id = classroomId });
        }
    }
}
