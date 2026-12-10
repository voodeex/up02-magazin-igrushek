-- Обновление существующей учебной базы ToyShop.
-- Логины и пароли взяты из user_import.xlsx.
USE ToyShop;

IF DB_NAME() <> N'ToyShop'
    THROW 50000, N'Выберите базу ToyShop.', 1;

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
    THROW 50001, N'Таблица dbo.Users отсутствует.', 1;

IF COL_LENGTH(N'dbo.Users', N'Password') IS NOT NULL
   AND COL_LENGTH(N'dbo.Users', N'PasswordSalt') IS NULL
   AND COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL
    RETURN;

IF COL_LENGTH(N'dbo.Users', N'Password') IS NOT NULL
   OR COL_LENGTH(N'dbo.Users', N'PasswordSalt') IS NULL
   OR COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL
    THROW 50002, N'Структура dbo.Users отличается от исходной.', 1;

DECLARE @SourceUsers TABLE (
    Login nvarchar(254) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY,
    [Password] nvarchar(255) NOT NULL
);

INSERT INTO @SourceUsers (Login, [Password])
VALUES
    (N'94d5ous@gmail.com', N'uzWC67'),
    (N'uth4iz@mail.com', N'2L6KZG'),
    (N'yzls62@outlook.com', N'JlFRCZ'),
    (N'1diph5e@tutanota.com', N'8ntwUp'),
    (N'tjde7c@yahoo.com', N'YOyhfR'),
    (N'wpmrc3do@tutanota.com', N'RSbvHv'),
    (N'5d4zbu@tutanota.com', N'rwVDh9'),
    (N'ptec8ym@yahoo.com', N'LdNyos'),
    (N'1qz4kw@mail.com', N'gynQMT'),
    (N'4np6se@mail.com', N'AtnDjr');

BEGIN TRY
    BEGIN TRANSACTION;

    ALTER TABLE dbo.Users ADD [Password] nvarchar(255) NULL;

    -- Обновляем только пароли. Идентификаторы, роли и связи сохраняются.
    IF EXISTS (
        SELECT 1
        FROM dbo.Users AS u
        LEFT JOIN @SourceUsers AS s ON s.Login = u.Login
        WHERE s.Login IS NULL
    )
        THROW 50003, N'Для одного или нескольких пользователей нет пароля в исходных данных.', 1;

    -- Табличная переменная передаётся через временную таблицу в отдельную компиляцию,
    -- чтобы SQL Server увидел только что добавленную колонку Password.
    SELECT Login, [Password]
    INTO #ToyUserPasswords
    FROM @SourceUsers;

    EXEC sys.sp_executesql N'
        UPDATE u
        SET u.[Password] = s.[Password]
        FROM dbo.Users AS u
        INNER JOIN #ToyUserPasswords AS s ON s.Login = u.Login;

        ALTER TABLE dbo.Users ALTER COLUMN [Password] nvarchar(255) NOT NULL;
    ';

    DROP TABLE #ToyUserPasswords;
    ALTER TABLE dbo.Users DROP COLUMN PasswordSalt, PasswordHash;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
