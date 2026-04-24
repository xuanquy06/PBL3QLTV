using LibraryManagement.Filters;
using LibraryManagement.Models.Entities;
using LibraryManagement.Models.Enums;
using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
    public class LibraryCardController : Controller
    {
        private readonly LibraryCardService _cardService;

        public LibraryCardController(LibraryCardService cardService)
        {
            _cardService = cardService;
        }

        public async Task<IActionResult> Index()
        {
            var data = await _cardService.GetAllAsync();
            return View(data);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new LibraryCardFormViewModel
            {
                NgayCap = DateTime.Now,
                NgayHetHan = DateTime.Now.AddYears(1),
                DanhSachDocGia = await _cardService.GetDocGiaChuaCoTheAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LibraryCardFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.DanhSachDocGia = await _cardService.GetDocGiaChuaCoTheAsync();
                return View(model);
            }

            var card = new TheThuVien
            {
                MaDocGia = model.MaDocGia,
                NgayCap = model.NgayCap,
                NgayHetHan = model.NgayHetHan,
                TrangThai = TrangThaiTheThuVien.HoatDong
            };

            await _cardService.AddAsync(card);
            TempData["Success"] = "Cấp thẻ thư viện thành công.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var card = await _cardService.GetByIdAsync(id);
            if (card == null)
            {
                return NotFound();
            }

            return View(card);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Extend(int id)
        {
            var card = await _cardService.GetByIdAsync(id);
            if (card == null)
            {
                return NotFound();
            }

            card.NgayHetHan = card.NgayHetHan.AddYears(1);
            card.TrangThai = TrangThaiTheThuVien.HoatDong;
            await _cardService.UpdateAsync(card);

            TempData["Success"] = "Gia hạn thẻ thư viện thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lock(int id)
        {
            var card = await _cardService.GetByIdAsync(id);
            if (card == null)
            {
                return NotFound();
            }

            card.TrangThai = TrangThaiTheThuVien.BiKhoa;
            await _cardService.UpdateAsync(card);

            TempData["Success"] = "Khoá thẻ thư viện thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unlock(int id)
        {
            var card = await _cardService.GetByIdAsync(id);
            if (card == null)
            {
                return NotFound();
            }

            card.TrangThai = card.NgayHetHan.Date < DateTime.Today
                ? TrangThaiTheThuVien.HetHan
                : TrangThaiTheThuVien.HoatDong;

            await _cardService.UpdateAsync(card);

            TempData["Success"] = "Mở khoá thẻ thư viện thành công.";
            return RedirectToAction(nameof(Index));
        }
    }
}
