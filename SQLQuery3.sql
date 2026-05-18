ALTER TABLE Users
ADD Department NVARCHAR(100) NULL,
    Position NVARCHAR(100) NULL,
    StaffHiredDate DATETIME NULL;

    DELETE FROM Users WHERE Role = 'Admin'