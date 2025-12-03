-- UpdateSchema.sql - minimal safe updates

-- Ensure all merchant profile fields exist
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS Email VARCHAR(255) NULL;
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS BusinessName VARCHAR(255) NULL;
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS BusinessType VARCHAR(255) NULL;
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS BusinessAddress TEXT NULL;

-- Ensure DeviceOrders table exists for foreign key relationships
CREATE TABLE IF NOT EXISTS DeviceOrders (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    MerchantId INT NOT NULL,
    DeviceOrderId VARCHAR(255) NOT NULL,
    DeviceType VARCHAR(100) NULL,
    SerialNumber VARCHAR(255) NULL,
    InstallationDate DATETIME NULL,
    Status VARCHAR(50) DEFAULT 'Active',
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (MerchantId) REFERENCES Merchants(Id),
    UNIQUE INDEX unique_merchant_device (MerchantId, DeviceOrderId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Add StatusRequests table if it does not exist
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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Add Notifications table
CREATE TABLE IF NOT EXISTS Notifications (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    RecipientUserId INT NULL,
    RecipientRole VARCHAR(64) NULL,
    TemplateKey VARCHAR(128) NULL,
    Payload TEXT NULL,
    Status VARCHAR(32) DEFAULT 'PENDING',
    CreatedAt DATETIME NOT NULL,
    UpdatedAt DATETIME NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Add UpdatedAt column to Notifications table if it doesn't exist
ALTER TABLE Notifications ADD COLUMN IF NOT EXISTS UpdatedAt DATETIME NULL;

-- Add ChatMessages table
CREATE TABLE IF NOT EXISTS ChatMessages (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ComplaintId INT NOT NULL,
    SenderId INT NOT NULL,
    SenderType VARCHAR(50) NOT NULL,
    Message TEXT NOT NULL,
    IsRead BOOLEAN DEFAULT FALSE,
    CreatedAt DATETIME NOT NULL,
    AttachmentUrl VARCHAR(500) NULL,
    AttachmentName VARCHAR(255) NULL,
    FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id),
    INDEX idx_chat_complaint (ComplaintId),
    INDEX idx_chat_sender (SenderId, SenderType),
    INDEX idx_chat_created (CreatedAt)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Ensure DeviceOrderId foreign key constraint exists in Complaints table
-- This is safe as it only adds the constraint if it doesn't exist
-- ALTER TABLE Complaints ADD CONSTRAINT fk_complaints_device_orders 
-- FOREIGN KEY (DeviceOrderId) REFERENCES DeviceOrders(Id) ON DELETE SET NULL;