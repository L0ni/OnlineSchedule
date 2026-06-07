using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineSchedule.Data;
using OnlineSchedule.Models;

namespace OnlineSchedule.Controllers
{
    [Authorize(Roles = "Admin")]
    public class GroupsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GroupsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.Groups.OrderBy(g => g.Name).ToListAsync());
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Group group)
        {
            if (ModelState.IsValid)
            {
                _context.Groups.Add(group);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(group);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var group = await _context.Groups.FindAsync(id);

            if (group == null) return NotFound();

            return View(group);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Group group)
        {
            if (ModelState.IsValid)
            {
                _context.Groups.Update(group);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(group);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var group = await _context.Groups.FindAsync(id);

            if (group == null) return NotFound();

            return View(group);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var group = await _context.Groups.FindAsync(id);

            if (group != null)
            {
                _context.Groups.Remove(group);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}