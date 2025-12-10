/**
 * admin-navbar.js — role-aware navbar loader (final)
 * - Inserts navbar robustly
 * - Detects token role and orders profile/notifications candidates to minimize 404s
 * - Tries admin -> staff -> profile (for Admin), or staff -> admin -> profile (for SupportAgent)
 * - Quiet fallback behavior
 */

const NAVBAR_HTML = `<nav class="navbar navbar-expand-lg">
    <div class="container-fluid px-4">
        <a class="navbar-brand" href="admin-dashboard.html">
            <div class="brand-icon">
                <i class="bi bi-shield-lock-fill"></i>
            </div>
            <span>Admin Portal</span>
        </a>

        <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#navbarNav">
            <span class="navbar-toggler-icon"></span>
        </button>

        <div class="collapse navbar-collapse" id="navbarNav">

            <ul class="navbar-nav me-auto">
                <li class="nav-item">
                    <a class="nav-link" href="admin-dashboard.html" data-page="admin-dashboard">
                        <i class="bi bi-speedometer2 me-1"></i>Dashboard
                    </a>
                </li>

                <li class="nav-item">
                    <a class="nav-link" href="users-merchants.html" data-page="users-merchants">
                        <i class="bi bi-people me-1"></i>Users & Merchants
                    </a>
                </li>

                <li class="nav-item">
                    <a class="nav-link" href="status-requests.html" data-page="status-requests">
                        <i class="bi bi-clock-history me-1"></i>Status Requests
                    </a>
                </li>
            </ul>

            <ul class="navbar-nav align-items-center gap-2">
                <li class="nav-item">
                    <a id="notifBtn" href="notifications.html" class="btn btn-notif">
                        <i class="bi bi-bell"></i>
                        <span id="adminNotifCount" class="notif-badge d-none">0</span>
                    </a>
                </li>

                <li class="nav-item dropdown user-menu">
                    <button class="btn dropdown-toggle" type="button" data-bs-toggle="dropdown">
                        <i class="bi bi-person-circle me-2"></i>
                        <span id="adminName">Admin</span>
                    </button>

                    <ul class="dropdown-menu dropdown-menu-end">
                        <li>
                            <a class="dropdown-item" href="users-merchants.html">
                                <i class="bi bi-people me-2"></i>Manage Users
                            </a>
                        </li>

                        <li>
                            <a class="dropdown-item" href="status-requests.html">
                                <i class="bi bi-clock-history me-2"></i>Status Requests
                            </a>
                        </li>

                        <li><hr class="dropdown-divider"></li>

                        <li>
                            <a class="dropdown-item" href="#" onclick="logout()">
                                <i class="bi bi-box-arrow-right me-2"></i>Logout
                            </a>
                        </li>
                    </ul>

                </li>
            </ul>

        </div>
    </div>
</nav>`;

function getApiBase() {
    return window.API_BASE_URL || (location.port === '8880' || location.port === '8881' ? location.origin : 'http://localhost:5000');
}

/* ---------- DOM insertion & init ---------- */
function loadAdminNavbar() {
    try {
        // Accept either adminJwtToken or staffJwtToken (fallback)
        const token = localStorage.getItem('adminJwtToken') || localStorage.getItem('staffJwtToken');
        if (!token) {
            // No token — redirect to login
            window.location.href = 'index.html';
            return;
        }

        // Insert navbar safely
        document.body.insertAdjacentHTML('afterbegin', NAVBAR_HTML);

        setActiveNavLink();
        loadAdminProfile(); // role-aware
        if (window.location.protocol.startsWith('http')) pollNotifications();

        console.log('✅ Navbar loaded');
    } catch (err) {
        console.error('❌ Navbar error:', err);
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

/* ---------- JWT helpers ---------- */
function parseJwt(jwt) {
    try {
        const payloadBase64 = jwt.split('.')[1];
        const base64 = payloadBase64.replace(/-/g, '+').replace(/_/g, '/');
        const json = atob(base64);
        return JSON.parse(decodeURIComponent(escape(json)));
    } catch {
        return null;
    }
}
function getTokenRole(token) {
    const p = parseJwt(token);
    if (!p) return null;
    // normalize role(s)
    if (p.role) return p.role;
    if (Array.isArray(p.roles) && p.roles.length) return p.roles[0];
    if (typeof p.roles === 'string') return p.roles;
    return p['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || null;
}

/* ---------- PROFILE loader (role-aware, staff tried early) ---------- */
async function loadAdminProfile() {
    const API_BASE = getApiBase();
    const token = localStorage.getItem('adminJwtToken') || localStorage.getItem('staffJwtToken');
    if (!token) return;

    const role = getTokenRole(token);
    const isSupport = role && String(role).toLowerCase().includes('support');
    const isAdmin = role && String(role).toLowerCase().includes('admin');

    // Order candidates to reduce 404s:
    // - If Admin token: try admin -> staff -> profile
    // - If Support token: try staff -> admin -> profile
    // - If role unknown: try staff -> admin -> profile (favor staff to match your backend)
    const candidates = [];
    if (isAdmin) {
        candidates.push(`${API_BASE}/api/admin/profile`);
        candidates.push(`${API_BASE}/api/staff/profile`);
        candidates.push(`${API_BASE}/api/profile`);
    } else if (isSupport) {
        candidates.push(`${API_BASE}/api/staff/profile`);
        candidates.push(`${API_BASE}/api/admin/profile`);
        candidates.push(`${API_BASE}/api/profile`);
    } else {
        // unknown role: favor staff endpoint (your backend exposes staff/profile)
        candidates.push(`${API_BASE}/api/staff/profile`);
        candidates.push(`${API_BASE}/api/admin/profile`);
        candidates.push(`${API_BASE}/api/profile`);
    }

    for (const url of candidates) {
        try {
            const res = await fetch(url, { headers: { Authorization: `Bearer ${token}` } });

            if (res.status === 401 || res.status === 403) {
                // unauthorized -> clear token & redirect
                localStorage.removeItem('adminJwtToken');
                localStorage.removeItem('staffJwtToken');
                window.location.href = 'index.html';
                return;
            }

            if (res.status === 404) {
                // not found -> try next quietly
                continue;
            }

            if (!res.ok) {
                console.debug(`Profile request returned ${res.status} at ${url}`);
                continue;
            }

            const profile = await res.json();
            const adminNameEl = document.getElementById('adminName');
            if (adminNameEl) adminNameEl.textContent = profile.fullName || profile.username || profile.name || 'Admin';

            console.log(`Profile loaded from ${url}`);
            return; // success
        } catch (err) {
            console.debug(`Profile fetch error for ${url}:`, err);
            // try next
        }
    }

    // If none succeeded, leave default name (no noisy logs)
}

/* ---------- Notifications polling (role-aware) ---------- */
/* ---------- Notifications polling (role-aware, fixed) ---------- */
async function pollNotifications() {
    const API_BASE = getApiBase();
    const token = localStorage.getItem('adminJwtToken') || localStorage.getItem('staffJwtToken');

    // If no token, hide badge and stop polling
    if (!token) {
        const badgeEl = document.getElementById('adminNotifCount');
        if (badgeEl) {
            badgeEl.classList.add('d-none');
        }
        return; // don't keep polling without a valid session
    }

    const role = getTokenRole(token);
    const preferStaff = role && String(role).toLowerCase().includes('support');

    const tryUrls = preferStaff
        ? [`${API_BASE}/api/staff/notifications`, `${API_BASE}/api/notifications`]
        : [`${API_BASE}/api/notifications`, `${API_BASE}/api/staff/notifications`];

    let notifications = null;

    for (const url of tryUrls) {
        try {
            const res = await fetch(url, { headers: { Authorization: `Bearer ${token}` } });

            if (res.status === 401 || res.status === 403) {
                // Unauthorized -> clear tokens and redirect, no more polling
                localStorage.removeItem('adminJwtToken');
                localStorage.removeItem('staffJwtToken');
                window.location.href = 'index.html';
                return;
            }

            if (res.status === 404) continue; // try next URL
            if (!res.ok) continue;            // skip and try next

            notifications = await res.json();

            // Optional hook: allow pages to react to raw notification list
            if (window.onNotificationsUpdate) {
                try {
                    window.onNotificationsUpdate(notifications);
                } catch (e) {
                    console.debug(e);
                }
            }
            break; // we got valid data, stop trying URLs
        } catch (err) {
            console.debug(`Notifications fetch error at ${url}:`, err);
        }
    }

    try {
        const badgeEl = document.getElementById('adminNotifCount');
        if (badgeEl) {
            const unreadCount = (notifications || []).filter(
                n => (n.status || '').toUpperCase() === 'PENDING'
            ).length;

            if (unreadCount > 0) {
                // match merchant behavior: cap at 99+
                badgeEl.textContent = unreadCount > 99 ? '99+' : unreadCount;
                badgeEl.classList.remove('d-none');
            } else {
                badgeEl.classList.add('d-none');
            }
        }
    } catch (err) {
        console.debug('Error updating notification badge:', err);
    }

    // 🔥 Always schedule the next poll (this was missing / trapped before)
    setTimeout(pollNotifications, 30000); // 30s like merchant
}


/* ---------- logout ---------- */
function logout() {
    localStorage.removeItem('adminJwtToken');
    localStorage.removeItem('staffJwtToken');
    window.location.href = 'index.html';
}
window.logout = logout;

/* ---------- start ---------- */
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', loadAdminNavbar);
} else {
    loadAdminNavbar();
}
