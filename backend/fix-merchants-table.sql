-- Manual fix for missing Merchants table columns
-- Run this directly in your MySQL database

USE merchant_complaint_system;

-- Add missing columns to Merchants table
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS Email VARCHAR(255) NULL;
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS BusinessName VARCHAR(255) NULL;
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS BusinessAddress TEXT NULL;
ALTER TABLE Merchants ADD COLUMN IF NOT EXISTS BusinessType VARCHAR(255) NULL;

-- Verify the columns were added
DESCRIBE Merchants;