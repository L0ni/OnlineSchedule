using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OnlineSchedule.Models;
using OnlineSchedule.ViewModels;

namespace OnlineSchedule.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private const long MaxAvatarSize = 5 * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp"
            };

        private static readonly HashSet<string> AllowedContentTypes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "image/jpeg",
                "image/png",
                "image/webp"
            };

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _environment = environment;
        }

        // Просмотр собственного профиля
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            var roles = await _userManager.GetRolesAsync(user);

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Bio = user.Bio,
                AvatarPath = user.AvatarPath,
                Roles = roles
            };

            return View(model);
        }

        // Страница редактирования профиля
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            var model = new EditProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Bio = user.Bio,
                CurrentAvatarPath = user.AvatarPath
            };

            return View(model);
        }

        // Сохранение изменений
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> Edit(EditProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            // Email берём из БД, поскольку в этой форме он не изменяется.
            model.Email = user.Email ?? string.Empty;
            model.CurrentAvatarPath = user.AvatarPath;

            if (model.AvatarFile != null && model.AvatarFile.Length > 0)
            {
                var avatarError =
                    await GetAvatarValidationErrorAsync(model.AvatarFile);

                if (avatarError != null)
                {
                    ModelState.AddModelError(
                        nameof(model.AvatarFile),
                        avatarError);
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var oldAvatarPath = user.AvatarPath;
            string? newAvatarPath = null;

            try
            {
                if (model.AvatarFile != null &&
                    model.AvatarFile.Length > 0)
                {
                    newAvatarPath =
                        await SaveAvatarAsync(model.AvatarFile);
                }

                user.FullName = model.FullName.Trim();

                user.PhoneNumber =
                    string.IsNullOrWhiteSpace(model.PhoneNumber)
                        ? null
                        : model.PhoneNumber.Trim();

                user.Bio =
                    string.IsNullOrWhiteSpace(model.Bio)
                        ? null
                        : model.Bio.Trim();

                // Новая фотография имеет приоритет над удалением.
                if (newAvatarPath != null)
                {
                    user.AvatarPath = newAvatarPath;
                }
                else if (model.RemoveAvatar)
                {
                    user.AvatarPath = null;
                }

                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    if (newAvatarPath != null)
                    {
                        DeleteAvatarFile(newAvatarPath);
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    model.CurrentAvatarPath = oldAvatarPath;

                    return View(model);
                }

                // Старую фотографию удаляем только после
                // успешного обновления пользователя.
                if (!string.IsNullOrWhiteSpace(oldAvatarPath) &&
                    oldAvatarPath != user.AvatarPath)
                {
                    DeleteAvatarFile(oldAvatarPath);
                }

                TempData["ProfileSuccess"] =
                    "Профиль успешно обновлён.";

                return RedirectToAction(nameof(Index));
            }
            catch (IOException)
            {
                if (newAvatarPath != null)
                {
                    DeleteAvatarFile(newAvatarPath);
                }

                ModelState.AddModelError(
                    nameof(model.AvatarFile),
                    "Не удалось сохранить фотографию. Попробуйте ещё раз.");

                model.CurrentAvatarPath = oldAvatarPath;

                return View(model);
            }
        }

        private async Task<string?> GetAvatarValidationErrorAsync(
            IFormFile file)
        {
            if (file.Length <= 0)
            {
                return "Выбранный файл пуст.";
            }

            if (file.Length > MaxAvatarSize)
            {
                return "Размер фотографии не должен превышать 5 МБ.";
            }

            var extension = Path
                .GetExtension(file.FileName)
                .ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(extension) ||
                !AllowedExtensions.Contains(extension))
            {
                return "Допустимы только JPG, JPEG, PNG и WEBP.";
            }

            if (string.IsNullOrWhiteSpace(file.ContentType) ||
                !AllowedContentTypes.Contains(file.ContentType))
            {
                return "Файл имеет недопустимый тип.";
            }

            if (!await HasValidImageSignatureAsync(file, extension))
            {
                return "Содержимое файла не соответствует формату изображения.";
            }

            return null;
        }

        private static async Task<bool> HasValidImageSignatureAsync(
            IFormFile file,
            string extension)
        {
            var header = new byte[12];

            await using var stream = file.OpenReadStream();

            var bytesRead = await stream.ReadAsync(
                header.AsMemory(0, header.Length));

            return extension switch
            {
                ".jpg" or ".jpeg" =>
                    bytesRead >= 3 &&
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF,

                ".png" =>
                    bytesRead >= 8 &&
                    header[0] == 0x89 &&
                    header[1] == 0x50 &&
                    header[2] == 0x4E &&
                    header[3] == 0x47 &&
                    header[4] == 0x0D &&
                    header[5] == 0x0A &&
                    header[6] == 0x1A &&
                    header[7] == 0x0A,

                ".webp" =>
                    bytesRead >= 12 &&
                    header[0] == 0x52 &&
                    header[1] == 0x49 &&
                    header[2] == 0x46 &&
                    header[3] == 0x46 &&
                    header[8] == 0x57 &&
                    header[9] == 0x45 &&
                    header[10] == 0x42 &&
                    header[11] == 0x50,

                _ => false
            };
        }

        private async Task<string> SaveAvatarAsync(IFormFile file)
        {
            var extension = Path
                .GetExtension(file.FileName)
                .ToLowerInvariant();

            // Исходное имя пользователя не используется.
            var generatedFileName =
                $"{Guid.NewGuid():N}{extension}";

            var webRootPath =
                _environment.WebRootPath ??
                Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot");

            var avatarsDirectory = Path.Combine(
                webRootPath,
                "uploads",
                "avatars");

            Directory.CreateDirectory(avatarsDirectory);

            var fullFilePath = Path.Combine(
                avatarsDirectory,
                generatedFileName);

            await using var fileStream = new FileStream(
                fullFilePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            await file.CopyToAsync(fileStream);

            return $"/uploads/avatars/{generatedFileName}";
        }

        private void DeleteAvatarFile(string? avatarPath)
        {
            if (string.IsNullOrWhiteSpace(avatarPath))
            {
                return;
            }

            var webRootPath =
                _environment.WebRootPath ??
                Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot");

            var avatarsRoot = Path.GetFullPath(
                Path.Combine(
                    webRootPath,
                    "uploads",
                    "avatars"));

            var relativePath = avatarPath
                .TrimStart('/')
                .Replace(
                    '/',
                    Path.DirectorySeparatorChar);

            var fullFilePath = Path.GetFullPath(
                Path.Combine(webRootPath, relativePath));

            // Запрещаем удалять что-либо за пределами avatars.
            if (!fullFilePath.StartsWith(
                    avatarsRoot,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (System.IO.File.Exists(fullFilePath))
            {
                System.IO.File.Delete(fullFilePath);
            }
        }
    }
}