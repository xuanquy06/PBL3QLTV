using LibraryManagement.Filters;
using LibraryManagement.Models.Entities;
using LibraryManagement.Models.Enums;
using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    [SessionAuthorize]
    public class BookController : Controller
    {
        private readonly BookService _bookService;

        public BookController(BookService bookService)
        {
            _bookService = bookService;
        }

        public async Task<IActionResult> Index(string? keyword, string? category)
        {
            var dsSach = await _bookService.SearchAsync(keyword, category);
            var categories = await _bookService.GetCategoriesAsync();

            ViewBag.Keyword = keyword;
            ViewBag.Category = category;
            ViewBag.Categories = categories;

            return View(dsSach);
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public IActionResult Create()
        {
            return View(new Sach { SoLuongNhap = 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Create(Sach sach, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(sach);
            }

            var createResult = await _bookService.AddAsync(sach);
            if (!createResult.Success)
            {
                ModelState.AddModelError(string.Empty, createResult.Message);
                return View(sach);
            }

            await _bookService.SaveImageAsync(sach.MaSach, imageFile);
            TempData["Success"] = "Thêm sách thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Edit(int id)
        {
            var sach = await _bookService.GetByIdAsync(id);
            if (sach == null)
            {
                return NotFound();
            }

            return View(sach);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Edit(Sach sach, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                sach.ImagePath = (await _bookService.GetByIdAsync(sach.MaSach))?.ImagePath;
                return View(sach);
            }

            var sachDb = await _bookService.GetByIdAsync(sach.MaSach);
            if (sachDb == null)
            {
                return NotFound();
            }

            sachDb.TenSach = sach.TenSach;
            sachDb.TacGia = sach.TacGia;
            sachDb.TheLoai = sach.TheLoai;
            sachDb.NhaXuatBan = sach.NhaXuatBan;
            sachDb.NamXuatBan = sach.NamXuatBan;
            sachDb.ViTri = sach.ViTri;
            sachDb.SoLuongNhap = sach.SoLuongNhap;

            var updateResult = await _bookService.UpdateAsync(sachDb);
            if (!updateResult.Success)
            {
                sach.ImagePath = sachDb.ImagePath;
                ModelState.AddModelError(string.Empty, updateResult.Message);
                return View(sach);
            }

            await _bookService.SaveImageAsync(sachDb.MaSach, imageFile);
            TempData["Success"] = "Cập nhật sách thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Delete(int id)
        {
            var sach = await _bookService.GetByIdAsync(id);
            if (sach == null)
            {
                return NotFound();
            }

            return View(sach);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _bookService.DeleteAsync(id);
            if (!result)
            {
                TempData["Error"] = "Không thể xoá sách vì sách đã có cuốn sách liên quan.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Xoá sách thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var currentMaTaiKhoan = SessionHelper.GetMaTaiKhoan(HttpContext);
            var model = await _bookService.GetDetailsAsync(id, currentMaTaiKhoan == 0 ? null : currentMaTaiKhoan);
            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        [Route("Book/SubmitReview")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview([Bind(Prefix = "ReviewForm")] BookReviewFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var invalidDetails = await _bookService.GetDetailsAsync(model.MaSach, SessionHelper.GetMaTaiKhoan(HttpContext));
                if (invalidDetails == null)
                {
                    return NotFound();
                }

                invalidDetails.ReviewForm = model;
                return View("Details", invalidDetails);
            }

            var maTaiKhoan = SessionHelper.GetMaTaiKhoan(HttpContext);
            if (maTaiKhoan == 0)
            {
                return RedirectToAction("Login", "Account");
            }

            var result = await _bookService.SubmitReviewAsync(model.MaSach, maTaiKhoan, model.SoSao, model.NoiDung);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Details), new { id = model.MaSach });
        }
    }
}
