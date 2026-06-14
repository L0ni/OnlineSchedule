using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OnlineSchedule.Data;
using OnlineSchedule.Models;
using OnlineSchedule.ViewModels;

namespace OnlineSchedule.Controllers
{
    [Authorize]
    public class LessonsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser> _userManager;

        public LessonsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(int? groupId, int? teacherId, int? subjectId, DateTime? date)
        {
            var lessonsQuery =
                await GetAccessibleLessonsQueryAsync();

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

        public async Task<IActionResult> Week(DateTime? month)
        {
            var selectedMonth = month.HasValue
                ? new DateTime(
                    month.Value.Year,
                    month.Value.Month,
                    1)
                : new DateTime(
                    DateTime.Today.Year,
                    DateTime.Today.Month,
                    1);

            var firstDayOfMonth = selectedMonth;

            var daysFromMonday =
                firstDayOfMonth.DayOfWeek == DayOfWeek.Sunday
                    ? 6
                    : (int)firstDayOfMonth.DayOfWeek - 1;

            var calendarStart =
                firstDayOfMonth.AddDays(-daysFromMonday);

            var calendarEndExclusive =
                calendarStart.AddDays(42);

            var lessonsQuery =
                await GetAccessibleLessonsQueryAsync();

            var lessons = await lessonsQuery
                .Where(lesson =>
                    lesson.Date >= calendarStart &&
                    lesson.Date < calendarEndExclusive)
                .OrderBy(lesson => lesson.Date)
                .ThenBy(lesson => lesson.StartTime)
                .ToListAsync();

            var lessonsByDate = lessons
                .GroupBy(lesson => lesson.Date.Date)
                .ToDictionary(
                    group => group.Key,
                    group => group.ToList());

            var model = new CalendarViewModel
            {
                SelectedMonth = selectedMonth
            };

            for (var dayNumber = 0; dayNumber < 42; dayNumber++)
            {
                var currentDate =
                    calendarStart.AddDays(dayNumber);

                model.Days.Add(new CalendarDayViewModel
                {
                    Date = currentDate,

                    IsCurrentMonth =
                        currentDate.Month == selectedMonth.Month &&
                        currentDate.Year == selectedMonth.Year,

                    IsToday =
                        currentDate.Date == DateTime.Today.Date,

                    IsWeekend =
                        currentDate.DayOfWeek == DayOfWeek.Saturday ||
                        currentDate.DayOfWeek == DayOfWeek.Sunday,

                    Lessons = lessonsByDate.TryGetValue(
                        currentDate.Date,
                        out var currentLessons)
                            ? currentLessons
                            : new List<Lesson>()
                });
            }

            return View(model);
        }

        public async Task<IActionResult> Print()
        {
            var lessonsQuery =
                await GetAccessibleLessonsQueryAsync();

            var lessons = await lessonsQuery
                .OrderBy(lesson => lesson.Date)
                .ThenBy(lesson => lesson.StartTime)
                .ToListAsync();

            return View(lessons);
        }

        public async Task<IActionResult> ExportExcel()
        {
            var lessonsQuery =
                await GetAccessibleLessonsQueryAsync();

            var lessons = await lessonsQuery
                .OrderBy(lesson => lesson.Date)
                .ThenBy(lesson => lesson.StartTime)
                .ToListAsync();

            using var workbook = new XLWorkbook();

            var worksheet =
                workbook.Worksheets.Add("Расписание");

            worksheet.Cell(1, 1).Value = "Дата";
            worksheet.Cell(1, 2).Value = "Время";
            worksheet.Cell(1, 3).Value = "Предмет";
            worksheet.Cell(1, 4).Value = "Преподаватель";
            worksheet.Cell(1, 5).Value = "Группа";
            worksheet.Cell(1, 6).Value = "Аудитория";

            var headerRange =
                worksheet.Range(1, 1, 1, 6);

            headerRange.Style.Font.Bold = true;
            headerRange.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            var rowNumber = 2;

            foreach (var lesson in lessons)
            {
                worksheet.Cell(rowNumber, 1).Value =
                    lesson.Date.ToString("dd.MM.yyyy");

                worksheet.Cell(rowNumber, 2).Value =
                    $"{lesson.StartTime:hh\\:mm} - " +
                    $"{lesson.EndTime:hh\\:mm}";

                worksheet.Cell(rowNumber, 3).Value =
                    lesson.Subject?.Name ?? string.Empty;

                worksheet.Cell(rowNumber, 4).Value =
                    lesson.Teacher?.FullName ?? string.Empty;

                worksheet.Cell(rowNumber, 5).Value =
                    lesson.Group?.Name ?? string.Empty;

                worksheet.Cell(rowNumber, 6).Value =
                    lesson.Room?.Name ?? string.Empty;

                rowNumber++;
            }

            worksheet.Columns().AdjustToContents();

            worksheet.SheetView.FreezeRows(1);

            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            var fileName =
                $"schedule_{DateTime.Now:yyyy-MM-dd}.xlsx";

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lessonsQuery =
                await GetAccessibleLessonsQueryAsync();

            var lesson = await lessonsQuery
                .FirstOrDefaultAsync(
                    item => item.Id == id.Value);

            if (lesson == null)
            {
                return NotFound();
            }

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

        private async Task<IQueryable<Lesson>>
    GetAccessibleLessonsQueryAsync()
        {
            IQueryable<Lesson> query = _context.Lessons
                .Include(lesson => lesson.Group)
                .Include(lesson => lesson.Teacher)
                .Include(lesson => lesson.Subject)
                .Include(lesson => lesson.Room);

            if (User.IsInRole("Admin"))
            {
                return query;
            }

            var currentUser =
                await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                return query.Where(lesson => false);
            }

            if (User.IsInRole("Student"))
            {
                if (!currentUser.GroupId.HasValue)
                {
                    return query.Where(lesson => false);
                }

                var groupId = currentUser.GroupId.Value;

                return query.Where(
                    lesson => lesson.GroupId == groupId);
            }

            if (User.IsInRole("Teacher"))
            {
                if (!currentUser.TeacherId.HasValue)
                {
                    return query.Where(lesson => false);
                }

                var teacherId = currentUser.TeacherId.Value;

                return query.Where(
                    lesson => lesson.TeacherId == teacherId);
            }

            return query.Where(lesson => false);
        }
    }
}