# Merchant Complaint System - Setup Guide

## ?? Quick Start

### 1. Start the API Backend
- Open Visual Studio
- Open the solution file
- Press F5 to run the API project
- API will run on `http://localhost:5000`

### 2. Access Frontend Applications

#### Admin Panel
- Navigate to: `..\admin-frontend\public\`
- Open command prompt in that directory
- Run: `python -m http.server 8878`
- Access: `http://localhost:8878/login.html`
- Login: admin / admin123

#### Staff Panel  
- Navigate to: `..\staff-frontend\public\`
- Open command prompt in that directory
- Run: `python -m http.server 8880`
- Access: `http://localhost:8880/login.html`
- Login: agent1 / password123

#### Merchant Panel
- Navigate to: `..\merchant-frontend\public\`
- Open command prompt in that directory
- Run: `python -m http.server 8879`
- Access: `http://localhost:8879/login.html`
- Login: OTP-based (use any 10-digit phone number)

## ?? Prerequisites
- .NET 9 SDK
- Python 3.x
- MySQL Database
- Visual Studio or VS Code

## ?? Configuration
- Update connection string in `appsettings.json`
- Ensure MySQL server is running
- Database will be created automatically on first run

## ?? API Documentation
- Access Swagger UI: `http://localhost:5000/swagger`
- Health check: `http://localhost:5000/api/health`

That's it! Your project is now clean and ready to run normally.