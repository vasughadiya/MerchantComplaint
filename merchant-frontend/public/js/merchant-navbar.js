/**
 * Merchant Navbar Loader - Works with file:// protocol
 * Unified navbar system for all merchant pages
 */

const MERCHANT_NAVBAR_HTML = `<nav class="navbar navbar-expand-lg">
    <div class="container-fluid px-4">
        <a class="navbar-brand" href="dashboard.html">
            <div class="brand-icon">
                <i class="bi bi-shop-window"></i>
            </div>
            <span>Merchant Portal</span>
        </a>
        
        <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#merchantNavbarNav">
            <span class="navbar-toggler-icon"></span>
        </button>
        
        <div class="collapse navbar-collapse" id="merchantNavbarNav">
            <ul class="navbar-nav me-auto">
                <li class="nav-item">
                    <a class="nav-link" href="dashboard.html" data-page="dashboard">
                        <i class="bi bi-speedometer2 me-1"></i>Dashboard
                    </a>
                </li>
                <li class="nav-item">
                    <a class="nav-link" href="new-complaint.html" data-page="new-complaint">
                        <i class="bi bi-plus-circle me-1"></i>New Complaint
                    </a>
                </li>
            </ul>
            
            <ul class="navbar-nav align-items-center gap-2">
                <li class="nav-item">
                    <a id="merchantNotifBtn" href="notifications.html" class="btn btn-notif">
                        <i class="bi bi-bell"></i>
                        <span id="merchantNotifCount" class="notif-badge d-none">0</span>
                    </a>
                </li>
                <li class="nav-item dropdown user-menu">
                    <button class="btn dropdown-toggle" type="button" data-bs-toggle="dropdown">
                        <i class="bi bi-person-circle me-2"></i>
                        <span id="merchantDisplayName">Merchant</span>
                    </button>
                    <ul class="dropdown-menu dropdown-menu-end">
                        <li><a class="dropdown-item" href="dashboard.html">
                            <i class="bi bi-speedometer2 me-2"></i>Dashboard
                        </a></li>
                        <li><a class="dropdown-item" href="new-complaint.html">
                            <i class="bi bi-plus-circle me-2"></i>New Complaint
                        </a></li>
                        <li><a class="dropdown-item" href="profile.html">
                            <i class="bi bi-person me-2"></i>My Profile
                        </a></li>
                        <li><a class="dropdown-item" href="notifications.html">
                            <i class="bi bi-bell me-2"></i>Notifications
                        </a></li>
                        <li><hr class="dropdown-divider"></li>
                        <li><a class="dropdown-item" href="#" onclick="merchantLogout()">
                            <i class="bi bi-box-arrow-right me-2"></i>Logout
                        </a></li>
                    </ul>
                </li>
            </ul>
        </div>
    </div>
</nav>`;

function loadMerchantNavbar() {
    try {
        // Use the correct token key that merchant pages use
        const token = localStorage.getItem('jwtToken');
        if (!token) {
            console.log('No JWT token found, redirecting to login');
            window.location.href = 'login.html';
            return;
        }
        
        // Insert navbar at the beginning of body
        const navbarContainer = document.createElement('div');
        navbarContainer.innerHTML = MERCHANT_NAVBAR_HTML;
        document.body.insertBefore(navbarContainer.firstElementChild, document.body.firstChild);
        
        // Set active page
        setActiveNavLink();
        
        // Load merchant profile for display name
        loadMerchantProfile();
        
        // Start notification polling if using HTTP
        if (window.location.protocol.startsWith('http')) {
            pollMerchantNotifications();
        }
        
        console.log('? Merchant navbar loaded successfully');
    } catch (error) {
        console.error('? Navbar loading error:', error);
    }
}

function setActiveNavLink() {
    const currentPage = window.location.pathname.split('/').pop().replace('.html', '');
    document.querySelectorAll('.nav-link[data-page]').forEach(link => {
        const linkPage = link.getAttribute('data-page');
        if (linkPage === currentPage || (currentPage === '' && linkPage === 'dashboard')) {
            link.classList.add('active');
        } else {
            link.classList.remove('active');
        }
    });
}

async function loadMerchantProfile() {
    try {
        // Auto-detect API base URL
        const API_BASE = getApiBaseUrl();
        const token = localStorage.getItem('jwtToken');
        
        const response = await fetch(`${API_BASE}/api/merchants/me`, {
            headers: { 
                'Authorization': `Bearer ${token}`, 
                'Content-Type': 'application/json' 
            }
        });
        
        if (response.ok) {
            const profile = await response.json();
            const nameEl = document.getElementById('merchantDisplayName');
            if (nameEl) {
                nameEl.textContent = profile.merchantName || profile.businessName || 'Merchant';
            }
        } else if (response.status === 403) {
            // Account deactivated
            console.log('Merchant account deactivated');
            window.location.href = 'account-deactivated.html';
        }
    } catch (error) {
        console.warn('Profile load failed:', error);
        // Fallback to default name
        const nameEl = document.getElementById('merchantDisplayName');
        if (nameEl) {
            nameEl.textContent = 'Merchant';
        }
    }
}

async function pollMerchantNotifications() {
    try {
        const API_BASE = getApiBaseUrl();
        const token = localStorage.getItem('jwtToken');
        
        const response = await fetch(`${API_BASE}/api/notifications`, {
            headers: { 
                'Authorization': `Bearer ${token}`, 
                'Content-Type': 'application/json' 
            }
        });
        
        if (response.ok) {
            const notifications = await response.json();
            const unreadCount = (notifications || []).filter(n => n.status === 'PENDING').length;
            const badgeEl = document.getElementById('merchantNotifCount');
            
            if (badgeEl) {
                if (unreadCount > 0) {
                    badgeEl.textContent = unreadCount > 99 ? '99+' : unreadCount;
                    badgeEl.classList.remove('d-none');
                } else {
                    badgeEl.classList.add('d-none');
                }
            }
        }
    } catch (error) {
        console.warn('Notifications polling failed:', error);
    }
    
    // Poll every 30 seconds
    setTimeout(pollMerchantNotifications, 30000);
}

function merchantLogout() {
    // Clear all merchant-related data
    localStorage.removeItem('jwtToken');
    localStorage.removeItem('savedMerchantContact');
    localStorage.removeItem('complaint_draft');
    
    // Redirect to login
    window.location.href = 'login.html';
}

// Helper function to get API base URL
function getApiBaseUrl() {
    if (window.location.port === '8880' || window.location.port === '8881') {
        return window.location.origin;
    }
    return window.API_BASE_URL || 'http://localhost:5000';
}

// Expose logout function globally
window.merchantLogout = merchantLogout;

// Load navbar when DOM is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', loadMerchantNavbar);
} else {
    loadMerchantNavbar();
}
