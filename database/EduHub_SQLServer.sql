-- EduHub SQL Server schema for a NEW empty database only.
-- SQL Server Express / Developer / LocalDB. Run in SSMS as a user with CREATE DATABASE permission.
-- The application creates this same logical schema automatically using EF Core EnsureCreated.
-- This script is authored from the model and has not been executed against SQL Server here.
-- For exact provider-generated DDL see Export-SqlSchema.cmd. Do not run on a database with existing tables.
USE [master];
GO
IF DB_ID(N'EduHub') IS NULL CREATE DATABASE [EduHub];
GO
USE [EduHub];
GO
SET XACT_ABORT ON;
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 50001, 'EduHub is not empty. Do not run this script over existing data.', 1;
BEGIN TRANSACTION;
-- Define the AspNetRoles table and its constraints.
CREATE TABLE AspNetRoles(
    Id nvarchar(128) PRIMARY KEY NOT NULL,
    Name nvarchar(256),
    NormalizedName nvarchar(256),
    ConcurrencyStamp nvarchar(max)
);
-- Enforce unique values and support lookups.
CREATE UNIQUE INDEX RoleNameIndex ON AspNetRoles(NormalizedName) WHERE NormalizedName IS NOT NULL;
-- Define the AspNetUsers table and its constraints.
CREATE TABLE AspNetUsers(
    Id nvarchar(128) PRIMARY KEY NOT NULL,
    FullName nvarchar(max) NOT NULL,
    UserName nvarchar(256),
    NormalizedUserName nvarchar(256),
    Email nvarchar(256),
    NormalizedEmail nvarchar(256),
    EmailConfirmed bit NOT NULL,
    PasswordHash nvarchar(max),
    SecurityStamp nvarchar(max),
    ConcurrencyStamp nvarchar(max),
    PhoneNumber nvarchar(max),
    PhoneNumberConfirmed bit NOT NULL,
    TwoFactorEnabled bit NOT NULL,
    LockoutEnd datetimeoffset,
    LockoutEnabled bit NOT NULL,
    AccessFailedCount int NOT NULL
);
-- Add an index to support database lookups.
CREATE INDEX EmailIndex ON AspNetUsers(NormalizedEmail);
-- Enforce unique values and support lookups.
CREATE UNIQUE INDEX UserNameIndex ON AspNetUsers(NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;
-- Define the AspNetRoleClaims table and its constraints.
CREATE TABLE AspNetRoleClaims(
    Id int IDENTITY(1,1) PRIMARY KEY,
    RoleId nvarchar(128) NOT NULL REFERENCES AspNetRoles(Id) ON DELETE CASCADE,
    ClaimType nvarchar(max),
    ClaimValue nvarchar(max)
);
-- Add an index to support database lookups.
CREATE INDEX IX_AspNetRoleClaims_RoleId ON AspNetRoleClaims(RoleId);
-- Define the AspNetUserClaims table and its constraints.
CREATE TABLE AspNetUserClaims(
    Id int IDENTITY(1,1) PRIMARY KEY,
    UserId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    ClaimType nvarchar(max),
    ClaimValue nvarchar(max)
);
-- Add an index to support database lookups.
CREATE INDEX IX_AspNetUserClaims_UserId ON AspNetUserClaims(UserId);
-- Define the AspNetUserLogins table and its constraints.
CREATE TABLE AspNetUserLogins(
    LoginProvider nvarchar(128) NOT NULL,
    ProviderKey nvarchar(128) NOT NULL,
    ProviderDisplayName nvarchar(max),
    UserId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    PRIMARY KEY(LoginProvider,ProviderKey)
);
-- Add an index to support database lookups.
CREATE INDEX IX_AspNetUserLogins_UserId ON AspNetUserLogins(UserId);
-- Define the AspNetUserRoles table and its constraints.
CREATE TABLE AspNetUserRoles(
    UserId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    RoleId nvarchar(128) NOT NULL REFERENCES AspNetRoles(Id) ON DELETE CASCADE,
    PRIMARY KEY(UserId,RoleId)
);
-- Add an index to support database lookups.
CREATE INDEX IX_AspNetUserRoles_RoleId ON AspNetUserRoles(RoleId);
-- Define the AspNetUserTokens table and its constraints.
CREATE TABLE AspNetUserTokens(
    UserId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    LoginProvider nvarchar(128) NOT NULL,
    Name nvarchar(128) NOT NULL,
    [Value] nvarchar(max),
    PRIMARY KEY(UserId,LoginProvider,Name)
);
-- Define the Categories table and its constraints.
CREATE TABLE Categories(
    Id int IDENTITY(1,1) PRIMARY KEY,
    Name nvarchar(100) NOT NULL UNIQUE
);
-- Define the Courses table and its constraints.
CREATE TABLE Courses(
    Id int IDENTITY(1,1) PRIMARY KEY,
    InstructorId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
    CategoryId int NOT NULL REFERENCES Categories(Id) ON DELETE NO ACTION,
    Title nvarchar(max) NOT NULL,
    Description nvarchar(max) NOT NULL,
    Level nvarchar(max) NOT NULL,
    Price decimal(12,2) NOT NULL,
    Status nvarchar(max) NOT NULL,
    ThumbnailUrl nvarchar(max) NOT NULL,
    CreatedAt datetime2 NOT NULL
);
-- Add an index to support database lookups.
CREATE INDEX IX_Courses_InstructorId ON Courses(InstructorId);CREATE INDEX IX_Courses_CategoryId ON Courses(CategoryId);
-- Define the Sections table and its constraints.
CREATE TABLE Sections(
    Id int IDENTITY(1,1) PRIMARY KEY,
    CourseId int NOT NULL REFERENCES Courses(Id) ON DELETE CASCADE,
    Title nvarchar(max) NOT NULL,
    SortOrder int NOT NULL
);
-- Add an index to support database lookups.
CREATE INDEX IX_Sections_CourseId ON Sections(CourseId);
-- Define the Lessons table and its constraints.
CREATE TABLE Lessons(
    Id int IDENTITY(1,1) PRIMARY KEY,
    SectionId int NOT NULL REFERENCES Sections(Id) ON DELETE CASCADE,
    Title nvarchar(max) NOT NULL,
    VideoUrl nvarchar(max) NOT NULL,
    StorageKey nvarchar(max) NOT NULL,
    DurationSeconds int NOT NULL,
    SortOrder int NOT NULL
);
-- Add an index to support database lookups.
CREATE INDEX IX_Lessons_SectionId ON Lessons(SectionId);
-- Define the Enrollments table and its constraints.
CREATE TABLE Enrollments(
    Id int IDENTITY(1,1) PRIMARY KEY,
    StudentId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
    CourseId int NOT NULL REFERENCES Courses(Id) ON DELETE NO ACTION,
    EnrolledAt datetime2 NOT NULL,
    UNIQUE(StudentId,CourseId)
);
-- Add an index to support database lookups.
CREATE INDEX IX_Enrollments_CourseId ON Enrollments(CourseId);
-- Define the LessonProgress table and its constraints.
CREATE TABLE LessonProgress(
    Id int IDENTITY(1,1) PRIMARY KEY,
    EnrollmentId int NOT NULL REFERENCES Enrollments(Id) ON DELETE CASCADE,
    LessonId int NOT NULL REFERENCES Lessons(Id) ON DELETE NO ACTION,
    CompletedAt datetime2 NOT NULL,
    UNIQUE(EnrollmentId,LessonId)
);
-- Add an index to support database lookups.
CREATE INDEX IX_LessonProgress_LessonId ON LessonProgress(LessonId);
-- Define the Quizzes table and its constraints.
CREATE TABLE Quizzes(
    Id int IDENTITY(1,1) PRIMARY KEY,
    CourseId int NOT NULL UNIQUE REFERENCES Courses(Id) ON DELETE CASCADE,
    PassPercent int NOT NULL
);
-- Define the Questions table and its constraints.
CREATE TABLE Questions(
    Id int IDENTITY(1,1) PRIMARY KEY,
    QuizId int NOT NULL REFERENCES Quizzes(Id) ON DELETE CASCADE,
    [Text] nvarchar(max) NOT NULL,
    OptionA nvarchar(max) NOT NULL,
    OptionB nvarchar(max) NOT NULL,
    OptionC nvarchar(max) NOT NULL,
    OptionD nvarchar(max) NOT NULL,
    CorrectOption int NOT NULL
);
-- Add an index to support database lookups.
CREATE INDEX IX_Questions_QuizId ON Questions(QuizId);
-- Define the QuizAttempts table and its constraints.
CREATE TABLE QuizAttempts(
    Id int IDENTITY(1,1) PRIMARY KEY,
    QuizId int NOT NULL REFERENCES Quizzes(Id) ON DELETE CASCADE,
    StudentId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
    Score int NOT NULL,
    Passed bit NOT NULL,
    AttemptedAt datetime2 NOT NULL
);
-- Add an index to support database lookups.
CREATE INDEX IX_QuizAttempts_QuizId ON QuizAttempts(QuizId);CREATE INDEX IX_QuizAttempts_StudentId ON QuizAttempts(StudentId);
-- Define the Certificates table and its constraints.
CREATE TABLE Certificates(
    Id int IDENTITY(1,1) PRIMARY KEY,
    EnrollmentId int NOT NULL UNIQUE REFERENCES Enrollments(Id) ON DELETE CASCADE,
    VerificationCode nvarchar(64) NOT NULL UNIQUE,
    IssuedAt datetime2 NOT NULL
);
-- Define the Reviews table and its constraints.
CREATE TABLE Reviews(
    Id int IDENTITY(1,1) PRIMARY KEY,
    CourseId int NOT NULL REFERENCES Courses(Id) ON DELETE NO ACTION,
    StudentId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
    Rating int NOT NULL,
    Comment nvarchar(max) NOT NULL,
    UNIQUE(CourseId,StudentId)
);
-- Add an index to support database lookups.
CREATE INDEX IX_Reviews_StudentId ON Reviews(StudentId);
-- Define the Payments table and its constraints.
CREATE TABLE Payments(
    Id int IDENTITY(1,1) PRIMARY KEY,
    CourseId int NOT NULL REFERENCES Courses(Id) ON DELETE NO ACTION,
    StudentId nvarchar(128) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
    AmountCents bigint NOT NULL,
    Currency nvarchar(max) NOT NULL,
    Status nvarchar(max) NOT NULL,
    StripeSessionId nvarchar(255) NOT NULL UNIQUE,
    CreatedAt datetime2 NOT NULL
);
-- Add an index to support database lookups.
CREATE INDEX IX_Payments_CourseId ON Payments(CourseId);CREATE INDEX IX_Payments_StudentId ON Payments(StudentId);
COMMIT TRANSACTION;
GO
-- Run the .NET backend to seed sample courses and Identity accounts safely.
SELECT name FROM sys.tables ORDER BY name;
GO
