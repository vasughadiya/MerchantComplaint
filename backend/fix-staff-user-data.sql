-- Check current user data
SELECT Id, Username, FullName, Email, Role, IsActive, CreatedAt, LastLoginAt 
FROM Users 
ORDER BY Id;

-- Fix any users with missing data
UPDATE Users 
SET 
    FullName = CASE 
        WHEN FullName IS NULL OR FullName = '' THEN CONCAT(Username, ' (Staff)')
        ELSE FullName 
    END,
    Email = CASE 
        WHEN Email IS NULL OR Email = '' THEN CONCAT(Username, '@staff.local')
        ELSE Email 
    END,
    Role = CASE 
        WHEN Role IS NULL OR Role = '' THEN 'SupportAgent'
        ELSE Role 
    END,
    IsActive = 1,
    UpdatedAt = NOW()
WHERE 
    FullName IS NULL OR FullName = '' OR
    Email IS NULL OR Email = '' OR
    Role IS NULL OR Role = '' OR
    IsActive = 0;

-- Verify the fixes
SELECT Id, Username, FullName, Email, Role, IsActive, CreatedAt, LastLoginAt 
FROM Users 
ORDER BY Id;

-- Create test users if they don't exist
INSERT IGNORE INTO Users (Username, FullName, Email, PasswordHash, Role, IsActive, CreatedAt)
VALUES 
('admin', 'System Administrator', 'admin@staff.local', '$2a$11$rLT1zfl8M6Rgj4TLQxuOa.EZdEdQfR9SOYnWEMOY8oNFARLR0FaQu', 'Admin', 1, NOW()),
('agent1', 'Support Agent 1', 'agent1@staff.local', '$2a$11$rLT1zfl8M6Rgj4TLQxuOa.EZdEdQfR9SOYnWEMOY8oNFARLR0FaQu', 'SupportAgent', 1, NOW());

-- Final verification
SELECT 'User Count' as Info, COUNT(*) as Value FROM Users
UNION ALL
SELECT 'Active Users', COUNT(*) FROM Users WHERE IsActive = 1
UNION ALL  
SELECT 'Admin Users', COUNT(*) FROM Users WHERE Role = 'Admin'
UNION ALL
SELECT 'Support Agents', COUNT(*) FROM Users WHERE Role = 'SupportAgent';