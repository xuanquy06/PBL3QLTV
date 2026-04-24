using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models.Entities
{
    [Table("DANH_GIA_SACH")]
    public class DanhGiaSach
    {
        [Key]
        [Column("ma_danh_gia")]
        public int MaDanhGia { get; set; }

        [Column("ma_sach")]
        public int MaSach { get; set; }

        [Column("ma_tai_khoan")]
        public int MaTaiKhoan { get; set; }

        [Range(1, 5)]
        [Column("so_sao")]
        public int SoSao { get; set; }

        [StringLength(1000)]
        [Column("noi_dung")]
        public string? NoiDung { get; set; }

        [Column("ngay_tao")]
        public DateTime NgayTao { get; set; }

        [Column("ngay_cap_nhat")]
        public DateTime? NgayCapNhat { get; set; }

        public virtual Sach Sach { get; set; } = null!;
        public virtual TaiKhoan TaiKhoan { get; set; } = null!;
    }
}
