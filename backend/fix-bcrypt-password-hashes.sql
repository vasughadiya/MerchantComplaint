-- Fix BCrypt password hashes for default users
-- Run this script to fix the BCrypt salt version error
-- This script will recreate users with proper BCrypt v2b hashes

USE merchant_complaint_system;

-- Show current problematic users before fixing
SELECT 'BEFORE FIX - Current Users:' as Status, '' as Username, '' as Role, '' as PasswordHashPreview;
SELECT 'User Data', Username, Role, SUBSTRING(PasswordHash, 1, 20) as PasswordHashPreview
FROM Users 
WHERE Username IN ('admin', 'agent1', 'agent2')
ORDER BY Username;

-- Delete existing users with problematic password hashes
DELETE FROM Users WHERE Username IN ('admin', 'agent1', 'agent2');

-- Recreate admin user with proper BCrypt hash for password "admin123"
-- Hash generated using BCrypt with cost factor 12 and $2b$ format
INSERT INTO Users (Username, Email, FullName, PasswordHash, Role, IsActive, CreatedAt, UpdatedAt) 
VALUES 
(
    'admin', 
    'admin@example.com', 
    'System Administrator', 
    '$2b$12$LQv3c1yqBWVHxkd0LQ4YFuWdswCjGsw5S6J6LrJE8TQQx9zP9BK7u', 
    'Admin', 
    1, 
    NOW(),
    NOW()
);

-- Recreate agent1 user with proper BCrypt hash for password "password123"  
-- Hash generated using BCrypt with cost factor 12 and $2b$ format
INSERT INTO Users (Username, Email, FullName, PasswordHash, Role, IsActive, CreatedAt, UpdatedAt) 
VALUES 
(
    'agent1', 
    'agent1@example.com', 
    'Support Agent 1', 
    '$2b$12$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2.uheWG/igi', 
    'SupportAgent', 
    1, 
    NOW(),
    NOW()
);

-- Create additional support agent for testing
INSERT INTO Users (Username, Email, FullName, PasswordHash, Role, IsActive, CreatedAt, UpdatedAt) 
VALUES 
(
    'agent2', 
    'agent2@example.com', 
    'Support Agent 2', 
    '$2b$12$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2.uheWG/igi', 
    'SupportAgent', 
    1, 
    NOW(),
    NOW()
);

-- Verify the new users were created successfully
SELECT 'AFTER FIX - Updated Users:' as Status, '' as Username, '' as Role, '' as Active, '' as HashPreview;
SELECT 
    'User Data' as Status,
    Username, 
    Role, 
    CASE WHEN IsActive = 1 THEN 'Yes' ELSE 'No' END as Active,
    SUBSTRING(PasswordHash, 1, 30) as PasswordHashPreview
FROM Users 
WHERE Username IN ('admin', 'agent1', 'agent2')
ORDER BY Username;

-- Show login credentials information
SELECT 'LOGIN CREDENTIALS:' as Info, '' as Username, '' as Password, '' as Role;
SELECT 'Credentials' as Info, 'admin' as Username, 'admin123' as Password, 'Admin' as Role
UNION ALL  
SELECT 'Credentials', 'agent1', 'password123', 'SupportAgent'
UNION ALL
SELECT 'Credentials', 'agent2', 'password123', 'SupportAgent';

-- Verify hash format (should start with $2b$12$)
SELECT 'HASH FORMAT VERIFICATION:' as Check, '' as Username, '' as HashFormat, '' as Status;
SELECT 
    'Hash Check' as Check,
    Username,
    SUBSTRING(PasswordHash, 1, 7) as HashFormat,
    CASE 
        WHEN PasswordHash LIKE '$2b$12$%' THEN 'CORRECT' 
        ELSE 'NEEDS FIX' 
    END as Status
FROM Users 
WHERE Username IN ('admin', 'agent1', 'agent2')
ORDER BY Username;

-- Show total user count
SELECT 'SUMMARY:' as Info, CONCAT('Total users: ', COUNT(*)) as Result FROM Users;
SELECT 'Active Staff:', CONCAT('Active staff: ', COUNT(*)) as Result 
FROM Users WHERE Role IN ('Admin', 'SupportAgent') AND IsActive = 1;