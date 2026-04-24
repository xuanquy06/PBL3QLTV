USE [QUAN_LY_THU_VIEN]
GO

IF OBJECT_ID(N'[dbo].[DANH_GIA_SACH]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DANH_GIA_SACH](
        [ma_danh_gia] [int] IDENTITY(1,1) NOT NULL,
        [ma_sach] [int] NOT NULL,
        [ma_tai_khoan] [int] NOT NULL,
        [so_sao] [int] NOT NULL,
        [noi_dung] [nvarchar](1000) NULL,
        [ngay_tao] [datetime] NOT NULL CONSTRAINT [DF_DANH_GIA_SACH_NGAY_TAO] DEFAULT (GETDATE()),
        [ngay_cap_nhat] [datetime] NULL,
        CONSTRAINT [PK_DANH_GIA_SACH] PRIMARY KEY CLUSTERED ([ma_danh_gia] ASC),
        CONSTRAINT [FK_DANH_GIA_SACH_SACH] FOREIGN KEY([ma_sach]) REFERENCES [dbo].[SACH]([ma_sach]),
        CONSTRAINT [FK_DANH_GIA_SACH_TAI_KHOAN] FOREIGN KEY([ma_tai_khoan]) REFERENCES [dbo].[TAI_KHOAN]([ma_tai_khoan]),
        CONSTRAINT [CK_DANH_GIA_SACH_SO_SAO] CHECK ([so_sao] >= 1 AND [so_sao] <= 5)
    );

    CREATE UNIQUE NONCLUSTERED INDEX [IX_DANH_GIA_SACH_MA_SACH_MA_TAI_KHOAN]
        ON [dbo].[DANH_GIA_SACH] ([ma_sach], [ma_tai_khoan]);
END
GO
