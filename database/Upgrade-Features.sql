-- Run on the existing EduHub database, after taking a backup.
-- Additive and repeatable: no user, course or payment data is deleted.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'EduHub' THROW 50000, 'Select the existing EduHub database first.', 1;
BEGIN TRY
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.Questions', N'U') IS NULL THROW 50001, 'Select the existing EduHub database first.', 1;
IF COL_LENGTH('dbo.Questions','Kind') IS NULL ALTER TABLE dbo.Questions ADD Kind nvarchar(max) NOT NULL DEFAULT N'Choice';
IF COL_LENGTH('dbo.Questions','CorrectText') IS NULL ALTER TABLE dbo.Questions ADD CorrectText nvarchar(max) NOT NULL DEFAULT N'';
IF COL_LENGTH('dbo.Questions','Explanation') IS NULL ALTER TABLE dbo.Questions ADD Explanation nvarchar(max) NOT NULL DEFAULT N'';
-- Existing databases may have an EF index or an unnamed UNIQUE constraint.
DECLARE @oldName sysname, @constraint bit, @dropSql nvarchar(max);
SELECT TOP (1) @oldName=i.name, @constraint=i.is_unique_constraint
FROM sys.indexes i
WHERE i.object_id=OBJECT_ID('dbo.Payments') AND i.is_unique=1 AND i.is_primary_key=0
AND (SELECT COUNT(*) FROM sys.index_columns ic WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal>0)=1
AND EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal=1 AND c.name='StripeSessionId');
IF @oldName IS NOT NULL
BEGIN
    IF @constraint=1 SET @dropSql = N'ALTER TABLE dbo.Payments DROP CONSTRAINT ' + QUOTENAME(@oldName);
    ELSE SET @dropSql = N'DROP INDEX ' + QUOTENAME(@oldName) + N' ON dbo.Payments';
    EXEC sys.sp_executesql @dropSql;
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Payments') AND name='IX_Payments_StripeSessionId_CourseId') CREATE UNIQUE INDEX IX_Payments_StripeSessionId_CourseId ON dbo.Payments(StripeSessionId,CourseId);
-- Define the Coupons table and its constraints.
IF OBJECT_ID('dbo.Coupons','U') IS NULL CREATE TABLE dbo.Coupons (
    Code nvarchar(40) NOT NULL PRIMARY KEY,
    [Percent] int NOT NULL,
    Active bit NOT NULL
);
-- Define the LessonNotes table and its constraints.
IF OBJECT_ID('dbo.LessonNotes','U') IS NULL CREATE TABLE dbo.LessonNotes (
    StudentId nvarchar(128) NOT NULL,
    LessonId int NOT NULL,
    [Text] nvarchar(max) NOT NULL,
    Bookmarked bit NOT NULL,
    PRIMARY KEY(StudentId,LessonId)
);
-- Define the CoursePosts table and its constraints.
IF OBJECT_ID('dbo.CoursePosts','U') IS NULL CREATE TABLE dbo.CoursePosts (
    Id int IDENTITY PRIMARY KEY,
    CourseId int NOT NULL,
    AuthorId nvarchar(128) NOT NULL REFERENCES dbo.AspNetUsers(Id),
    Kind nvarchar(max) NOT NULL,
    ParentId int NULL,
    [Text] nvarchar(max) NOT NULL,
    CreatedAt datetime2 NOT NULL
);
-- Define the ReviewVotes table and its constraints.
IF OBJECT_ID('dbo.ReviewVotes','U') IS NULL CREATE TABLE dbo.ReviewVotes (
    ReviewId int NOT NULL,
    StudentId nvarchar(128) NOT NULL,
    PRIMARY KEY(ReviewId,StudentId)
);
-- Define the LearningNotifications table and its constraints.
IF OBJECT_ID('dbo.LearningNotifications','U') IS NULL CREATE TABLE dbo.LearningNotifications (
    Id int IDENTITY PRIMARY KEY,
    StudentId nvarchar(128) NOT NULL,
    [Text] nvarchar(max) NOT NULL,
    [Read] bit NOT NULL,
    CreatedAt datetime2 NOT NULL
);
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
