-- Giai đoạn 1.4: đánh giá sản phẩm và danh sách yêu thích lưu CSDL.
-- Chạy được nhiều lần (chỉ tạo khi chưa có), không đụng dữ liệu hiện có. Chạy trên database TDev bằng SSMS hoặc sqlcmd.
-- Ứng dụng cũng tự chạy các câu này khi khởi động (DbPatch), file này để chạy tay hoặc đưa lên môi trường thật.
USE TDev;
GO

-- 1) Đánh giá: mỗi khách một đánh giá cho mỗi sản phẩm; Status 'visible' hoặc 'hidden' (admin ẩn)
IF OBJECT_ID(N'dbo.db_ProductReviews', N'U') IS NULL
CREATE TABLE dbo.db_ProductReviews (
    ReviewId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_db_ProductReviews PRIMARY KEY,
    UserId    INT NOT NULL,
    ProductId INT NOT NULL,
    Rating    TINYINT NOT NULL,
    Comment   NVARCHAR(1000) NULL,
    Status    NVARCHAR(10) NOT NULL CONSTRAINT DF_db_ProductReviews_Status DEFAULT N'visible',
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_db_ProductReviews_Created DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NULL,
    CONSTRAINT CK_db_ProductReviews_Rating CHECK (Rating BETWEEN 1 AND 5),
    CONSTRAINT CK_db_ProductReviews_Status CHECK (Status IN (N'visible', N'hidden')),
    CONSTRAINT UQ_db_ProductReviews_UserProduct UNIQUE (UserId, ProductId),
    CONSTRAINT FK_db_ProductReviews_User FOREIGN KEY (UserId) REFERENCES dbo.db_Users(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_db_ProductReviews_Product FOREIGN KEY (ProductId) REFERENCES dbo.db_Products(ProductId) ON DELETE CASCADE);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_db_ProductReviews_Product' AND object_id = OBJECT_ID(N'dbo.db_ProductReviews'))
CREATE INDEX IX_db_ProductReviews_Product ON dbo.db_ProductReviews (ProductId, Status) INCLUDE (Rating, CreatedAt);
GO

-- 2) Yêu thích
IF OBJECT_ID(N'dbo.db_WishlistItems', N'U') IS NULL
CREATE TABLE dbo.db_WishlistItems (
    WishlistId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_db_WishlistItems PRIMARY KEY,
    UserId     INT NOT NULL,
    ProductId  INT NOT NULL,
    CreatedAt  DATETIME2 NOT NULL CONSTRAINT DF_db_WishlistItems_Created DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_db_WishlistItems_UserProduct UNIQUE (UserId, ProductId),
    CONSTRAINT FK_db_WishlistItems_User FOREIGN KEY (UserId) REFERENCES dbo.db_Users(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_db_WishlistItems_Product FOREIGN KEY (ProductId) REFERENCES dbo.db_Products(ProductId) ON DELETE CASCADE);
GO

-- 3) Số sao và số đánh giá hiện có trong db_Products (Rating, ReviewCount) là dữ liệu mẫu.
--    Từ lúc có đánh giá thật, server ghi đè hai cột này bằng số liệu tính từ các đánh giá 'visible' của sản phẩm đó.
--    Muốn xóa số liệu mẫu cho các sản phẩm chưa có đánh giá thật, bỏ dấu chú thích hai dòng dưới rồi chạy:
-- UPDATE p SET Rating = 0, ReviewCount = 0 FROM dbo.db_Products p
--  WHERE NOT EXISTS (SELECT 1 FROM dbo.db_ProductReviews r WHERE r.ProductId = p.ProductId AND r.Status = N'visible');
