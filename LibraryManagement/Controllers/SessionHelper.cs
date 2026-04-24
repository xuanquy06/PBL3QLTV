using LibraryManagement.Models.Entities;
using LibraryManagement.Models.Enums;

namespace LibraryManagement.Services
{
    public static class SessionHelper
    {
        public const string RememberLoginCookieName = "remember_login";
        public const string SessionMaTaiKhoan = "MaTaiKhoan";
        public const string SessionEmail = "Email";
        public const string SessionHoTen = "HoTen";
        public const string SessionVaiTro = "VaiTro";

        public static bool IsLoggedIn(HttpContext context)
        {
            return context.Session.GetInt32(SessionMaTaiKhoan) != null;
        }

        public static string GetRole(HttpContext context)
        {
            return context.Session.GetString(SessionVaiTro) ?? string.Empty;
        }

        public static string GetHoTen(HttpContext context)
        {
            return context.Session.GetString(SessionHoTen) ?? string.Empty;
        }

        public static int GetMaTaiKhoan(HttpContext context)
        {
            return context.Session.GetInt32(SessionMaTaiKhoan) ?? 0;
        }

        public static bool IsAdmin(HttpContext context)
        {
            return GetRole(context) == VaiTroHeThong.Admin;
        }

        public static bool IsThuThu(HttpContext context)
        {
            return GetRole(context) == VaiTroHeThong.ThuThu;
        }

        public static bool IsDocGia(HttpContext context)
        {
            return GetRole(context) == VaiTroHeThong.DocGia;
        }

        public static void SignIn(HttpContext context, TaiKhoan taiKhoan, string vaiTro)
        {
            context.Session.SetInt32(SessionMaTaiKhoan, taiKhoan.MaTaiKhoan);
            context.Session.SetString(SessionEmail, taiKhoan.Email);
            context.Session.SetString(SessionHoTen, taiKhoan.HoTen);
            context.Session.SetString(SessionVaiTro, vaiTro);
        }
    }
}
