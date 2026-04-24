using LibraryManagement.Filters;
using LibraryManagement.Models.Enums;
using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    [SessionAuthorize]
    public class ReservationController : Controller
    {
        private readonly ReservationService _reservationService;

        public ReservationController(ReservationService reservationService)
        {
            _reservationService = reservationService;
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.DocGia)]
        public async Task<IActionResult> Index()
        {
            var maTaiKhoan = SessionHelper.GetMaTaiKhoan(HttpContext);
            var data = await _reservationService.GetByTaiKhoanAsync(maTaiKhoan);
            return View(data);
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.DocGia)]
        public async Task<IActionResult> Create(int maSach)
        {
            var maTaiKhoan = SessionHelper.GetMaTaiKhoan(HttpContext);
            var model = await _reservationService.GetCreateModelAsync(maSach, maTaiKhoan);
            if (model == null)
            {
                TempData["Error"] = "Không thể tạo lịch hẹn. Hãy kiểm tra sách và thẻ thư viện của bạn.";
                return RedirectToAction("Details", "Book", new { id = maSach });
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.DocGia)]
        public async Task<IActionResult> Create(ReservationCreateViewModel model)
        {
            var maTaiKhoan = SessionHelper.GetMaTaiKhoan(HttpContext);

            if (!ModelState.IsValid)
            {
                var reloadModel = await _reservationService.GetCreateModelAsync(model.MaSach, maTaiKhoan);
                if (reloadModel == null)
                {
                    TempData["Error"] = "Không thể tạo lịch hẹn. Hãy kiểm tra sách và thẻ thư viện của bạn.";
                    return RedirectToAction("Details", "Book", new { id = model.MaSach });
                }

                reloadModel.NgayHen = model.NgayHen;
                return View(reloadModel);
            }

            var result = await _reservationService.CreateAsync(maTaiKhoan, model);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            if (!result.Success)
            {
                var reloadModel = await _reservationService.GetCreateModelAsync(model.MaSach, maTaiKhoan);
                if (reloadModel == null)
                {
                    return RedirectToAction("Details", "Book", new { id = model.MaSach });
                }

                reloadModel.NgayHen = model.NgayHen;
                return View(reloadModel);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.DocGia)]
        public async Task<IActionResult> Cancel(int id)
        {
            var maTaiKhoan = SessionHelper.GetMaTaiKhoan(HttpContext);
            var result = await _reservationService.CancelAsync(id, maTaiKhoan);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Manage(string? trangThai)
        {
            ViewBag.TrangThai = trangThai;
            ViewBag.DanhSachTrangThai = new[]
            {
                TrangThaiDatCho.ChoXuLy,
                TrangThaiDatCho.DaDuyet,
                TrangThaiDatCho.DaHuy,
                TrangThaiDatCho.HoanTat
            };

            var data = await _reservationService.GetAllAsync(trangThai);
            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Approve(int id, string? trangThai)
        {
            var result = await _reservationService.ApproveAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Manage), new { trangThai });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Reject(int id, string? trangThai)
        {
            var result = await _reservationService.RejectAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Manage), new { trangThai });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize(VaiTroHeThong.Admin, VaiTroHeThong.ThuThu)]
        public async Task<IActionResult> Complete(int id, string? trangThai)
        {
            var result = await _reservationService.CompleteAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(Manage), new { trangThai });
        }
    }
}
