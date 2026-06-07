using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OnlineSchedule.Data;
using OnlineSchedule.Models;
using OnlineSchedule.ViewModels;

namespace OnlineSchedule.Controllers
{
    public class LessonsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LessonsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? groupId, int? teacherId, int? subjectId, DateTime? date)
        {
            var lessonsQuery = _context.Lessons
                .Include(l => l.Group)
                .Include(l => l.Teacher)
                .Include(l => l.Subject)
                .Include(l => l.Room)
                .AsQueryable();

            if (groupId.HasValue)
            {
                lessonsQuery = lessonsQuery.Where(l => l.GroupId == groupId.Value);
            }

            if (teacherId.HasValue)
            {
                lessonsQuery = lessonsQuery.Where(l => l.TeacherId == teacherId.Value);
            }

            if (subjectId.HasValue)
            {
                lessonsQuery = lessonsQuery.Where(l => l.SubjectId == subjectId.Value);
            }

            if (date.HasValue)
            {
                lessonsQuery = lessonsQuery.Where(l => l.Date.Date == date.Value.Date);
            }

            var model = new LessonFilterViewModel
            {
                Lessons = await lessonsQuery
                    .OrderBy(l => l.Date)
                    .ThenBy(l => l.StartTime)
                    .ToListAsync(),

                GroupId = groupId,
                TeacherId = teacherId,
                SubjectId = subjectId,
                Date = date,

                Groups = new SelectList(await _context.Groups.OrderBy(g => g.Name).ToListAsync(), "Id", "Name"),
                Teachers = new SelectList(await _context.Teachers.OrderBy(t => t.FullName).ToListAsync(), "Id", "FullName"),
                Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name")
            };

            return View(model);
        }

        public async Task<IActionResult> Week()
        {
            var lessons = await _context.Lessons
                .Include(l => l.Group)
                .Include(l => l.Teacher)
                .Include(l => l.Subject)
                .Include(l => l.Room)
                .OrderBy(l => l.Date)
                .ThenBy(l => l.StartTime)
                .ToListAsync();

            return View(lessons);
        }

        public async Task<IActionResult> Print()
        {
            var lessons = await _context.Lessons
                .Include(l => l.Group)
                .Include(l => l.Teacher)
                .Include(l => l.Subject)
                .Include(l => l.Room)
                .OrderBy(l => l.Date)
                .ThenBy(l => l.StartTime)
                .ToListAsync();

            return View(lessons);
        }

        public async Task<IActionResult> ExportExcel()
        {
            var lessons = await _context.Lessons
                .Include(l => l.Group)
                .Include(l => l.Teacher)
                .Include(l => l.Subject)
                .Include(l => l.Room)
                .OrderBy(l => l.Date)
                .ThenBy(l => l.StartTime)
                .ToListAsync();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Расписание");

            worksheet.Cell(1, 1).Value = "Дата";
            worksheet.Cell(1, 2).Value = "Время";
            worksheet.Cell(1, 3).Value = "Предмет";
            worksheet.Cell(1, 4).Value = "Преподаватель";
            worksheet.Cell(1, 5).Value = "Группа";
            worksheet.Cell(1, 6).Value = "Аудитория";

            int row = 2;

            foreach (var lesson in lessons)
            {
                worksheet.Cell(row, 1).Value = lesson.Date.ToString("dd.MM.yyyy");
                worksheet.Cell(row, 2).Value = $"{lesson.StartTime:hh\\:mm} - {lesson.EndTime:hh\\:mm}";
                worksheet.Cell(row, 3).Value = lesson.Subject?.Name;
                worksheet.Cell(row, 4).Value = lesson.Teacher?.FullName;
                worksheet.Cell(row, 5).Value = lesson.Group?.Name;
                worksheet.Cell(row, 6).Value = lesson.Room?.Name;

                row++;
            }

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "schedule.xlsx");
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var lesson = await _context.Lessons
                .Include(l => l.Group)
                .Include(l => l.Teacher)
                .Include(l => l.Subject)
                .Include(l => l.Room)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (lesson == null) return NotFound();

            return View(lesson);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadSelectLists();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Lesson lesson)
        {
            if (ModelState.IsValid)
            {
                _context.Add(lesson);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadSelectLists();
            return View(lesson);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var lesson = await _context.Lessons.FindAsync(id);

            if (lesson == null) return NotFound();

            await LoadSelectLists();
            return View(lesson);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Lesson lesson)
        {
            if (id != lesson.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(lesson);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LessonExists(lesson.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            await LoadSelectLists();
            return View(lesson);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var lesson = await _context.Lessons
                .Include(l => l.Group)
                .Include(l => l.Teacher)
                .Include(l => l.Subject)
                .Include(l => l.Room)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (lesson == null) return NotFound();

            return View(lesson);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lesson = await _context.Lessons.FindAsync(id);

            if (lesson != null)
            {
                _context.Lessons.Remove(lesson);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool LessonExists(int id)
        {
            return _context.Lessons.Any(e => e.Id == id);
        }

        private async Task LoadSelectLists()
        {
            ViewBag.Groups = new SelectList(await _context.Groups.OrderBy(g => g.Name).ToListAsync(), "Id", "Name");
            ViewBag.Teachers = new SelectList(await _context.Teachers.OrderBy(t => t.FullName).ToListAsync(), "Id", "FullName");
            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name");
            ViewBag.Rooms = new SelectList(await _context.Rooms.OrderBy(r => r.Name).ToListAsync(), "Id", "Name");
        }
    }
}