using LibraryManagement.Data;
using LibraryManagement.Models.Entities;
using LibraryManagement.Models.Enums;
using LibraryManagement.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services
{
    public class AccountService
    {
        private readonly LibraryDbContext _context;

        public AccountService(LibraryDbContext context)
        {
            _context = context;
        }

        public async Task<TaiKhoan?> LoginAsync(string email, string matKhau)
        {
            var taiKhoan = await _context.TaiKhoans
                .Include(t => t.PhanQuyens)
                    .ThenInclude(pq => pq.VaiTro)
                .FirstOrDefaultAsync(t =>
                    t.Email == email &&
                    t.TrangThai == TrangThaiTaiKhoan.HoatDong);

            if (taiKhoan == null)
            {
                return null;
            }

            var isHashed = taiKhoan.MatKhau.StartsWith("$2");
            var isValid = isHashed
                ? BCrypt.Net.BCrypt.Verify(matKhau, taiKhoan.MatKhau)
                : taiKhoan.MatKhau == matKhau;

            if (!isValid)
            {
                return null;
            }

            if (!isHashed)
            {
                taiKhoan.MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhau);
                await _context.SaveChangesAsync();
            }

            return taiKhoan;
        }

        public async Task<string?> GetRoleAsync(int maTaiKhoan)
        {
            var role = await _context.PhanQuyens
                .Where(pq => pq.MaTaiKhoan == maTaiKhoan)
                .Include(pq => pq.VaiTro)
                .Select(pq => pq.VaiTro.TenVaiTro)
                .FirstOrDefaultAsync();

            return role;
        }

        public async Task<TaiKhoan?> GetByIdAsync(int maTaiKhoan)
        {
            return await _context.TaiKhoans
                .Include(t => t.PhanQuyens)
                    .ThenInclude(pq => pq.VaiTro)
                .FirstOrDefaultAsync(t => t.MaTaiKhoan == maTaiKhoan);
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(int maTaiKhoan, string currentPassword, string newPassword)
        {
            var taiKhoan = await _context.TaiKhoans.FirstOrDefaultAsync(x => x.MaTaiKhoan == maTaiKhoan);
            if (taiKhoan == null)
            {
                return (false, "Không tìm thấy tài khoản.");
            }

            var isHashed = taiKhoan.MatKhau.StartsWith("$2");
            var isValid = isHashed
                ? BCrypt.Net.BCrypt.Verify(currentPassword, taiKhoan.MatKhau)
                : taiKhoan.MatKhau == currentPassword;

            if (!isValid)
            {
                return (false, "Mật khẩu hiện tại không đúng.");
            }

            taiKhoan.MatKhau = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            return (true, "Đổi mật khẩu thành công.");
        }
        public async Task<(bool Success, string Message)> RegisterReaderAsync(RegisterViewModel model)
        {
            var normalizedEmail = model.Email.Trim().ToLowerInvariant();
            var maSinhVien = model.MaSinhVien.Trim().ToUpperInvariant();

            if (await _context.TaiKhoans.AnyAsync(x => x.Email.ToLower() == normalizedEmail))
            {
                return (false, "Email đã tồn tại trong hệ thống.");
            }

            if (await _context.DocGias.AnyAsync(x => x.MaSinhVien == maSinhVien))
            {
                return (false, "Mã sinh viên đã tồn tại trong hệ thống.");
            }

            var docGiaRole = await _context.VaiTros.FirstOrDefaultAsync(x => x.TenVaiTro == VaiTroHeThong.DocGia);
            if (docGiaRole == null)
            {
                return (false, "Không tìm thấy vai trò độc giả trong hệ thống.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var taiKhoan = new TaiKhoan
                {
                    Email = normalizedEmail,
                    HoTen = model.HoTen.Trim(),
                    MatKhau = BCrypt.Net.BCrypt.HashPassword(model.MatKhau),
                    TrangThai = TrangThaiTaiKhoan.HoatDong,
                    NgayTao = DateTime.Now
                };

                _context.TaiKhoans.Add(taiKhoan);
                await _context.SaveChangesAsync();

                var docGia = new DocGia
                {
                    MaSinhVien = maSinhVien,
                    MaTaiKhoan = taiKhoan.MaTaiKhoan,
                    NgaySinh = model.NgaySinh,
                    DiaChi = string.IsNullOrWhiteSpace(model.DiaChi) ? null : model.DiaChi.Trim()
                };

                _context.DocGias.Add(docGia);
                _context.PhanQuyens.Add(new PhanQuyen
                {
                    MaTaiKhoan = taiKhoan.MaTaiKhoan,
                    MaVaiTro = docGiaRole.MaVaiTro
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return (true, "Đăng ký tài khoản độc giả thành công. Bạn có thể đăng nhập ngay.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
