/*
======================================================
 StudentRegistrationDB - Full Database Script
 SQL Server 2022
======================================================
*/
IF DB_ID('StudentRegistrationDB') IS NOT NULL
BEGIN
    ALTER DATABASE StudentRegistrationDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE StudentRegistrationDB;
END
GO

CREATE DATABASE StudentRegistrationDB;
GO

USE StudentRegistrationDB;
GO

------------------------------------------------------
-- Table: Students
------------------------------------------------------
IF OBJECT_ID('dbo.Students', 'U') IS NOT NULL
    DROP TABLE dbo.Students;
GO

CREATE TABLE dbo.Students
(
    Id              INT IDENTITY(1,1) NOT NULL,
    StudentID       VARCHAR(20)   NOT NULL,          -- Auto generated e.g. STU2026000001
    FullName        NVARCHAR(150) NOT NULL,
    Email           VARCHAR(150)  NOT NULL,
    EmailVerified   BIT           NOT NULL DEFAULT(0),
    OTP             VARCHAR(6)    NULL,
    OTPGeneratedOn  DATETIME      NULL,               -- used to enforce 5 minute expiry
    MobileNumber    VARCHAR(25)   NOT NULL,
    Country         NVARCHAR(100) NOT NULL,
    State           NVARCHAR(100) NOT NULL,
    District        NVARCHAR(100) NOT NULL,
    Address         NVARCHAR(400) NULL,
    Gender          VARCHAR(10)   NOT NULL,
    DOB             DATE          NOT NULL,
    Course          NVARCHAR(100) NOT NULL,
    Semester        VARCHAR(10)   NOT NULL,
    PhotoPath       NVARCHAR(300) NULL,
    RegistrationDate DATETIME     NOT NULL DEFAULT(GETDATE()),

    CONSTRAINT PK_Students PRIMARY KEY CLUSTERED (Id ASC),
    CONSTRAINT UQ_Students_StudentID UNIQUE (StudentID),
    CONSTRAINT UQ_Students_Email UNIQUE (Email),
    CONSTRAINT UQ_Students_Mobile UNIQUE (MobileNumber),
    CONSTRAINT CK_Students_Gender CHECK (Gender IN ('Male','Female','Other')),
    CONSTRAINT CK_Students_DOB CHECK (DOB <= DATEADD(YEAR,-10,GETDATE()))
);
GO

------------------------------------------------------
-- Indexes
------------------------------------------------------
CREATE NONCLUSTERED INDEX IX_Students_Country_State_District
    ON dbo.Students (Country, State, District);
GO

CREATE NONCLUSTERED INDEX IX_Students_Course_Semester
    ON dbo.Students (Course, Semester);
GO

CREATE NONCLUSTERED INDEX IX_Students_RegistrationDate
    ON dbo.Students (RegistrationDate DESC);
GO

CREATE NONCLUSTERED INDEX IX_Students_FullName
    ON dbo.Students (FullName);
GO

------------------------------------------------------
-- Sample Data (50 records)
------------------------------------------------------
DECLARE @i INT = 1;
DECLARE @Countries TABLE (Country NVARCHAR(100), State NVARCHAR(100), District NVARCHAR(100));
INSERT INTO @Countries VALUES
 (N'India', N'Maharashtra', N'Kolhapur'),
 (N'India', N'Maharashtra', N'Pune'),
 (N'India', N'Karnataka', N'Bengaluru Urban'),
 (N'USA', N'California', N'Los Angeles County'),
 (N'USA', N'Texas', N'Harris County'),
 (N'Canada', N'Ontario', N'Toronto'),
 (N'Australia', N'New South Wales', N'Sydney'),
 (N'UK', N'England', N'Greater London');

DECLARE @Courses TABLE (Course NVARCHAR(100));
INSERT INTO @Courses VALUES (N'B.Tech Computer Science'),(N'B.Tech Mechanical'),(N'BCA'),(N'MCA'),(N'B.Sc Physics'),(N'MBA');

DECLARE @FirstNames TABLE (Nm NVARCHAR(50));
INSERT INTO @FirstNames VALUES (N'Aarav'),(N'Vivaan'),(N'Aditya'),(N'Isha'),(N'Ananya'),(N'Riya'),
 (N'John'),(N'Emma'),(N'Liam'),(N'Olivia'),(N'Noah'),(N'Sophia'),(N'Ethan'),(N'Mia'),(N'James'),
 (N'Ava'),(N'Lucas'),(N'Grace'),(N'Henry'),(N'Chloe');

DECLARE @LastNames TABLE (Nm NVARCHAR(50));
INSERT INTO @LastNames VALUES (N'Sharma'),(N'Verma'),(N'Patel'),(N'Kulkarni'),(N'Deshmukh'),
 (N'Smith'),(N'Johnson'),(N'Brown'),(N'Taylor'),(N'Wilson');

WHILE @i <= 50
BEGIN
    DECLARE @fn NVARCHAR(50), @ln NVARCHAR(50), @country NVARCHAR(100), @state NVARCHAR(100), @district NVARCHAR(100), @course NVARCHAR(100);

    SELECT TOP 1 @fn = Nm FROM @FirstNames ORDER BY NEWID();
    SELECT TOP 1 @ln = Nm FROM @LastNames ORDER BY NEWID();
    SELECT TOP 1 @country = Country, @state = State, @district = District FROM @Countries ORDER BY NEWID();
    SELECT TOP 1 @course = Course FROM @Courses ORDER BY NEWID();

    INSERT INTO dbo.Students
        (StudentID, FullName, Email, EmailVerified, MobileNumber, Country, State, District,
         Address, Gender, DOB, Course, Semester, PhotoPath, RegistrationDate)
    VALUES
        ('STU2026' + RIGHT('000000' + CAST(@i AS VARCHAR(6)), 6),
         @fn + N' ' + @ln,
         LOWER(@fn) + '.' + LOWER(@ln) + CAST(@i AS VARCHAR(3)) + '@example.com',
         1,
         '9' + RIGHT('000000000' + CAST(ABS(CHECKSUM(NEWID())) % 1000000000 AS VARCHAR(10)), 9),
         @country, @state, @district,
         N'Sample Address Line ' + CAST(@i AS NVARCHAR(5)),
         CASE WHEN @i % 3 = 0 THEN 'Female' WHEN @i % 3 = 1 THEN 'Male' ELSE 'Other' END,
         DATEADD(YEAR, -20 - (@i % 5), GETDATE()),
         @course,
         CAST(((@i % 8) + 1) AS VARCHAR(2)),
         NULL,
         DATEADD(DAY, -@i, GETDATE())
        );

    SET @i = @i + 1;
END
GO

SELECT COUNT(*) AS TotalStudents FROM dbo.Students;
GO
