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
    public class SubjectsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SubjectsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Subjects
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var subjects = await _context.Subjects
                .Include(s => s.Exams)
                .Include(s => s.StudySessions)
                .Where(s => s.UserId == userId)
                .ToListAsync();

            // За classroom предмети броим изпитите по името на стаята
            var studentClassroomIds = await _context.ClassroomStudents
                .Where(cs => cs.StudentId == userId)
                .Select(cs => cs.ClassroomId)
                .ToListAsync();

            var classroomExams = await _context.Exams
                .Include(e => e.Classroom)
                .Where(e => e.ClassroomId != null
                         && studentClassroomIds.Contains(e.ClassroomId.Value)
                         && !e.IsDeleted)
                .ToListAsync();

            // Dictionary: subject name -> брой classroom изпити с това ime
            var classroomExamCounts = classroomExams
                .Where(e => e.Classroom != null)
                .GroupBy(e => e.Classroom.Name)
                .ToDictionary(g => g.Key, g => g.Count());

            ViewBag.ClassroomExamCounts = classroomExamCounts;

            return View(subjects);
        }

        // GET: Subjects/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            var subject = await _context.Subjects
                .Include(s => s.Exams)
                .Include(s => s.StudySessions)
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (subject == null) return NotFound();
            return View(subject);
        }

        // GET: Subjects/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Subjects/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,DifficultyLevel")] Subject subject)
        {
            var userId = _userManager.GetUserId(User);
            subject.UserId = userId;

            ModelState.Remove("User");
            ModelState.Remove("UserId");

            if (ModelState.IsValid)
            {
                _context.Add(subject);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(subject);
        }

        // GET: Subjects/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            var subject = await _context.Subjects
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (subject == null) return NotFound();
            return View(subject);
        }

        // POST: Subjects/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,DifficultyLevel")] Subject subject)
        {
            if (id != subject.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            subject.UserId = userId;

            ModelState.Remove("User");
            ModelState.Remove("UserId");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(subject);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Subjects.Any(s => s.Id == subject.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(subject);
        }

        // GET: Subjects/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            var subject = await _context.Subjects
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (subject == null) return NotFound();
            return View(subject);
        }

        // POST: Subjects/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            var subject = await _context.Subjects
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);

            if (subject != null)
            {
                _context.Subjects.Remove(subject);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
