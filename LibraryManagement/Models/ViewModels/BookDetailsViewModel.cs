using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models.Entities;

namespace LibraryManagement.Models.ViewModels
{
    public class BookDetailsViewModel
    {
        public Sach Sach { get; set; } = new();
        public BookRatingSummaryViewModel RatingSummary { get; set; } = new();
        public List<BookReviewItemViewModel> Reviews { get; set; } = new();
        public BookReviewFormViewModel ReviewForm { get; set; } = new();
        public bool CanReview { get; set; }
    }

    public class BookReviewFormViewModel
    {
        public int MaSach { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn số sao đánh giá.")]
        [Range(1, 5, ErrorMessage = "Số sao phải từ 1 đến 5.")]
        public int SoSao { get; set; }

        [StringLength(1000, ErrorMessage = "Bình luận tối đa 1000 ký tự.")]
        public string? NoiDung { get; set; }
    }

    public class BookReviewItemViewModel
    {
        public string HoTen { get; set; } = string.Empty;
        public string VaiTro { get; set; } = string.Empty;
        public int SoSao { get; set; }
        public string? NoiDung { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    public class BookRatingSummaryViewModel
    {
        public double DiemTrungBinh { get; set; }
        public int TongDanhGia { get; set; }
        public Dictionary<int, int> PhanBoSoSao { get; set; } = new();
    }
}
