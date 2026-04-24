using LibraryManagement.Data;
using LibraryManagement.Models.Entities;
using LibraryManagement.Models.Enums;
using LibraryManagement.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services
{
    public class ReservationService
    {
        private readonly LibraryDbContext _context;

        public ReservationService(LibraryDbContext context)
        {
            _context = context;
        }

        public async Task<List<ReservationListItemViewModel>> GetByTaiKhoanAsync(int maTaiKhoan)
        {
            var data = await _context.DatChos
                .Include(x => x.Sach)
                    .ThenInclude(x => x.DanhGiaSachs)
                .Include(x => x.TheThuVien)
                    .ThenInclude(x => x.DocGia)
                        .ThenInclude(x => x.TaiKhoan)
                .Where(x => x.TheThuVien.DocGia.MaTaiKhoan == maTaiKhoan)
                .OrderByDescending(x => x.NgayDat)
                .ToListAsync();

            return data.Select(MapReservation).ToList();
        }

        public async Task<List<ReservationListItemViewModel>> GetAllAsync(string? trangThai = null)
        {
            var query = _context.DatChos
                .Include(x => x.Sach)
                .Include(x => x.TheThuVien)
                    .ThenInclude(x => x.DocGia)
                        .ThenInclude(x => x.TaiKhoan)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                query = query.Where(x => x.TrangThai == trangThai);
            }

            var data = await query
                .OrderBy(x => x.TrangThai)
                .ThenBy(x => x.NgayDat)
                .ToListAsync();

            return data.Select(MapReservation).ToList();
        }

        public async Task<ReservationCreateViewModel?> GetCreateModelAsync(int maSach, int maTaiKhoan)
        {
            var sach = await _context.Sachs.FirstOrDefaultAsync(x => x.MaSach == maSach);
            if (sach == null)
            {
                return null;
            }

            var activeCard = await GetActiveCardAsync(maTaiKhoan);
            if (activeCard == null)
            {
                return null;
            }

            return new ReservationCreateViewModel
            {
                MaSach = sach.MaSach,
                TenSach = sach.TenSach,
                TacGia = sach.TacGia,
                ImagePath = GetImagePath(sach.MaSach),
                MaThe = activeCard.MaThe,
                NgayHetHanThe = activeCard.NgayHetHan,
                NgayHen = DateTime.Today.AddDays(1)
            };
        }

        public async Task<(bool Success, string Message)> CreateAsync(int maTaiKhoan, ReservationCreateViewModel model)
        {
            var activeCard = await GetActiveCardAsync(maTaiKhoan);
            if (activeCard == null)
            {
                return (false, "Bạn chưa có thẻ thư viện hoạt động để đặt hẹn mượn sách.");
            }

            var sach = await _context.Sachs.FirstOrDefaultAsync(x => x.MaSach == model.MaSach);
            if (sach == null)
            {
                return (false, "Không tìm thấy sách cần đặt hẹn.");
            }

            var ngayHen = model.NgayHen.Date;
            if (ngayHen < DateTime.Today)
            {
                return (false, "Ngày hẹn phải từ hôm nay trở đi.");
            }

            if (ngayHen > activeCard.NgayHetHan.Date)
            {
                return (false, "Ngày hẹn không được vượt quá hạn thẻ thư viện.");
            }

            var hasPendingReservation = await _context.DatChos.AnyAsync(x =>
                x.MaThe == activeCard.MaThe &&
                x.MaSach == model.MaSach &&
                (x.TrangThai == TrangThaiDatCho.ChoXuLy || x.TrangThai == TrangThaiDatCho.DaDuyet));

            if (hasPendingReservation)
            {
                return (false, "Bạn đã có lịch đặt hẹn cho cuốn sách này.");
            }

            var availableCopy = await _context.CuonSachs
                .Where(x => x.MaSach == model.MaSach && x.TrangThai == TrangThaiCuonSach.CoSan)
                .OrderBy(x => x.MaCuon)
                .FirstOrDefaultAsync();

            if (availableCopy == null)
            {
                return (false, "Hiện không còn quyển sách trống để đặt hẹn.");
            }

            var reservation = new DatCho
            {
                MaThe = activeCard.MaThe,
                MaSach = model.MaSach,
                MaCuon = availableCopy.MaCuon,
                NgayDat = ngayHen,
                TrangThai = TrangThaiDatCho.ChoXuLy
            };

            _context.DatChos.Add(reservation);
            availableCopy.TrangThai = TrangThaiCuonSach.DatCho;
            await _context.SaveChangesAsync();

            return (true, "Đã tạo lịch hẹn mượn sách.");
        }

        public async Task<(bool Success, string Message)> CancelAsync(int maDatCho, int maTaiKhoan)
        {
            var reservation = await _context.DatChos
                .Include(x => x.TheThuVien)
                    .ThenInclude(x => x.DocGia)
                .FirstOrDefaultAsync(x => x.MaDatCho == maDatCho);

            if (reservation == null || reservation.TheThuVien.DocGia.MaTaiKhoan != maTaiKhoan)
            {
                return (false, "Không tìm thấy lịch hẹn cần huỷ.");
            }

            if (reservation.TrangThai != TrangThaiDatCho.ChoXuLy)
            {
                return (false, "Chỉ có thể huỷ lịch hẹn đang chờ xử lý.");
            }

            reservation.TrangThai = TrangThaiDatCho.DaHuy;
            if (reservation.MaCuon.HasValue)
            {
                var copy = await _context.CuonSachs.FirstOrDefaultAsync(x => x.MaCuon == reservation.MaCuon.Value);
                if (copy != null && copy.TrangThai == TrangThaiCuonSach.DatCho)
                {
                    copy.TrangThai = TrangThaiCuonSach.CoSan;
                }
            }
            await _context.SaveChangesAsync();

            return (true, "Đã huỷ lịch hẹn mượn sách.");
        }

        public async Task<(bool Success, string Message)> ApproveAsync(int maDatCho)
        {
            var reservation = await _context.DatChos.FirstOrDefaultAsync(x => x.MaDatCho == maDatCho);
            if (reservation == null)
            {
                return (false, "Không tìm thấy lịch hẹn cần duyệt.");
            }

            if (reservation.TrangThai != TrangThaiDatCho.ChoXuLy)
            {
                return (false, "Chỉ có thể duyệt lịch hẹn đang chờ xử lý.");
            }

            reservation.TrangThai = TrangThaiDatCho.DaDuyet;
            await _context.SaveChangesAsync();
            return (true, "Đã duyệt lịch hẹn mượn sách.");
        }

        public async Task<(bool Success, string Message)> RejectAsync(int maDatCho)
        {
            var reservation = await _context.DatChos.FirstOrDefaultAsync(x => x.MaDatCho == maDatCho);
            if (reservation == null)
            {
                return (false, "Không tìm thấy lịch hẹn cần từ chối.");
            }

            if (reservation.TrangThai != TrangThaiDatCho.ChoXuLy && reservation.TrangThai != TrangThaiDatCho.DaDuyet)
            {
                return (false, "Chỉ có thể từ chối lịch hẹn đang chờ xử lý hoặc đã duyệt.");
            }

            reservation.TrangThai = TrangThaiDatCho.DaHuy;
            if (reservation.MaCuon.HasValue)
            {
                var copy = await _context.CuonSachs.FirstOrDefaultAsync(x => x.MaCuon == reservation.MaCuon.Value);
                if (copy != null && copy.TrangThai == TrangThaiCuonSach.DatCho)
                {
                    copy.TrangThai = TrangThaiCuonSach.CoSan;
                }
            }
            await _context.SaveChangesAsync();
            return (true, "Đã từ chối lịch hẹn mượn sách.");
        }

        public async Task<(bool Success, string Message)> CompleteAsync(int maDatCho)
        {
            var reservation = await _context.DatChos.FirstOrDefaultAsync(x => x.MaDatCho == maDatCho);
            if (reservation == null)
            {
                return (false, "Không tìm thấy lịch hẹn cần hoàn tất.");
            }

            if (reservation.TrangThai != TrangThaiDatCho.DaDuyet)
            {
                return (false, "Chỉ có thể hoàn tất lịch hẹn đã duyệt.");
            }

            reservation.TrangThai = TrangThaiDatCho.HoanTat;
            if (reservation.MaCuon.HasValue)
            {
                var copy = await _context.CuonSachs.FirstOrDefaultAsync(x => x.MaCuon == reservation.MaCuon.Value);
                if (copy != null && copy.TrangThai == TrangThaiCuonSach.DatCho)
                {
                    copy.TrangThai = TrangThaiCuonSach.CoSan;
                }
            }
            await _context.SaveChangesAsync();
            return (true, "Đã đánh dấu hoàn tất lịch hẹn.");
        }

        public async Task<bool> HasActiveCardAsync(int maTaiKhoan)
        {
            return await GetActiveCardAsync(maTaiKhoan) != null;
        }

        private async Task<TheThuVien?> GetActiveCardAsync(int maTaiKhoan)
        {
            return await _context.TheThuViens
                .Include(x => x.DocGia)
                .Where(x =>
                    x.DocGia.MaTaiKhoan == maTaiKhoan &&
                    x.TrangThai == TrangThaiTheThuVien.HoatDong &&
                    x.NgayHetHan.Date >= DateTime.Today)
                .OrderByDescending(x => x.NgayHetHan)
                .FirstOrDefaultAsync();
        }

        private static string? GetImagePath(int maSach)
        {
            var imageDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "books");
            if (!Directory.Exists(imageDirectory))
            {
                return null;
            }

            var file = Directory
                .EnumerateFiles(imageDirectory, $"{maSach}.*", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .FirstOrDefault();

            return file == null ? null : $"/images/books/{file}";
        }

        private static ReservationListItemViewModel MapReservation(DatCho x)
        {
            return new ReservationListItemViewModel
            {
                MaDatCho = x.MaDatCho,
                MaSach = x.MaSach,
                TenSach = x.Sach.TenSach,
                TacGia = x.Sach.TacGia,
                ImagePath = GetImagePath(x.MaSach),
                NgayHen = x.NgayDat,
                TrangThai = x.TrangThai,
                MaThe = x.MaThe,
                NgayHetHanThe = x.TheThuVien.NgayHetHan,
                HoTenDocGia = x.TheThuVien.DocGia.TaiKhoan?.HoTen ?? string.Empty,
                MaSinhVien = x.TheThuVien.DocGia.MaSinhVien,
                CoTheHuy = x.TrangThai == TrangThaiDatCho.ChoXuLy,
                CoTheDuyet = x.TrangThai == TrangThaiDatCho.ChoXuLy,
                CoTheHoanTat = x.TrangThai == TrangThaiDatCho.DaDuyet,
                CoTheTuChoi = x.TrangThai == TrangThaiDatCho.ChoXuLy || x.TrangThai == TrangThaiDatCho.DaDuyet
            };
        }
    }
}
