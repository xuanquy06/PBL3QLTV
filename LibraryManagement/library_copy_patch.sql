USE [QUAN_LY_THU_VIEN]
GO

IF COL_LENGTH('dbo.DAT_CHO', 'ma_cuon') IS NULL
BEGIN
    ALTER TABLE [dbo].[DAT_CHO]
    ADD [ma_cuon] [int] NULL;

    ALTER TABLE [dbo].[DAT_CHO]
    ADD CONSTRAINT [FK_DAT_CHO_CUON_SACH]
        FOREIGN KEY([ma_cuon]) REFERENCES [dbo].[CUON_SACH]([ma_cuon]);
END
GO
