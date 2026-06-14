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
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private static readonly string[] AllowedRoles =
        {
            "Admin",
            "Teacher",
            "Student"
        };

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public UsersController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users
                .Include(user => user.Group)
                .Include(user => user.Teacher)
                .OrderBy(user => user.FullName)
                .ToListAsync();

            var model = new List<UserListItemViewModel>();

            foreach (var user in users)
            {
                var roles =
                    await _userManager.GetRolesAsync(user);

                model.Add(new UserListItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    Role = roles.FirstOrDefault()
                           ?? "Роль не назначена",
                    GroupName = user.Group?.Name,
                    TeacherName = user.Teacher?.FullName,
                    AvatarPath = user.AvatarPath
                });
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadSelectListsAsync();

            return View(new CreateUserViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CreateUserViewModel model)
        {
            ValidateRoleAssignment(
                model.Role,
                model.GroupId);

            if (!ModelState.IsValid)
            {
                await LoadSelectListsAsync(
                    model.Role,
                    model.GroupId);

                return View(model);
            }

            var normalizedFullName =
                model.FullName.Trim();

            var normalizedEmail =
                model.Email.Trim();


            var groupId = model.Role == "Student"
                ? model.GroupId
                : null;

            int? teacherId = null;

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {

                if (model.Role == "Teacher")
                {
                    var teacher = new Teacher
                    {
                        FullName = normalizedFullName
                    };

                    _context.Teachers.Add(teacher);

                    await _context.SaveChangesAsync();

                    teacherId = teacher.Id;
                }

                var user = new ApplicationUser
                {
                    FullName = normalizedFullName,
                    UserName = normalizedEmail,
                    Email = normalizedEmail,
                    EmailConfirmed = true,

                    GroupId = groupId,
                    TeacherId = teacherId
                };

                var createResult =
                    await _userManager.CreateAsync(
                        user,
                        model.Password);

                if (!createResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    foreach (var error in createResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    await LoadSelectListsAsync(
                        model.Role,
                        model.GroupId);

                    return View(model);
                }

                var roleResult =
                    await _userManager.AddToRoleAsync(
                        user,
                        model.Role);

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    await LoadSelectListsAsync(
                        model.Role,
                        model.GroupId);

                    return View(model);
                }

                await transaction.CommitAsync();

                TempData["UserSuccess"] =
                    model.Role == "Teacher"
                        ? "Пользователь и преподаватель успешно созданы."
                        : "Пользователь успешно создан.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Не удалось создать пользователя. Повторите попытку.");

                await LoadSelectListsAsync(
                    model.Role,
                    model.GroupId);

                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var user = await _userManager.Users
                .FirstOrDefaultAsync(
                    item => item.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            var roles =
                await _userManager.GetRolesAsync(user);

            var model = new EditUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = roles.FirstOrDefault()
                       ?? "Student",
                GroupId = user.GroupId
            };

            await LoadSelectListsAsync(
                model.Role,
                model.GroupId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            EditUserViewModel model)
        {
            var user =
                await _userManager.FindByIdAsync(model.Id);

            if (user == null)
            {
                return NotFound();
            }

            model.Email =
                user.Email ?? string.Empty;

            ValidateRoleAssignment(
                model.Role,
                model.GroupId);

            var currentUserId =
                _userManager.GetUserId(User);

            if (user.Id == currentUserId &&
                model.Role != "Admin")
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Нельзя убрать роль администратора у собственной учётной записи.");
            }

            if (!ModelState.IsValid)
            {
                await LoadSelectListsAsync(
                    model.Role,
                    model.GroupId);

                return View(model);
            }

            var normalizedFullName =
                model.FullName.Trim();

            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {

                if (model.Role == "Teacher")
                {
                    Teacher? teacher = null;

                    if (user.TeacherId.HasValue)
                    {
                        teacher = await _context.Teachers
                            .FindAsync(user.TeacherId.Value);
                    }

                    if (teacher == null)
                    {
                        teacher = new Teacher
                        {
                            FullName = normalizedFullName
                        };

                        _context.Teachers.Add(teacher);

                        await _context.SaveChangesAsync();

                        user.TeacherId = teacher.Id;
                    }
                    else
                    {
                        teacher.FullName =
                            normalizedFullName;

                        await _context.SaveChangesAsync();
                    }

                    user.GroupId = null;
                }
                else if (model.Role == "Student")
                {
                    user.GroupId = model.GroupId;
                    user.TeacherId = null;
                }
                else
                {
                    user.GroupId = null;
                    user.TeacherId = null;
                }

                user.FullName =
                    normalizedFullName;

                var updateResult =
                    await _userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    await LoadSelectListsAsync(
                        model.Role,
                        model.GroupId);

                    return View(model);
                }

                var currentRoles =
                    await _userManager.GetRolesAsync(user);

                var rolesToRemove = currentRoles
                    .Where(role => role != model.Role)
                    .ToArray();

                if (rolesToRemove.Length > 0)
                {
                    var removeResult =
                        await _userManager
                            .RemoveFromRolesAsync(
                                user,
                                rolesToRemove);

                    if (!removeResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        foreach (var error
                                 in removeResult.Errors)
                        {
                            ModelState.AddModelError(
                                string.Empty,
                                error.Description);
                        }

                        await LoadSelectListsAsync(
                            model.Role,
                            model.GroupId);

                        return View(model);
                    }
                }

                if (!await _userManager.IsInRoleAsync(
                        user,
                        model.Role))
                {
                    var addRoleResult =
                        await _userManager.AddToRoleAsync(
                            user,
                            model.Role);

                    if (!addRoleResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        foreach (var error
                                 in addRoleResult.Errors)
                        {
                            ModelState.AddModelError(
                                string.Empty,
                                error.Description);
                        }

                        await LoadSelectListsAsync(
                            model.Role,
                            model.GroupId);

                        return View(model);
                    }
                }

                await transaction.CommitAsync();

                TempData["UserSuccess"] =
                    "Данные пользователя обновлены.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Не удалось обновить пользователя.");

                await LoadSelectListsAsync(
                    model.Role,
                    model.GroupId);

                return View(model);
            }
        }
        private void ValidateRoleAssignment(
            string role,
            int? groupId)
        {
            if (!AllowedRoles.Contains(role))
            {
                ModelState.AddModelError(
                    nameof(CreateUserViewModel.Role),
                    "Выбрана неизвестная роль.");

                return;
            }

            if (role == "Student" &&
                !groupId.HasValue)
            {
                ModelState.AddModelError(
                    nameof(CreateUserViewModel.GroupId),
                    "Для ученика необходимо выбрать группу.");
            }
        }

        private async Task LoadSelectListsAsync(
            string? selectedRole = null,
            int? selectedGroupId = null)
        {
            var roleItems = new[]
            {
                new
                {
                    Value = "Student",
                    Text = "Ученик"
                },
                new
                {
                    Value = "Teacher",
                    Text = "Преподаватель"
                },
                new
                {
                    Value = "Admin",
                    Text = "Администратор"
                }
            };

            ViewBag.Roles = new SelectList(
                roleItems,
                "Value",
                "Text",
                selectedRole);

            ViewBag.Groups = new SelectList(
                await _context.Groups
                    .OrderBy(group => group.Name)
                    .ToListAsync(),
                "Id",
                "Name",
                selectedGroupId);
        }
    }
}