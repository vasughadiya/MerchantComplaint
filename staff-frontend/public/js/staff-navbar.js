// Staff Navigation Bar Component
// Auto-injects navigation and handles authentication

(function () {
    'use strict';

    // API Configuration
    function getApiBaseUrl() {
        if (window.location.port === '8880' || window.location.port === '8881' || window.location.port === '8882') {
            return 'http://localhost:5000';
        }
        return window.API_BASE_URL || 'http://localhost:5000';
    }

    const API_BASE = getApiBaseUrl();

    // Navigation HTML Template
    const navbarHTML = `
    <nav class="navbar navbar-expand-lg navbar-dark bg-dark">
      <div class="container-fluid">
        <a class="navbar-brand" href="index.html">
          <i class="bi bi-headset me-2"></i>Staff Panel
        </a>
        <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#staffNavbar">
          <span class="navbar-toggler-icon"></span>
        </button>
        <div class="collapse navbar-collapse" id="staffNavbar">
          <ul class="navbar-nav me-auto mb-2 mb-lg-0">
            <li class="nav-item">
              <a class="nav-link" href="dashboard.html">
                <i class="bi bi-speedometer2 me-1"></i>Dashboard
              </a>
            </li>
            <li class="nav-item">
              <a class="nav-link" href="tickets.html">
                <i class="bi bi-ticket-detailed me-1"></i>My Tickets
              </a>
            </li>
            <li class="nav-item">
              <a class="nav-link" href="chat.html">
                <i class="bi bi-chat-dots me-1"></i>Chat
              </a>
            </li>
          </ul>
          <ul class="navbar-nav ms-auto">
            <li class="nav-item">
              <a class="nav-link position-relative" href="notifications.html">
                <i class="bi bi-bell me-1"></i>Notifications
                <span id="notificationBadge" class="position-absolute top-0 start-100 translate-middle badge rounded-pill bg-danger" style="display: none; font-size: 0.65rem;">
                  0
                </span>
              </a>
            </li>
            <li class="nav-item dropdown">
              <a class="nav-link dropdown-toggle" href="#" id="userDropdown" role="button" data-bs-toggle="dropdown">
                <i class="bi bi-person-circle me-1"></i>
                <span id="staffUsername">Staff</span>
              </a>
              <ul class="dropdown-menu dropdown-menu-end">
                <li><a class="dropdown-item" href="profile.html">
                  <i class="bi bi-person me-2"></i>Profile
                </a></li>
                <li><hr class="dropdown-divider"></li>
                <li><a class="dropdown-item" href="#" id="logoutBtn">
                  <i class="bi bi-box-arrow-right me-2"></i>Logout
                </a></li>
              </ul>
            </li>
          </ul>
        </div>
      </div>
    </nav>
  `;

    // Initialize Navbar
    function initNavbar() {
        // Check authentication
        const token = localStorage.getItem('staffJwtToken');
        if (!token && !isPublicPage()) {
            window.location.href = 'login.html';
            return;
        }

        // Inject navbar HTML
        const navbarContainer = document.createElement('div');
        navbarContainer.innerHTML = navbarHTML;
        document.body.insertBefore(navbarContainer.firstElementChild, document.body.firstChild);

        // Setup event listeners
        setupEventListeners();

        // Load user profile
        loadUserProfile();

        // Load notification count
        loadUnreadNotificationCount();

        // Set active nav item
        setActiveNavItem();

        // Setup notification polling (every 30 seconds)
        setInterval(loadUnreadNotificationCount, 30000);
    }

    // Check if current page is public (login/signup)
    function isPublicPage() {
        const publicPages = ['login.html', 'signup.html', 'index.html', 'account-deactivated.html'];
        const currentPage = window.location.pathname.split('/').pop();
        return publicPages.includes(currentPage);
    }

    // Setup Event Listeners
    function setupEventListeners() {
        const logoutBtn = document.getElementById('logoutBtn');
        if (logoutBtn) {
            logoutBtn.addEventListener('click', handleLogout);
        }
    }

    // Load User Profile
    async function loadUserProfile() {
        try {
            const token = localStorage.getItem('staffJwtToken');
            if (!token) return;

            const response = await fetch(`${API_BASE}/api/staff/profile`, {
                headers: {
                    'Authorization': `Bearer ${token}`,
                    'Content-Type': 'application/json'
                }
            });

            if (response.ok) {
                const user = await response.json();
                const usernameElement = document.getElementById('staffUsername');
                if (usernameElement) {
                    usernameElement.textContent = user.Username || user.FullName || 'Staff';
                }
            } else if (response.status === 401) {
                // Token expired or invalid
                handleLogout();
            }
        } catch (error) {
            console.error('Error loading user profile:', error);
        }
    }

    // FIXED: Load Unread Notification Count - Use same endpoint as admin/merchant
    async function loadUnreadNotificationCount() {
        try {
            const token = localStorage.getItem('staffJwtToken');
            if (!token) return;

            // FIXED: Use the general notifications endpoint, not staff-specific
            const response = await fetch(`${API_BASE}/api/notifications/unread-count`, {
                headers: {
                    'Authorization': `Bearer ${token}`,
                    'Content-Type': 'application/json'
                }
            });

            if (response.ok) {
                const data = await response.json();
                updateNotificationBadge(data.unread || 0);
            } else if (response.status === 401) {
                // Token expired
                console.log('Session expired, redirecting to login');
                handleLogout();
            } else {
                console.log('Failed to load notification count:', response.status, response.statusText);
            }
        } catch (error) {
            console.error('Error loading unread notification count:', error);
        }
    }

    // Update Notification Badge
    function updateNotificationBadge(count) {
        const badge = document.getElementById('notificationBadge');
        if (!badge) return;

        if (count > 0) {
            badge.textContent = count > 99 ? '99+' : count;
            badge.style.display = 'inline-block';

            // Add pulse animation for new notifications
            badge.classList.add('pulse-animation');
            setTimeout(() => {
                badge.classList.remove('pulse-animation');
            }, 1000);
        } else {
            badge.style.display = 'none';
        }

        // Store count globally for other scripts to use
        window.staffNotificationCount = count;
    }

    // Handle Logout
    async function handleLogout(e) {
        if (e) e.preventDefault();

        try {
            const token = localStorage.getItem('staffJwtToken');

            // Call logout endpoint (optional, for audit logging)
            if (token) {
                await fetch(`${API_BASE}/api/staff/logout`, {
                    method: 'POST',
                    headers: {
                        'Authorization': `Bearer ${token}`,
                        'Content-Type': 'application/json'
                    }
                }).catch(() => {
                    // Ignore errors, logout anyway
                });
            }
        } catch (error) {
            console.error('Error during logout:', error);
        } finally {
            // Clear local storage
            localStorage.removeItem('staffJwtToken');
            localStorage.removeItem('staffUsername');

            // Redirect to login
            window.location.href = 'login.html';
        }
    }

    // Set Active Navigation Item
    function setActiveNavItem() {
        const currentPage = window.location.pathname.split('/').pop();
        const navLinks = document.querySelectorAll('.navbar-nav .nav-link');

        navLinks.forEach(link => {
            const href = link.getAttribute('href');
            if (href === currentPage) {
                link.classList.add('active');
            } else {
                link.classList.remove('active');
            }
        });
    }

    // Add CSS for badge animation
    const style = document.createElement('style');
    style.textContent = `
    @keyframes pulse {
      0% { transform: scale(1) translate(-50%, -50%); }
      50% { transform: scale(1.2) translate(-50%, -50%); }
      100% { transform: scale(1) translate(-50%, -50%); }
    }
    
    .pulse-animation {
      animation: pulse 0.5s ease-in-out 2;
    }
    
    #notificationBadge {
      left: 75% !important;
      top: 25% !important;
    }
    
    .navbar-dark .navbar-nav .nav-link.active {
      color: #10b981 !important;
      font-weight: 600;
    }
  `;
    document.head.appendChild(style);

    // Initialize when DOM is ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initNavbar);
    } else {
        initNavbar();
    }

    // Export functions for external use
    window.staffNavbar = {
        refreshNotificationCount: loadUnreadNotificationCount,
        updateNotificationBadge: updateNotificationBadge,
        logout: handleLogout
    };

    // ADDED: Debug logging
    console.log('🎯 Staff navbar loaded');

})();