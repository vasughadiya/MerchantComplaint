-- Create database if it doesn't exist
CREATE DATABASE IF NOT EXISTS merchant_complaint_system;
USE merchant_complaint_system;

-- Create Users table
CREATE TABLE IF NOT EXISTS Users (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Email VARCHAR(255) NOT NULL UNIQUE,
    FullName VARCHAR(255) NOT NULL,
    Role VARCHAR(50) NOT NULL DEFAULT 'SupportAgent',
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL,
    LastLoginAt DATETIME NULL
);

-- Create ComplaintCategories table
CREATE TABLE IF NOT EXISTS ComplaintCategories (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(255) NOT NULL,
    Description TEXT NULL,
    SlaResponseTimeHours INT NULL,
    SlaResolutionTimeHours INT DEFAULT 24,
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL
);

-- Create Merchants table
CREATE TABLE IF NOT EXISTS Merchants (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    MerchantName VARCHAR(255) NOT NULL,
    MerchantId VARCHAR(255) NULL,
    ContactNumber VARCHAR(20) NOT NULL,
    Email VARCHAR(255) NULL,
    BusinessName VARCHAR(255) NULL,
    BusinessType VARCHAR(255) NULL,
    BusinessAddress TEXT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    LastLogin DATETIME NULL,
    IsActive BOOLEAN DEFAULT TRUE,
    Otp VARCHAR(10) NULL,
    OtpExpiry DATETIME NULL
);

-- Create DeviceOrders table (if needed)
CREATE TABLE IF NOT EXISTS DeviceOrders (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    MerchantId INT NOT NULL,
    OrderDetails TEXT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (MerchantId) REFERENCES Merchants(Id)
);

-- Create Complaints table
CREATE TABLE IF NOT EXISTS Complaints (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TicketId VARCHAR(50) NOT NULL UNIQUE,
    MerchantId INT NOT NULL,
    DeviceOrderId INT NULL,
    CategoryId INT NOT NULL,
    ShortDescription TEXT NOT NULL,
    Priority VARCHAR(20) NOT NULL DEFAULT 'Normal',
    Status VARCHAR(50) NOT NULL DEFAULT 'Open',
    AssignedToUserId INT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    ResolvedAt DATETIME NULL,
    SlaBreachTime DATETIME NULL,
    FOREIGN KEY (MerchantId) REFERENCES Merchants(Id),
    FOREIGN KEY (DeviceOrderId) REFERENCES DeviceOrders(Id),
    FOREIGN KEY (CategoryId) REFERENCES ComplaintCategories(Id),
    FOREIGN KEY (AssignedToUserId) REFERENCES Users(Id)
);

-- Create StatusUpdates table
CREATE TABLE IF NOT EXISTS StatusUpdates (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ComplaintId INT NOT NULL,
    Status VARCHAR(50) NOT NULL,
    Notes TEXT NULL,
    UpdatedByUserId INT NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id),
    FOREIGN KEY (UpdatedByUserId) REFERENCES Users(Id)
);

-- Create Attachments table
CREATE TABLE IF NOT EXISTS Attachments (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ComplaintId INT NOT NULL,
    FilePath VARCHAR(500) NOT NULL,
    FileName VARCHAR(255) NOT NULL,
    FileType VARCHAR(100) NULL,
    UploadedByMerchantId INT NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id),
    FOREIGN KEY (UploadedByMerchantId) REFERENCES Merchants(Id)
);

-- Create Feedback table
CREATE TABLE IF NOT EXISTS Feedback (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ComplaintId INT NOT NULL,
    Rating INT CHECK (Rating >= 1 AND Rating <= 5),
    Comments TEXT NULL,
    Status VARCHAR(50) DEFAULT 'Pending',
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL,
    FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id)
);

-- Create ChatMessages table
CREATE TABLE IF NOT EXISTS ChatMessages (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ComplaintId INT NOT NULL,
    SenderId INT NOT NULL,
    SenderType VARCHAR(50) NOT NULL,
    Message TEXT NOT NULL,
    IsRead BOOLEAN DEFAULT FALSE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    AttachmentUrl VARCHAR(500) NULL,
    AttachmentName VARCHAR(255) NULL,
    FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id)
);

-- Create StatusRequests table
CREATE TABLE IF NOT EXISTS StatusRequests (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ComplaintId INT NOT NULL,
    RequestedStatus VARCHAR(64) NOT NULL,
    Notes TEXT NULL,
    RequestedByUserId INT NOT NULL,
    CreatedAt DATETIME NOT NULL,
    ProcessedAt DATETIME NULL,
    ProcessedByUserId INT NULL,
    Decision VARCHAR(32) NULL,
    AdminNotes TEXT NULL,
    FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id)
);

-- Create Notifications table
CREATE TABLE IF NOT EXISTS Notifications (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    RecipientUserId INT NULL,
    RecipientRole VARCHAR(64) NULL,
    TemplateKey VARCHAR(128) NULL,
    Payload TEXT NULL,
    Status VARCHAR(32) DEFAULT 'PENDING',
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL
);

-- Create indexes for better performance
CREATE INDEX IF NOT EXISTS idx_complaints_status ON Complaints(Status);
CREATE INDEX IF NOT EXISTS idx_complaints_priority ON Complaints(Priority);
CREATE INDEX IF NOT EXISTS idx_complaints_category ON Complaints(CategoryId);
CREATE INDEX IF NOT EXISTS idx_complaints_assigned ON Complaints(AssignedToUserId);
CREATE INDEX IF NOT EXISTS idx_complaints_created ON Complaints(CreatedAt);
CREATE INDEX IF NOT EXISTS idx_feedback_rating ON Feedback(Rating);
CREATE INDEX IF NOT EXISTS idx_feedback_status ON Feedback(Status);
CREATE INDEX IF NOT EXISTS idx_chat_complaint ON ChatMessages(ComplaintId);
CREATE INDEX IF NOT EXISTS idx_chat_sender ON ChatMessages(SenderId, SenderType);
CREATE INDEX IF NOT EXISTS idx_chat_created ON ChatMessages(CreatedAt);
CREATE INDEX IF NOT EXISTS idx_notifications_recipient ON Notifications(RecipientUserId, RecipientRole);
CREATE INDEX IF NOT EXISTS idx_notifications_status ON Notifications(Status);
CREATE INDEX IF NOT EXISTS idx_notifications_template ON Notifications(TemplateKey);
CREATE INDEX IF NOT EXISTS idx_notifications_created ON Notifications(CreatedAt);

-- Insert sample data
INSERT IGNORE INTO Users (Username, Email, FullName, PasswordHash, Role) VALUES 
('admin', 'admin@example.com', 'System Admin', '$2a$11$rOzJPZz8xJr3a6k.yGMQQOoF.TXhvZDr6bBhX1CXKqP3e0J3f2ZmS', 'Admin'),
('agent1', 'agent1@example.com', 'Support Agent 1', '$2a$11$rOzJPZz8xJr3a6k.yGMQQOoF.TXhvZDr6bBhX1CXKqP3e0J3f2ZmS', 'SupportAgent');

INSERT IGNORE INTO ComplaintCategories (Name, Description, SlaResolutionTimeHours) VALUES 
('Payment Issue', 'Issues related to payments and transactions', 24),
('Device Issue', 'Hardware and device related problems', 48),
('Account Issue', 'Account access and management issues', 12),
('Billing', 'Billing and invoice related queries', 24);

INSERT IGNORE INTO Merchants (MerchantName, ContactNumber, Email, BusinessType) VALUES 
('Sample Merchant', '1234567890', 'merchant@example.com', 'Retail');