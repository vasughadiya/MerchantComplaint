/**
 * Admin Navbar Loader - Works with file:// protocol
 */

const NAVBAR_HTML = `<nav class="navbar navbar-expand-lg"><div class="container-fluid px-4"><a class="navbar-brand" href="admin-dashboard.html"><div class="brand-icon"><i class="bi bi-shield-lock-fill"></i></div><span>Admin Portal</span></a><button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#navbarNav"><span class="navbar-toggler-icon"></span></button><div class="collapse navbar-collapse" id="navbarNav"><ul class="navbar-nav me-auto"><li class="nav-item"><a class="nav-link" href="admin-dashboard.html" data-page="admin-dashboard"><i class="bi bi-speedometer2 me-1"></i>Dashboard</a></li><li class="nav-item"><a class="nav-link" href="users-merchants.html" data-page="users-merchants"><i class="bi bi-people me-1"></i>Users & Merchants</a></li><li class="nav-item"><a class="nav-link" href="status-requests.html" data-page="status-requests"><i class="bi bi-clock-history me-1"></i>Status Requests</a></li></ul><ul class="navbar-nav align-items-center gap-2"><li class="nav-item"><a id="notifBtn" href="notifications.html" class="btn btn-notif"><i class="bi bi-bell"></i><span id="adminNotifCount" class="notif-badge d-none">0</span></a></li><li class="nav-item dropdown user-menu"><button class="btn dropdown-toggle" type="button" data-bs-toggle="dropdown"><i class="bi bi-person-circle me-2"></i><span id="adminName">Admin</span></button><ul class="dropdown-menu dropdown-menu-end"><li><a class="dropdown-item" href="users-merchants.html"><i class="bi bi-people me-2"></i>Manage Users</a></li><li><a class="dropdown-item" href="staff-management.html"><i class="bi bi-person-badge me-2"></i>Staff Management</a></li><li><hr class="dropdown-divider"></li><li><a class="dropdown-item" href="#" onclick="logout()"><i class="bi bi-box-arrow-right me-2"></i>Logout</a></li></ul></li></ul></div></div></nav>`;

function loadAdminNavbar() {
    try {
        const token = localStorage.getItem('adminJwtToken');
        if (!token) {
            window.location.href = 'index.html';
            return;
        }
        const navbarContainer = document.createElement('div');
        navbarContainer.innerHTML = NAVBAR_HTML;
        document.body.insertBefore(navbarContainer.firstElementChild, document.body.firstChild);
        setActiveNavLink();
        loadAdminProfile();
        if (window.location.protocol.startsWith('http')) {
            pollNotifications();
        }
        console.log('? Navbar loaded');
    } catch (error) {
        console.error('? Navbar error:', error);
    }
}

function setActiveNavLink() {
    const currentPage = window.location.pathname.split('/').pop().replace('.html', '');
    document.querySelectorAll('.nav-link[data-page]').forEach(link => {
        const linkPage = link.getAttribute('data-page');
        if (linkPage === currentPage || (currentPage === '' && linkPage === 'admin-dashboard')) {
            link.classList.add('active');
        } else {
            link.classList.remove('active');
        }
    });
}

async function loadAdminProfile() {
    try {
        const API_BASE = window.API_BASE_URL || 'http://localhost:5000';
        const token = localStorage.getItem('adminJwtToken');
        const response = await fetch(`${API_BASE}/api/admin/profile`, {
            headers: { 'Authorization': `Bearer ${token}`, 'Content-Type': 'application/json' }
        });
        if (response.ok) {
            const profile = await response.json();
            const adminNameEl = document.getElementById('adminName');
            if (adminNameEl) {
                adminNameEl.textContent = profile.fullName || profile.username || 'Admin';
            }
        }
    } catch (error) {
        console.warn('Profile load failed:', error);
    }
}

async function pollNotifications() {
    try {
        const API_BASE = window.API_BASE_URL || 'http://localhost:5000';
        const token = localStorage.getItem('adminJwtToken');
        const response = await fetch(`${API_BASE}/api/notifications`, {
            headers: { 'Authorization': `Bearer ${token}`, 'Content-Type': 'application/json' }
        });
        if (response.ok) {
            const notifications = await response.json();
            const unreadCount = (notifications || []).filter(n => n.status === 'PENDING').length;
            const badgeEl = document.getElementById('adminNotifCount');
            if (badgeEl) {
                if (unreadCount > 0) {
                    badgeEl.textContent = unreadCount;
                    badgeEl.classList.remove('d-none');
                } else {
                    badgeEl.classList.add('d-none');
                }
            }
        }
    } catch (error) {
        console.warn('Notifications failed:', error);
    }
    setTimeout(pollNotifications, 20000);
}

function logout() {
    localStorage.removeItem('adminJwtToken');
    window.location.href = 'index.html';
}

window.logout = logout;

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', loadAdminNavbar);
} else {
    loadAdminNavbar();
}