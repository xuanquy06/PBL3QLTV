using LibraryManagement.Data;
using LibraryManagement.Models.Entities;
using LibraryManagement.Models.Enums;
using LibraryManagement.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services
{
    public class BookService
    {
        private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

        private readonly LibraryDbContext _context;
        private readonly string _bookImageDirectory;

        public BookService(LibraryDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _bookImageDirectory = Path.Combine(environment.WebRootPath, "images", "books");
            Directory.CreateDirectory(_bookImageDirectory);
        }

        public async Task<List<Sach>> GetAllAsync()
        {
            var books = await _context.Sachs
                .Include(x => x.CuonSachs)
                .Include(x => x.DanhGiaSachs)
                .OrderBy(x => x.TenSach)
                .ToListAsync();

            PopulateBookDisplayData(books);
            return books;
        }

        public async Task<List<Sach>> SearchAsync(string? keyword, string? category)
        {
            var query = _context.Sachs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var lowerKeyword = keyword.Trim().ToLower();
                query = query.Where(x => x.TenSach != null && x.TenSach.ToLower().Contains(lowerKeyword));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                var lowerCategory = category.Trim().ToLower();
                query = query.Where(x => x.TheLoai != null && x.TheLoai.ToLower() == lowerCategory);
            }

            var books = await query
                .Include(x => x.CuonSachs)
                .Include(x => x.DanhGiaSachs)
                .OrderBy(x => x.TenSach)
                .ToListAsync();

            PopulateBookDisplayData(books);
            return books;
        }

        public async Task<Sach?> GetByIdAsync(int id)
        {
            var book = await _context.Sachs
                .Include(x => x.CuonSachs)
                .Include(x => x.DanhGiaSachs)
                .FirstOrDefaultAsync(x => x.MaSach == id);
            PopulateBookDisplayData(book);
            return book;
        }

        public async Task<BookDetailsViewModel?> GetDetailsAsync(int id, int? currentMaTaiKhoan = null)
        {
            var sach = await _context.Sachs
                .Include(x => x.CuonSachs)
                .Include(x => x.DanhGiaSachs)
                    .ThenInclude(x => x.TaiKhoan)
                        .ThenInclude(x => x.PhanQuyens)
                            .ThenInclude(x => x.VaiTro)
                .FirstOrDefaultAsync(x => x.MaSach == id);

            if (sach == null)
            {
                return null;
            }

            PopulateBookDisplayData(sach);

            var ratingSummary = BuildRatingSummary(sach.DanhGiaSachs);
            var currentReview = currentMaTaiKhoan.HasValue
                ? sach.DanhGiaSachs.FirstOrDefault(x => x.MaTaiKhoan == currentMaTaiKhoan.Value)
                : null;

            return new BookDetailsViewModel
            {
                Sach = sach,
                RatingSummary = ratingSummary,
                Reviews = sach.DanhGiaSachs
                    .OrderByDescending(x => x.NgayCapNhat ?? x.NgayTao)
                    .Select(x => new BookReviewItemViewModel
                    {
                        HoTen = x.TaiKhoan.HoTen,
                        VaiTro = x.TaiKhoan.PhanQuyens.Select(pq => pq.VaiTro.TenVaiTro).FirstOrDefault() ?? string.Empty,
                        SoSao = x.SoSao,
                        NoiDung = x.NoiDung,
                        NgayTao = x.NgayTao,
                        NgayCapNhat = x.NgayCapNhat
                    })
                    .ToList(),
                ReviewForm = new BookReviewFormViewModel
                {
                    MaSach = sach.MaSach,
                    SoSao = currentReview?.SoSao ?? 0,
                    NoiDung = currentReview?.NoiDung
                },
                CanReview = currentMaTaiKhoan.HasValue
            };
        }

        public async Task<(bool Success, string Message)> SubmitReviewAsync(int maSach, int maTaiKhoan, int soSao, string? noiDung)
        {
            var sachExists = await _context.Sachs.AnyAsync(x => x.MaSach == maSach);
            if (!sachExists)
            {
                return (false, "Không tìm thấy sách để đánh giá.");
            }

            var taiKhoan = await _context.TaiKhoans.FirstOrDefaultAsync(x => x.MaTaiKhoan == maTaiKhoan);
            if (taiKhoan == null)
            {
                return (false, "Không tìm thấy tài khoản đánh giá.");
            }

            var review = await _context.DanhGiaSachs
                .FirstOrDefaultAsync(x => x.MaSach == maSach && x.MaTaiKhoan == maTaiKhoan);

            if (review == null)
            {
                review = new DanhGiaSach
                {
                    MaSach = maSach,
                    MaTaiKhoan = maTaiKhoan,
                    SoSao = soSao,
                    NoiDung = string.IsNullOrWhiteSpace(noiDung) ? null : noiDung.Trim(),
                    NgayTao = DateTime.Now
                };

                _context.DanhGiaSachs.Add(review);
                await _context.SaveChangesAsync();
                return (true, "Đã gửi đánh giá sách.");
            }

            review.SoSao = soSao;
            review.NoiDung = string.IsNullOrWhiteSpace(noiDung) ? null : noiDung.Trim();
            review.NgayCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();

            return (true, "Đã cập nhật đánh giá sách.");
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            return await _context.Sachs
                .Where(x => x.TheLoai != null && x.TheLoai != "")
                .Select(x => x.TheLoai!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }

        public async Task<List<Sach>> GetLatestBooksAsync(int count = 6)
        {
            var books = await _context.Sachs
                .Include(x => x.CuonSachs)
                .Include(x => x.DanhGiaSachs)
                .OrderByDescending(x => x.NamXuatBan ?? 0)
                .ThenByDescending(x => x.MaSach)
                .Take(count)
                .ToListAsync();

            PopulateBookDisplayData(books);
            return books;
        }

        public async Task<List<Sach>> GetFeaturedBooksAsync(int count = 4)
        {
            var books = await _context.Sachs
                .Include(x => x.CuonSachs)
                .Include(x => x.DanhGiaSachs)
                .OrderByDescending(x => x.CuonSachs.Count)
                .ThenBy(x => x.TenSach)
                .Take(count)
                .ToListAsync();

            PopulateBookDisplayData(books);
            return books;
        }

        public async Task<List<HomeCategoryViewModel>> GetTopCategoriesAsync(int count = 4)
        {
            return await _context.Sachs
                .Where(x => x.TheLoai != null && x.TheLoai != "")
                .GroupBy(x => x.TheLoai!)
                .Select(g => new HomeCategoryViewModel
                {
                    TenTheLoai = g.Key,
                    SoLuong = g.Count()
                })
                .OrderByDescending(x => x.SoLuong)
                .ThenBy(x => x.TenTheLoai)
                .Take(count)
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> AddAsync(Sach sach)
        {
            try
            {
                _context.Sachs.Add(sach);
                await _context.SaveChangesAsync();
                await SyncCopiesAsync(sach, sach.SoLuongNhap);
                PopulateBookDisplayData(sach);
                return (true, "OK");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool Success, string Message)> UpdateAsync(Sach sach)
        {
            try
            {
                _context.Sachs.Update(sach);
                await _context.SaveChangesAsync();
                await SyncCopiesAsync(sach, sach.SoLuongNhap);
                PopulateBookDisplayData(sach);
                return (true, "OK");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var sach = await _context.Sachs.FirstOrDefaultAsync(x => x.MaSach == id);
            if (sach == null)
            {
                return false;
            }

            var hasCopies = await _context.CuonSachs.AnyAsync(x => x.MaSach == id);
            if (hasCopies)
            {
                return false;
            }

            _context.Sachs.Remove(sach);
            await _context.SaveChangesAsync();
            DeleteBookImage(id);
            return true;
        }

        public async Task<string?> SaveImageAsync(int maSach, IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return GetImagePath(maSach);
            }

            var extension = Path.GetExtension(file.FileName);
            if (!AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                return null;
            }

            DeleteBookImage(maSach);

            var fullPath = Path.Combine(_bookImageDirectory, $"{maSach}{extension.ToLowerInvariant()}");
            await using var stream = File.Create(fullPath);
            await file.CopyToAsync(stream);

            return $"/images/books/{maSach}{extension.ToLowerInvariant()}";
        }

        private static BookRatingSummaryViewModel BuildRatingSummary(IEnumerable<DanhGiaSach> reviews)
        {
            var reviewList = reviews.ToList();
            var distribution = Enumerable.Range(1, 5).ToDictionary(star => star, _ => 0);

            foreach (var item in reviewList)
            {
                if (distribution.ContainsKey(item.SoSao))
                {
                    distribution[item.SoSao]++;
                }
            }

            return new BookRatingSummaryViewModel
            {
                TongDanhGia = reviewList.Count,
                DiemTrungBinh = reviewList.Count == 0 ? 0 : Math.Round(reviewList.Average(x => x.SoSao), 1),
                PhanBoSoSao = distribution
            };
        }

        private void PopulateBookDisplayData(IEnumerable<Sach> books)
        {
            foreach (var book in books)
            {
                PopulateBookDisplayData(book);
            }
        }

        private void PopulateBookDisplayData(Sach? book)
        {
            if (book == null)
            {
                return;
            }

            book.ImagePath = GetImagePath(book.MaSach);
            book.TongDanhGia = book.DanhGiaSachs?.Count ?? 0;
            var reviews = book.DanhGiaSachs ?? [];
            var copies = book.CuonSachs ?? [];
            book.DiemTrungBinh = book.TongDanhGia == 0
                ? 0
                : Math.Round(reviews.Average(x => x.SoSao), 1);
            book.TongSoCuon = copies.Count;
            book.SoLuongNhap = Math.Max(book.TongSoCuon, 1);
            book.SoCuonCoSan = copies.Count(x => x.TrangThai == "CoSan");
            book.SoCuonDangMuon = copies.Count(x => x.TrangThai == "DangMuon");
            book.SoCuonDatCho = copies.Count(x => x.TrangThai == "DatCho");
        }

        private async Task SyncCopiesAsync(Sach sach, int soLuongMongMuon)
        {
            var copies = await _context.CuonSachs
                .Where(x => x.MaSach == sach.MaSach)
                .OrderBy(x => x.MaCuon)
                .ToListAsync();

            var currentCount = copies.Count;
            var targetCount = Math.Max(soLuongMongMuon, 1);

            if (targetCount > currentCount)
            {
                var needToAdd = targetCount - currentCount;
                for (var i = 0; i < needToAdd; i++)
                {
                    _context.CuonSachs.Add(new CuonSach
                    {
                        MaSach = sach.MaSach,
                        TrangThai = "CoSan"
                    });
                }

                await _context.SaveChangesAsync();
                sach.CuonSachs = await _context.CuonSachs.Where(x => x.MaSach == sach.MaSach).ToListAsync();
                return;
            }

            if (targetCount < currentCount)
            {
                var removable = copies.Where(x => x.TrangThai == "CoSan").Take(currentCount - targetCount).ToList();
                if (removable.Count < currentCount - targetCount)
                {
                    throw new InvalidOperationException("Không thể giảm số lượng vì vẫn còn quyển sách đang được mượn hoặc đã đặt hẹn.");
                }

                _context.CuonSachs.RemoveRange(removable);
                await _context.SaveChangesAsync();
                sach.CuonSachs = await _context.CuonSachs.Where(x => x.MaSach == sach.MaSach).ToListAsync();
            }
        }

        private string? GetImagePath(int maSach)
        {
            var file = Directory
                .EnumerateFiles(_bookImageDirectory, $"{maSach}.*", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .FirstOrDefault();

            return file == null ? null : $"/images/books/{file}";
        }

        private void DeleteBookImage(int maSach)
        {
            var existingFiles = Directory.EnumerateFiles(_bookImageDirectory, $"{maSach}.*", SearchOption.TopDirectoryOnly);
            foreach (var file in existingFiles)
            {
                File.Delete(file);
            }
        }
    }
}
