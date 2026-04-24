using LibraryManagement.Filters;
using LibraryManagement.Models;
using LibraryManagement.Models.Enums;
using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    [SessionAuthorize]
    public class NewsController : Controller
    {
        private readonly NewsService _newsService;

        public NewsController(NewsService newsService)
        {
            _newsService = newsService;
        }

        public async Task<IActionResult> Index(string? keyword, string? tag)
        {
            var news = await _newsService.SearchAsync(keyword, tag);
            ViewBag.CanManage = SessionHelper.IsAdmin(HttpContext) || SessionHelper.IsThuThu(HttpContext);
            ViewBag.Keyword = keyword;
            ViewBag.SelectedTag = tag;
            ViewBag.AllTags = await _newsService.GetAllTagsAsync();
            return View(news);
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var item = await _newsService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            var model = new NewsDetailsViewModel
            {
                Item = item,
                RelatedNews = await _newsService.GetRelatedAsync(id),
                AvailableTags = await _newsService.GetAllTagsAsync()
            };

            return View(model);
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public IActionResult Create()
        {
            return View(new NewsFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Create(NewsFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var imagePath = await _newsService.SaveImageAsync(model.ImageFile);

            var item = new NewsItem
            {
                Title = model.Title,
                Summary = model.Summary,
                Content = model.Content,
                ImagePath = imagePath,
                IsPinned = model.IsPinned,
                Tags = ParseTags(model.TagInput),
                ShowInTicker = model.ShowInTicker,
                CreatedAt = DateTime.Now,
                CreatedBy = SessionHelper.GetHoTen(HttpContext) ?? "Hệ thống"
            };

            await _newsService.AddAsync(item);
            TempData["Success"] = "Đã thêm tin tức mới.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Edit(Guid id)
        {
            var item = await _newsService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            var model = new NewsFormViewModel
            {
                Id = item.Id,
                Title = item.Title,
                Summary = item.Summary,
                Content = item.Content,
                TagInput = string.Join(", ", item.Tags),
                IsPinned = item.IsPinned,
                ShowInTicker = item.ShowInTicker,
                ExistingImagePath = item.ImagePath
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Edit(NewsFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var item = await _newsService.GetByIdAsync(model.Id);
            if (item == null)
            {
                return NotFound();
            }

            var imagePath = item.ImagePath;
            if (model.ImageFile != null)
            {
                imagePath = await _newsService.SaveImageAsync(model.ImageFile) ?? imagePath;
            }

            item.Title = model.Title;
            item.Summary = model.Summary;
            item.Content = model.Content;
            item.ImagePath = imagePath;
            item.IsPinned = model.IsPinned;
            item.Tags = ParseTags(model.TagInput);
            item.ShowInTicker = model.ShowInTicker;
            item.UpdatedAt = DateTime.Now;
            item.UpdatedBy = SessionHelper.GetHoTen(HttpContext) ?? "Hệ thống";

            await _newsService.UpdateAsync(item);
            TempData["Success"] = "Đã cập nhật tin tức.";
            return RedirectToAction(nameof(Details), new { id = item.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _newsService.DeleteAsync(id);
            TempData[result ? "Success" : "Error"] = result
                ? "Đã xoá tin tức."
                : "Không tìm thấy tin tức để xoá.";

            return RedirectToAction(nameof(Index));
        }

        private static List<string> ParseTags(string? tagInput)
        {
            if (string.IsNullOrWhiteSpace(tagInput))
            {
                return new List<string>();
            }

            return tagInput
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToList();
        }
    }
}
