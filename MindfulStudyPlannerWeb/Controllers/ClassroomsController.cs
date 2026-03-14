using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;

namespace MindfulStudyPlannerWeb.Controllers
{
    // Само учители имат достъп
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

        // Показва само стаите на текущия учител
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

        // Детайли за стая с ученици и изпити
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
            // Автоматично слагаме TeacherId - не го искаме от формата
            classroom.TeacherId = userId;
            ModelState.Remove("Teacher");
            ModelState.Remove("TeacherId");

            if (ModelState.IsValid)
            {
                _context.Add(classroom);
                await _context.SaveChangesAsync();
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

        // Добавяне на ученик по имейл - учителят въвежда имейла на ученика
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InviteStudent(int id, string email)
        {
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .FirstOrDefaultAsync(c => c.Id == id && c.TeacherId == userId);
            if (classroom == null) return NotFound();

            // Търсим ученика по имейл
            var student = await _userManager.FindByEmailAsync(email);
            if (student == null)
            {
                TempData["Error"] = $"No user found with email '{email}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Проверяваме дали е ученик
            if (!await _userManager.IsInRoleAsync(student, "Student"))
            {
                TempData["Error"] = $"'{email}' is not a student account.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Проверяваме дали вече е в тази стая
            var already = await _context.ClassroomStudents
                .AnyAsync(cs => cs.StudentId == student.Id && cs.ClassroomId == id);
            if (already)
            {
                TempData["Error"] = $"{student.FullName} is already in this classroom.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Добавяме записа в свързващата таблица
            _context.ClassroomStudents.Add(new ClassroomStudent
            {
                StudentId = student.Id,
                ClassroomId = id
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{student.FullName} has been added to {classroom.Name}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Премахване на ученик от стая
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int classroomId, string studentId)
        {
            var userId = _userManager.GetUserId(User);
            var classroom = await _context.Classrooms
                .FirstOrDefaultAsync(c => c.Id == classroomId && c.TeacherId == userId);
            if (classroom == null) return NotFound();

            // Намираме и трием записа от свързващата таблица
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
