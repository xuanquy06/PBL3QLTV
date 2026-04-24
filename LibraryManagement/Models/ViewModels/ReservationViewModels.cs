using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models.Entities;

namespace LibraryManagement.Models.ViewModels
{
    public class ReservationListItemViewModel
    {
        public int MaDatCho { get; set; }
        public int MaSach { get; set; }
        public string TenSach { get; set; } = string.Empty;
        public string TacGia { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public DateTime NgayHen { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public int MaThe { get; set; }
        public DateTime NgayHetHanThe { get; set; }
        public string HoTenDocGia { get; set; } = string.Empty;
        public string MaSinhVien { get; set; } = string.Empty;
        public bool CoTheHuy { get; set; }
        public bool CoTheDuyet { get; set; }
        public bool CoTheHoanTat { get; set; }
        public bool CoTheTuChoi { get; set; }
    }

    public class ReservationCreateViewModel
    {
        public int MaSach { get; set; }

        public string TenSach { get; set; } = string.Empty;

        public string TacGia { get; set; } = string.Empty;

        public string? ImagePath { get; set; }

        public int MaThe { get; set; }

        public DateTime NgayHetHanThe { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày hẹn mượn sách.")]
        [DataType(DataType.Date)]
        public DateTime NgayHen { get; set; } = DateTime.Today.AddDays(1);
    }
}
