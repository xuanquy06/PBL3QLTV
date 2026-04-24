using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagement.Models.Entities
{
    [Table("SACH")]
    public class Sach
    {
        [Key]
        [Column("ma_sach")]
        public int MaSach { get; set; }

        [Required]
        [StringLength(255)]
        [Column("ten_sach")]
        public string TenSach { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        [Column("tac_gia")]
        public string TacGia { get; set; } = string.Empty;

        [StringLength(100)]
        [Column("the_loai")]
        public string? TheLoai { get; set; }

        [StringLength(150)]
        [Column("nha_xuat_ban")]
        public string? NhaXuatBan { get; set; }

        [Column("nam_xuat_ban")]
        public int? NamXuatBan { get; set; }

        [StringLength(100)]
        [Column("vi_tri")]
        public string? ViTri { get; set; }

        [NotMapped]
        public string? ImagePath { get; set; }

        [NotMapped]
        public double DiemTrungBinh { get; set; }

        [NotMapped]
        public int TongDanhGia { get; set; }

        [NotMapped]
        [Range(1, 1000, ErrorMessage = "Số lượng phải từ 1 trở lên.")]
        public int SoLuongNhap { get; set; } = 1;

        [NotMapped]
        public int TongSoCuon { get; set; }

        [NotMapped]
        public int SoCuonCoSan { get; set; }

        [NotMapped]
        public int SoCuonDangMuon { get; set; }

        [NotMapped]
        public int SoCuonDatCho { get; set; }

        public virtual ICollection<CuonSach> CuonSachs { get; set; } = new List<CuonSach>();
        public virtual ICollection<DatCho> DatChos { get; set; } = new List<DatCho>();
        public virtual ICollection<DanhGiaSach> DanhGiaSachs { get; set; } = new List<DanhGiaSach>();
    }
}
