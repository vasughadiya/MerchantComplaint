# Staff Frontend Setup Guide

## Issue: "Not allowed to load local resource" Error

This error occurs because browsers block direct access to local files for security reasons. You need to serve the files through a web server.

## Quick Solutions

### Option 1: Python HTTP Server (Recommended)

1. **Navigate to staff-frontend directory:**
   ```bash
   cd ..\staff-frontend\public
   ```

2. **Start Python HTTP Server:**
   ```bash
   # Python 3
   python -m http.server 8880

   # Or Python 2
   python -m SimpleHTTPServer 8880
   ```

3. **Access the application:**
   - Open browser and go to: `http://localhost:8880`
   - Staff Login: `http://localhost:8880/login.html`
   - Dashboard: `http://localhost:8880/dashboard.html`

### Option 2: Node.js HTTP Server

1. **Install http-server globally:**
   ```bash
   npm install -g http-server
   ```

2. **Navigate to staff-frontend directory:**
   ```bash
   cd ..\staff-frontend\public
   ```

3. **Start server:**
   ```bash
   http-server -p 8880 --cors
   ```

4. **Access at:** `http://localhost:8880`

### Option 3: Live Server (VS Code Extension)

1. **Install Live Server extension in VS Code**
2. **Right-click on `index.html` or `login.html`**
3. **Select "Open with Live Server"**

### Option 4: IIS Express (Windows)

1. **Navigate to staff-frontend directory**
2. **Run:**
   ```bash
   "C:\Program Files\IIS Express\iisexpress.exe" /path:"..\staff-frontend\public" /port:8880
   ```

## Current API Configuration

- **Backend API**: `http://localhost:5000`
- **Staff Frontend**: `http://localhost:8880` (recommended)
- **Admin Frontend**: `http://localhost:8881`
- **Merchant Frontend**: `http://localhost:8882`

## Staff Login Credentials

- **Username**: `agent1`
- **Password**: `password123`

Or create new staff via signup page (requires admin approval).

## Testing the Setup

1. **Start Backend API** (Visual Studio - F5)
2. **Start Staff Frontend** (one of the options above)
3. **Navigate to:** `http://localhost:8880/login.html`
4. **Login with credentials**
5. **Dashboard should load at:** `http://localhost:8880/dashboard.html`

## Troubleshooting

### If dashboard.html is missing:
The file might be missing from the public directory. Use the file creation tools to recreate it.

### If CORS errors occur:
Make sure the API is running and configured for CORS in `Program.cs`.

### If authentication fails:
Check that the staff user exists and is active in the database.

## File Structure
```
staff-frontend/
??? public/
?   ??? css/
?   ?   ??? dark-theme.css
?   ??? index.html
?   ??? login.html
?   ??? signup.html  
?   ??? dashboard.html      ? Should exist
?   ??? tickets.html
?   ??? ticket-detail.html
?   ??? profile.html
?   ??? notifications.html
?   ??? chat.html
??? README.md
```