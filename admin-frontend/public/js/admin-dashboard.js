// Auto-detect API base URL based on environment
function getApiBaseUrl() {
    if (window.location.port === '8880' || window.location.port === '8881') {
        return window.location.origin;
    }
    return window.API_BASE_URL || 'http://localhost:5000';
}

const API_BASE = getApiBaseUrl();
const token = localStorage.getItem('adminJwtToken');

const metricsRow = document.getElementById('metrics-row');
const ticketsTbody = document.getElementById('ticketsTbody');
const filterBtn = document.getElementById('filterBtn');
const statusFilter = document.getElementById('statusFilter');
const priorityFilter = document.getElementById('priorityFilter');
const searchFilter = document.getElementById('searchFilter');
const pageSizeSelect = document.getElementById('pageSize');
const pagination = document.getElementById('pagination');
const resultsInfo = document.getElementById('resultsInfo');
const supportStaffSelect = document.getElementById('supportStaffSelect');
const assignBtn = document.getElementById('assignBtn');
const selectAllCheckbox = document.getElementById('selectAll');
const bulkStatusBtn = document.getElementById('bulkStatusBtn');
const bulkStatusSelect = document.getElementById('bulkStatusSelect');

// Modal elements
const ticketModalEl = document.getElementById('ticketModal');
const bsTicketModal = new bootstrap.Modal(ticketModalEl);
const modalTicketId = document.getElementById('modalTicketId');
const modalTicketSub = document.getElementById('modalTicketSub');
const modalCreated = document.getElementById('modalCreated');
const modalUpdated = document.getElementById('modalUpdated');
const modalAssigned = document.getElementById('modalAssigned');
const modalDeviceOrder = document.getElementById('modalDeviceOrder');
const modalHistory = document.getElementById('modalHistory');
const modalStatusSelect = document.getElementById('modalStatusSelect');
const modalNotes = document.getElementById('modalNotes');
const modalUpdateStatusBtn = document.getElementById('modalUpdateStatusBtn');
const modalAgentSelect = document.getElementById('modalAgentSelect');
const modalAssignBtn = document.getElementById('modalAssignBtn');
const modalStatusBoxes = document.getElementById('modalStatusBoxes');

let currentPage = 1;
let currentTicketId = null;
let currentChatComplaintId = null;
let chatPollHandle = null;
let currentMerchantFilter = null; // Track merchant filter

if (!token) { window.location.href = 'index.html'; }

// Check URL parameters for merchant filter
function checkUrlParameters() {
    const urlParams = new URLSearchParams(window.location.search);
    const merchantId = urlParams.get('merchantId');
    
    if (merchantId) {
        currentMerchantFilter = parseInt(merchantId);
        // Update UI to show we're filtering by merchant
        showMerchantFilterInfo(merchantId);
        console.log('Filtering tickets for merchant ID:', merchantId);
    }
}

// Show merchant filter information
async function showMerchantFilterInfo(merchantId) {
    try {
        // Get merchant details to show merchant name
        const response = await fetch(`${API_BASE}/api/admin/merchants/${merchantId}`, {
            headers: { 'Authorization': `Bearer ${token}` }
        });
        
        if (response.ok) {
            const merchant = await response.json();
            
            // Add filter indicator to the page
            const container = document.querySelector('.container.mt-4');
            if (container) {
                const filterInfo = document.createElement('div');
                filterInfo.className = 'alert alert-info d-flex justify-content-between align-items-center mb-3';
                filterInfo.id = 'merchantFilterInfo';
                
                const merchantInfo = merchant.merchantName || `Merchant ID ${merchantId}`;
                const businessInfo = merchant.businessName ? ` (${merchant.businessName})` : '';
                const contactInfo = merchant.contactNumber ? ` • ${merchant.contactNumber}` : '';
                
                filterInfo.innerHTML = `
                    <div>
                        <i class="bi bi-funnel me-2"></i>
                        <strong>Viewing complaints for:</strong> ${merchantInfo}${businessInfo}${contactInfo}
                    </div>
                    <div>
                        <button class="btn btn-sm btn-outline-primary me-2" onclick="clearMerchantFilter()">
                            <i class="bi bi-arrow-left me-1"></i>View All Complaints
                        </button>
                        <button class="btn btn-sm btn-outline-secondary" onclick="goBackToMerchants()">
                            <i class="bi bi-people me-1"></i>Back to Merchants
                        </button>
                    </div>
                `;
                
                // Insert after the h5 element
                const h5 = container.querySelector('h5');
                if (h5) {
                    h5.insertAdjacentElement('afterend', filterInfo);
                }
            }
        }
    } catch (error) {
        console.error('Error loading merchant details for filter:', error);
    }
}

// Clear merchant filter
function clearMerchantFilter() {
    currentMerchantFilter = null;
    // Remove merchant filter from URL
    const url = new URL(window.location);
    url.searchParams.delete('merchantId');
    window.history.replaceState({}, document.title, url.pathname);
    
    // Remove filter info
    const filterInfo = document.getElementById('merchantFilterInfo');
    if (filterInfo) {
        filterInfo.remove();
    }
    
    // Reload tickets
    currentPage = 1;
    loadTickets();
}

// Go back to merchants page
function goBackToMerchants() {
    window.location.href = 'users-merchants.html';
}

window.addEventListener('load', () => {
    console.log('Admin dashboard loading with API_BASE:', API_BASE);
    checkUrlParameters(); // Check for URL parameters first
    loadMetrics();
    loadSupportStaff();
    loadTickets();
    populateAgentsForModal();
});

filterBtn.addEventListener('click', () => { currentPage = 1; loadTickets(); });
assignBtn.addEventListener('click', bulkAssign);
bulkStatusBtn.addEventListener('click', bulkStatusUpdate);
selectAllCheckbox.addEventListener('change', toggleSelectAll);

async function loadMetrics() {
    try {
        console.log('Loading metrics from:', `${API_BASE}/api/admin/dashboard/metrics`);
        const res = await fetch(`${API_BASE}/api/admin/dashboard/metrics`, { headers: { Authorization: `Bearer ${token}` } });
        if (!res.ok) {
            console.error('Metrics fetch failed:', res.status, res.statusText);
            throw new Error(`Failed to load metrics: ${res.status}`);
        }
        const metrics = await res.json();
        console.log('Metrics loaded:', metrics);

        // fetch unread notifications count for admin
        let unreadCount = 0;
        try {
            const nres = await fetch(`${API_BASE}/api/notifications`, { headers: { Authorization: `Bearer ${token}` } });
            if (nres.ok) {
                const notifs = await nres.json();
                unreadCount = (notifs || []).filter(n => n.status === 'PENDING').length;
            }
        } catch (e) { console.warn('Failed to load notifications for metrics', e); }

        metrics.unreadNotifications = unreadCount;
        renderMetrics(metrics);
    } catch (e) { 
        console.error('Error loading metrics:', e);
        // Show fallback metrics
        renderMetrics({ totalTickets: 0, openTickets: 0, resolvedTickets: 0, slaBreaches: 0, totalMerchants: 0, unreadNotifications: 0 });
    }
}

function renderMetrics(m) {
    const cards = [
        { title: 'Total Tickets', value: m.totalTickets ?? 0, cls: 'metric-green', icon: 'bi-ticket-detailed', filter: 'all-tickets' },
        { title: 'Open Tickets', value: m.openTickets ?? 0, cls: 'metric-blue', icon: 'bi-hourglass-split', filter: 'Open' },
        { title: 'Resolved Tickets', value: m.resolvedTickets ?? 0, cls: 'metric-gold', icon: 'bi-check-circle', filter: 'Resolved' },
        { title: 'SLA Breaches', value: m.slaBreaches ?? 0, cls: 'metric-purple', icon: 'bi-exclamation-triangle', filter: 'sla-breach' },
        { title: 'Total Merchants', value: m.totalMerchants ?? 0, cls: 'metric-teal', icon: 'bi-shop', filter: null, redirect: 'users-merchants.html' },
        { title: 'Unread Notifications', value: m.unreadNotifications ?? 0, cls: 'metric-yellow', icon: 'bi-bell', filter: null, redirect: 'notifications.html' }
    ];

    metricsRow.innerHTML = '';
    cards.forEach(c => {
        const div = document.createElement('div');
        div.className = 'col-md-2';
        
        // Make card clickable with appropriate action
        const clickAction = c.redirect 
            ? `onclick="window.location.href='${c.redirect}'"`
            : c.filter 
                ? `onclick="filterByMetric('${c.filter}')"` 
                : '';
        
        const cursorStyle = (c.redirect || c.filter) ? 'cursor: pointer;' : '';
        const hoverEffect = (c.redirect || c.filter) ? 'metric-clickable' : '';
        
        div.innerHTML = `
            <div class="metric-card ${c.cls} ${hoverEffect}" ${clickAction} style="${cursorStyle}">
                <div class="d-flex justify-content-between align-items-center">
                    <div>
                        <div class="metric-label">${c.title}</div>
                        <div class="metric-value">${c.value}</div>
                    </div>
                    <div class="metric-icon bg-${c.cls.split('-')[1]}">
                        <i class="bi ${c.icon}"></i>
                    </div>
                </div>
            </div>
        `;
        metricsRow.appendChild(div);
    });
}

// Add filter by metric function
function filterByMetric(filterType) {
    // Clear all filters first
    searchFilter.value = '';
    priorityFilter.value = '';
    statusFilter.value = '';
    currentPage = 1;
    
    if (filterType === 'all-tickets') {
        // Total Tickets - Show all tickets without any filter
        hideSlaBreachFilter();
        // Just reload tickets with no filters applied
        loadTickets();
    } else if (filterType === 'sla-breach') {
        // For SLA breaches, we need a special indicator
        showSlaBreachFilter();
        loadTickets();
    } else {
        // For status filters (Open, Resolved, etc.)
        statusFilter.value = filterType;
        hideSlaBreachFilter();
        loadTickets();
    }
    
    // Scroll to tickets table
    document.querySelector('.card').scrollIntoView({ behavior: 'smooth', block: 'start' });
}

// Show SLA breach filter indicator
function showSlaBreachFilter() {
    hideSlaBreachFilter(); // Remove existing if any
    
    const filterInfo = document.createElement('div');
    filterInfo.className = 'alert alert-warning d-flex justify-content-between align-items-center mb-3';
    filterInfo.id = 'slaBreachFilterInfo';
    filterInfo.innerHTML = `
        <div>
            <i class="bi bi-exclamation-triangle me-2"></i>
            <strong>Filtering:</strong> Showing only SLA Breached tickets
        </div>
        <button class="btn btn-sm btn-outline-warning" onclick="clearSlaBreachFilter()">
            <i class="bi bi-x-lg me-1"></i>Clear Filter
        </button>
    `;
    
    const cardHeader = document.querySelector('.card .card-header');
    if (cardHeader) {
        cardHeader.insertAdjacentElement('beforebegin', filterInfo);
    }
}

// Hide SLA breach filter indicator
function hideSlaBreachFilter() {
    const filterInfo = document.getElementById('slaBreachFilterInfo');
    if (filterInfo) {
        filterInfo.remove();
    }
}

// Clear SLA breach filter
function clearSlaBreachFilter() {
    hideSlaBreachFilter();
    currentPage = 1;
    loadTickets();
}

async function loadSupportStaff() {
    try {
        console.log('Loading support staff from:', `${API_BASE}/api/admin/support-staff`);
        const res = await fetch(`${API_BASE}/api/admin/support-staff`, { headers: { Authorization: `Bearer ${token}` } });
        if (!res.ok) throw new Error(`Failed to load staff: ${res.status}`);
        const staff = await res.json();
        supportStaffSelect.innerHTML = '<option value="">Select Support Staff</option>' + staff.map(s => `<option value="${s.id}">${s.fullName} (${s.username})</option>`).join('');
        console.log('Support staff loaded:', staff.length, 'members');
    } catch (e) { 
        console.error('Error loading support staff:', e);
        supportStaffSelect.innerHTML = '<option value="">Failed to load staff</option>';
    }
}

async function loadTickets() {
    try {
        const ps = pageSizeSelect.value || 10;
        const params = new URLSearchParams({ page: currentPage, pageSize: ps });
        if (statusFilter.value) params.append('status', statusFilter.value);
        if (priorityFilter.value) params.append('priority', priorityFilter.value);
        if (searchFilter.value) params.append('searchTerm', searchFilter.value);
        
        // Add merchant filter if set
        if (currentMerchantFilter) {
            params.append('merchantId', currentMerchantFilter);
            console.log('Adding merchant filter to request:', currentMerchantFilter);
            console.log('Current merchant filter type:', typeof currentMerchantFilter);
        } else {
            console.log('No merchant filter set');
        }

        const ticketsUrl = `${API_BASE}/api/admin/tickets?${params.toString()}`;
        console.log('Loading tickets from:', ticketsUrl);
        console.log('All URL parameters:', params.toString());
        
        const res = await fetch(ticketsUrl, { headers: { Authorization: `Bearer ${token}` } });
        
        if (!res.ok) { 
            if (res.status === 401) { 
                console.warn('Unauthorized - redirecting to login');
                localStorage.removeItem('adminJwtToken'); 
                window.location.href='index.html'; 
                return;
            } 
            throw new Error(`Failed to fetch tickets: ${res.status} ${res.statusText}`); 
        }
        
        const data = await res.json();
        console.log('Tickets loaded:', data);
        console.log('Number of tickets received:', data.data?.length || 0);
        console.log('Total records:', data.totalRecords);
        
        // Log first few tickets for debugging
        if (data.data && data.data.length > 0) {
            console.log('First 3 tickets:');
            data.data.slice(0, 3).forEach((ticket, idx) => {
                console.log(`  ${idx + 1}: ID=${ticket.id}, Merchant=${ticket.merchantName}, TicketId=${ticket.ticketId}`);
            });
        }
        
        renderTickets(data);
    } catch (e) { 
        console.error('Error loading tickets:', e); 
        ticketsTbody.innerHTML = `<tr><td colspan="13" class="text-center text-danger">Failed to load tickets: ${e.message}</td></tr>`;
        resultsInfo.textContent = 'Error loading data';
        pagination.innerHTML = '';
    }
}

function renderTickets(data) {
    ticketsTbody.innerHTML = '';
    const list = data.data || data; // handle both paginated or legacy
    if (!list || list.length === 0) {
        const noResultsMessage = currentMerchantFilter 
            ? 'No tickets found for this merchant.' 
            : 'No tickets found.';
        ticketsTbody.innerHTML = `<tr><td colspan="13" class="text-center">${noResultsMessage}</td></tr>`;
        resultsInfo.textContent = '';
        pagination.innerHTML = '';
        return;
    }

    console.log('Rendering tickets:', list.length);
    
    list.forEach((t, idx) => {
        const sla = t.slaStatus ?? 'N/A';
        const tr = document.createElement('tr');
        tr.innerHTML = `
            <td><input class="rowCheckbox" data-id="${t.id}" type="checkbox"></td>
            <td>${idx + 1 + ((data.currentPage-1)*data.pageSize || 0)}</td>
            <td><a href="#" class="ticket-link" data-id="${t.id}">${t.ticketId ?? t.TicketId ?? ''}</a></td>
            <td>${t.merchantName ?? t.MerchantName ?? ''}</td>
            <td>${t.categoryName ?? t.CategoryName ?? ''}</td>
            <td>${t.deviceOrderId ?? t.DeviceOrderId ?? 'N/A'}</td>
            <td><span class="badge bg-light text-dark">${t.priority ?? t.Priority ?? ''}</span></td>
            <td><span class="badge bg-info text-dark">${t.status ?? t.Status ?? ''}</span></td>
            <td>${t.assignedToUserName ?? t.AssignedToUserName ?? (t.assignedToUserId? 'staff':'')}</td>
            <td>${formatDate(t.createdAt ?? t.CreatedAt)}</td>
            <td>${formatDate(t.updatedAt ?? t.UpdatedAt)}</td>
            <td>${sla}</td>
            <td>
                <button class="btn btn-sm btn-primary chat-btn" 
                        data-id="${t.id}" 
                        data-ticket-id="${t.ticketId ?? t.TicketId ?? ''}" 
                        data-merchant-name="${t.merchantName ?? t.MerchantName ?? ''}"
                        title="Chat with merchant">
                    <i class="bi bi-chat-dots"></i>
                </button>
            </td>
        `;
        ticketsTbody.appendChild(tr);
    });

    // attach click handlers to ticket links to open modal
    document.querySelectorAll('.ticket-link').forEach(a => {
        a.addEventListener('click', (e) => { e.preventDefault(); const id = a.dataset.id; openTicketModal(id); });
    });

    // attach click handlers to chat buttons
    document.querySelectorAll('.chat-btn').forEach(btn => {
        btn.addEventListener('click', (e) => {
            e.preventDefault();
            const complaintId = btn.dataset.id;
            const ticketId = btn.dataset.ticketId;
            const merchantName = btn.dataset.merchantName;
            openChatPopup(complaintId, ticketId, merchantName);
        });
    });

    // pagination
    if (data.totalRecords) {
        renderPagination(data.currentPage, data.totalPages);
        const filterText = currentMerchantFilter ? ' (filtered by merchant)' : '';
        resultsInfo.textContent = `${data.totalRecords} results${filterText}`;
    } else {
        const filterText = currentMerchantFilter ? ' (filtered by merchant)' : '';
        resultsInfo.textContent = `${list.length} results${filterText}`;
    }
}

function renderPagination(currentPage, totalPages) {
    pagination.innerHTML = '';
    
    if (totalPages <= 1) return;
    
    // Previous button
    const prevLi = document.createElement('li');
    prevLi.className = `page-item ${currentPage <= 1 ? 'disabled' : ''}`;
    prevLi.innerHTML = `<a class="page-link" href="#" data-page="${currentPage - 1}">Previous</a>`;
    pagination.appendChild(prevLi);
    
    // Page numbers
    const startPage = Math.max(1, currentPage - 2);
    const endPage = Math.min(totalPages, currentPage + 2);
    
    for (let i = startPage; i <= endPage; i++) {
        const li = document.createElement('li');
        li.className = `page-item ${i === currentPage ? 'active' : ''}`;
        li.innerHTML = `<a class="page-link" href="#" data-page="${i}">${i}</a>`;
        pagination.appendChild(li);
    }
    
    // Next button
    const nextLi = document.createElement('li');
    nextLi.className = `page-item ${currentPage >= totalPages ? 'disabled' : ''}`;
    nextLi.innerHTML = `<a class="page-link" href="#" data-page="${currentPage + 1}">Next</a>`;
    pagination.appendChild(nextLi);
    
    // Add click handlers
    pagination.querySelectorAll('.page-link').forEach(link => {
        link.addEventListener('click', (e) => {
            e.preventDefault();
            const page = parseInt(link.dataset.page);
            if (page && page !== currentPage && page >= 1 && page <= totalPages) {
                currentPage = page;
                loadTickets();
            }
        });
    });
}

// Function to open chat popup
function openChatPopup(complaintId, ticketId, merchantName) {
    currentChatComplaintId = complaintId;
    
    // Set title and subtitle
    document.getElementById('chatTitle').textContent = `Support Chat - ${ticketId || `#${complaintId}`}`;
    document.getElementById('chatSubtitle').textContent = merchantName ? `With ${merchantName}` : 'Customer support';
    
    // Show overlay
    document.getElementById('chatOverlay').style.display = 'flex';
    
    // Load chat messages
    loadChatMessages();
    
    // Start polling
    startChatPolling();
    
    // Focus input
    setTimeout(() => document.getElementById('chatInput').focus(), 100);
}

function closeChatPopup() {
    document.getElementById('chatOverlay').style.display = 'none';
    stopChatPolling();
    currentChatComplaintId = null;
    
    // Clear chat
    document.getElementById('chatMessages').innerHTML = `
        <div class="empty-chat">
            <i class="bi bi-chat-text fs-1 opacity-50"></i>
            <p class="mt-2">No messages yet</p>
        </div>
    `;
    document.getElementById('chatInput').value = '';
    document.getElementById('chatInput').style.height = 'auto';
}

async function loadChatMessages() {
    if (!currentChatComplaintId) return;
    
    try {
        const res = await fetch(`${API_BASE}/api/chat/${currentChatComplaintId}/messages`, {
            headers: { Authorization: `Bearer ${token}` }
        });
        
        if (!res.ok) throw new Error('Failed to load messages');
        
        const messages = await res.json();
        renderChatMessages(messages);
        
        // Mark messages as read and clear related notifications
        await markChatMessagesRead();
        
    } catch (error) {
        console.error('Error loading chat messages:', error);
    }
}

function renderChatMessages(messages) {
    const chatBody = document.getElementById('chatMessages');
    const currentUserId = getCurrentUserId();
    
    if (!messages || messages.length === 0) {
        chatBody.innerHTML = `
            <div class="empty-chat">
                <i class="bi bi-chat-text fs-1 opacity-50"></i>
                <p class="mt-2">No messages yet</p>
            </div>
        `;
        return;
    }

    // Store scroll position
    const wasAtBottom = chatBody.scrollHeight - chatBody.clientHeight <= chatBody.scrollTop + 1;

    chatBody.innerHTML = '';
    messages.forEach(message => {
        const isOwn = message.senderId === currentUserId && (message.senderType === 'Admin' || message.senderType === 'Agent');
        const messageEl = createChatMessageElement(message, isOwn);
        chatBody.appendChild(messageEl);
    });

    // Scroll to bottom if was at bottom or if first load
    if (wasAtBottom || messages.length <= 5) {
        chatBody.scrollTop = chatBody.scrollHeight;
    }
}

function createChatMessageElement(message, isOwn) {
    const messageEl = document.createElement('div');
    messageEl.className = `chat-message ${isOwn ? 'own' : ''}`;
    
    const time = new Date(message.createdAt).toLocaleTimeString([], { 
        hour: '2-digit', 
        minute: '2-digit' 
    });

    messageEl.innerHTML = `
        ${!isOwn ? `<div class="message-sender">${escapeHtml(message.senderName)}</div>` : ''}
        <div class="message-bubble ${isOwn ? 'own' : 'other'}">
            ${escapeHtml(message.message)}
        </div>
        <div class="message-time">${time}</div>
    `;

    return messageEl;
}

async function sendChatMessage() {
    const chatInput = document.getElementById('chatInput');
    const message = chatInput.value.trim();
    
    if (!message || !currentChatComplaintId) return;

    const chatSendBtn = document.getElementById('chatSendBtn');
    chatSendBtn.disabled = true;

    try {
        const res = await fetch(`${API_BASE}/api/chat/send`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                Authorization: `Bearer ${token}`
            },
            body: JSON.stringify({
                complaintId: currentChatComplaintId,
                message: message
            })
        });

        if (!res.ok) throw new Error('Failed to send message');

        chatInput.value = '';
        chatInput.style.height = 'auto';
        
        // Reload messages immediately
        await loadChatMessages();

    } catch (error) {
        console.error('Error sending message:', error);
        alert('Failed to send message. Please try again.');
    } finally {
        chatSendBtn.disabled = false;
        chatInput.focus();
    }
}

async function markChatMessagesRead() {
    if (!currentChatComplaintId) return;
    
    try {
        // Mark chat messages as read
        await fetch(`${API_BASE}/api/chat/${currentChatComplaintId}/mark-read`, {
            method: 'POST',
            headers: { Authorization: `Bearer ${token}` }
        });
        
        // Refresh notifications and metrics immediately after marking as read
        await pollNotifications();
        await loadMetrics();
        
        console.log('Admin chat notifications marked as read for complaint:', currentChatComplaintId);
        
    } catch (error) {
        console.error('Error marking messages as read:', error);
    }
}

function startChatPolling() {
    if (chatPollHandle) clearInterval(chatPollHandle);
    chatPollHandle = setInterval(loadChatMessages, 3000);
}

function stopChatPolling() {
    if (chatPollHandle) {
        clearInterval(chatPollHandle);
        chatPollHandle = null;
    }
}

function getCurrentUserId() {
    try {
        const payload = JSON.parse(atob(token.split('.')[1]));
        return parseInt(payload.id || payload.sub || payload.nameid);
    } catch {
        return null;
    }
}

function escapeHtml(text) {
    if (!text) return '';
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

// Add event listeners for chat functionality
document.addEventListener('DOMContentLoaded', () => {
    const chatCloseBtn = document.getElementById('chatCloseBtn');
    const chatSendBtn = document.getElementById('chatSendBtn');
    const chatInput = document.getElementById('chatInput');
    const chatOverlay = document.getElementById('chatOverlay');

    if (chatCloseBtn) {
        chatCloseBtn.addEventListener('click', closeChatPopup);
    }

    if (chatSendBtn) {
        chatSendBtn.addEventListener('click', sendChatMessage);
    }

    if (chatInput) {
        chatInput.addEventListener('keydown', (e) => {
            if (e.key === 'Enter' && !e.shiftKey) {
                e.preventDefault();
                sendChatMessage();
            }
        });

        // Auto-resize chat input
        chatInput.addEventListener('input', () => {
            chatInput.style.height = 'auto';
            chatInput.style.height = Math.min(chatInput.scrollHeight, 100) + 'px';
        });
    }

    if (chatOverlay) {
        // Close chat on overlay click
        chatOverlay.addEventListener('click', (e) => {
            if (e.target === chatOverlay) {
                closeChatPopup();
            }
        });
    }

    // Close chat on escape key
    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape' && chatOverlay && chatOverlay.style.display === 'flex') {
            closeChatPopup();
        }
    });
});

async function openTicketModal(id) {
    currentTicketId = id;
    try {
        const res = await fetch(`${API_BASE}/api/admin/tickets/${id}`, { headers: { Authorization: `Bearer ${token}` } });
        if (!res.ok) throw new Error('Failed to load');
        const ticket = await res.json();

        modalTicketId.textContent = ticket.ticketId || '';
        modalTicketSub.textContent = ticket.shortDescription || '';
        modalCreated.textContent = formatDate(ticket.createdAt || ticket.CreatedAt);
        modalUpdated.textContent = formatDate(ticket.updatedAt || ticket.UpdatedAt);
        modalAssigned.textContent = ticket.assignedToUserName || ticket.AssignedToUserName || 'Unassigned';
        modalDeviceOrder.textContent = ticket.deviceOrderId || '';

        modalHistory.innerHTML = '';
        (ticket.history || []).forEach(h => {
            const li = document.createElement('li'); li.className='list-group-item';
            li.innerHTML = `<strong>${h.status}</strong> - ${formatDate(h.createdAt)}<div class="text-muted">${h.notes||''}</div>`;
            modalHistory.appendChild(li);
        });

        // status boxes
        modalStatusBoxes.innerHTML = '';
        ['Open','In-Progress','Resolved','Closed'].forEach(s => {
            const div = document.createElement('div'); div.className='card p-2 me-2'; div.style.minWidth='130px';
            div.innerHTML = `<strong>${s}</strong><div class="small text-muted">${s===ticket.status? 'Current':' ' }</div>`;
            modalStatusBoxes.appendChild(div);
        });

        // fill selects
        modalStatusSelect.innerHTML = '<option>Open</option><option>In-Progress</option><option>Resolved</option><option>Closed</option>';
        modalStatusSelect.value = ticket.status;
        modalNotes.value='';

        // agent select filled earlier
        if (ticket.assignedToUserId) modalAgentSelect.value = ticket.assignedToUserId;

        bsTicketModal.show();
    } catch (e) { console.error(e); alert('Failed to load ticket'); }
}

async function populateAgentsForModal() {
    try {
        const res = await fetch(`${API_BASE}/api/admin/support-staff`, { headers: { Authorization: `Bearer ${token}` } });
        if (!res.ok) throw new Error('Failed');
        const staff = await res.json();
        modalAgentSelect.innerHTML = '<option value="">-- Select --</option>' + staff.map(s => `<option value="${s.id}">${s.fullName}</option>`).join('');
    } catch (e) { console.error(e); modalAgentSelect.innerHTML = '<option>Could not load</option>'; }
}

modalAssignBtn.addEventListener('click', async () => {
    const assignToUserId = parseInt(modalAgentSelect.value);
    if (!assignToUserId) return alert('Select agent');
    try {
        const res = await fetch(`${API_BASE}/api/admin/tickets/${currentTicketId}/assign`, {
            method: 'PUT', headers:{ 'Content-Type':'application/json', Authorization:`Bearer ${token}` },
            body: JSON.stringify({ assignToUserId })
        });
        if (!res.ok) throw new Error('Failed');
        alert('Assigned');
        bsTicketModal.hide();
        loadTickets();
    } catch (e) { console.error(e); alert('Failed to assign'); }
});

modalUpdateStatusBtn.addEventListener('click', async () => {
    const newStatus = modalStatusSelect.value;
    const internalNotes = modalNotes.value;
    try {
        const res = await fetch(`${API_BASE}/api/admin/tickets/${currentTicketId}/status`, {
            method: 'PUT', headers:{ 'Content-Type':'application/json', Authorization:`Bearer ${token}` },
            body: JSON.stringify({ newStatus, internalNotes })
        });
        if (!res.ok) throw new Error('Failed');
        alert('Updated');
        bsTicketModal.hide();
        loadTickets();
    } catch (e) { console.error(e); alert('Failed update'); }
});

function formatDate(d) { if (!d) return 'N/A'; const dt = new Date(d); return dt.toLocaleString(); }
function toggleSelectAll() { const rows = document.querySelectorAll('.rowCheckbox'); rows.forEach(r => r.checked = selectAllCheckbox.checked); }
function getSelectedIds() { return Array.from(document.querySelectorAll('.rowCheckbox:checked')).map(i=>parseInt(i.dataset.id)); }

async function bulkAssign(){
    const ids = getSelectedIds();
    const userId = parseInt(supportStaffSelect.value);
    if (!ids.length || !userId) { alert('Select tickets and support staff'); return; }
    try{
        const res = await fetch(`${API_BASE}/api/admin/tickets/bulk-assign`, {
            method: 'PUT', headers: { 'Content-Type':'application/json', Authorization:`Bearer ${token}` },
            body: JSON.stringify({ ticketIds: ids, assignToUserId: userId })
        });
        if (!res.ok) throw new Error('Failed');
        alert('Assigned successfully'); loadTickets();
    }catch(e){console.error(e); alert('Failed assign');}
}

async function bulkStatusUpdate(){
    const ids = getSelectedIds();
    const status = bulkStatusSelect.value;
    if (!ids.length) { alert('Select tickets'); return; }
    try{
        const res = await fetch(`${API_BASE}/api/admin/tickets/bulk-status`, {
            method: 'PUT', headers: { 'Content-Type':'application/json', Authorization:`Bearer ${token}` },
            body: JSON.stringify({ ticketIds: ids, newStatus: status })
        });
        if (!res.ok) throw new Error('Failed');
        alert('Status updated'); loadTickets();
    }catch(e){console.error(e); alert('Failed status update');}
}

// Notifications: small polling to update unread count and show toasts
//const notifCountEl = document.getElementById('adminNotifCount');
//let lastNotifsSeen = new Set();

//async function pollNotifications(){
//    try{
//        const res = await fetch(`${API_BASE}/api/notifications`, { headers: { Authorization: `Bearer ${token}` } });
//        if (!res.ok) return;
//        const items = await res.json();
//        // items is array of NotificationDto
//        const unread = (items || []).filter(n => n.status === 'PENDING');
//        if (unread.length) {
//            notifCountEl.textContent = unread.length;
//            notifCountEl.classList.remove('d-none');
//        } else {
//            notifCountEl.classList.add('d-none');
//        }

//        // show toasts for new pending notifications (limit 3)
//        unread.slice(0,3).forEach(n => {
//            if (lastNotifsSeen.has(n.id)) return;
//            lastNotifsSeen.add(n.id);
//            showToast(n.templateKey || 'Notification', (n.payload && JSON.parse(n.payload).body) || n.payload || '');
//        });
//    }catch(e){ console.error('notif poll failed', e); }
//}
//async function pollNotifications() {
//    try {
//        const badgeEl = document.getElementById('adminNotifCount');
//        // If badge not present (navbar not injected), skip updating but keep polling
//        if (!badgeEl) {
//            // still attempt to fetch (optional) or simply schedule next poll
//            // schedule next poll and exit quietly
//            setTimeout(pollNotifications, 20000);
//            return;
//        }

//        const res = await fetch(`${API_BASE}/api/notifications`, { headers: { Authorization: `Bearer ${token}` } });
//        if (!res.ok) {
//            // don't throw here; log and schedule next
//            console.warn('notif poll failed', res.status);
//            setTimeout(pollNotifications, 20000);
//            return;
//        }
//        const items = await res.json();
//        const unread = (items || []).filter(n => (n.status || '').toUpperCase() === 'PENDING');

//        if (unread.length) {
//            badgeEl.textContent = unread.length;
//            badgeEl.classList.remove('d-none');
//        } else {
//            badgeEl.classList.add('d-none');
//        }

//        // show toasts (only if you still want them)
//        // ... (keep existing toast logic, but also guard toast container presence)
//    } catch (e) {
//        console.warn('notif poll failed', e);
//    } finally {
//        setTimeout(pollNotifications, 20000);
//    }
//}
function showToast(title, body){
    const id = 't' + Math.random().toString(36).slice(2,9);
    const toastContainer = document.getElementById('toastContainer') || document.body;
    const t = document.createElement('div'); 
    t.className = 'toast align-items-center text-bg-dark border-0 show'; 
    t.role='alert'; 
    t.ariaLive='assertive'; 
    t.ariaAtomic='true'; 
    t.id = id;
    t.innerHTML = `<div class="d-flex"><div class="toast-body"> <strong>${title}</strong><div>${body}</div></div><button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button></div>`;
    toastContainer.appendChild(t);
    setTimeout(()=> t.remove(), 8000);
}

// initial poll and interval
pollNotifications();
setInterval(pollNotifications, 20000);

function renderTicketRow(ticket, index) {
    const slaStatus = getSlaStatus(ticket.slaBreachTime);
    const slaClass = ticket.isSlaBreached ? 'bg-danger' : (slaStatus === 'N/A' ? 'bg-secondary' : 'bg-success');
    
    return `
        <tr data-ticket-id="${ticket.id}">
            <td>
                <input type="checkbox" class="form-check-input ticket-checkbox" value="${ticket.id}">
            </td>
            <td>${globalFilters.page * globalFilters.pageSize - globalFilters.pageSize + index + 1}</td>
            <td>
                <a href="#" onclick="viewTicketDetails(${ticket.id})" class="text-decoration-none">
                    ${ticket.ticketId}
                </a>
            </td>
            <td>${new Date(ticket.createdAt).toLocaleDateString()}</td>
            <td><span class="badge bg-info">${ticket.categoryName || 'N/A'}</span></td>
            <td>${ticket.deviceOrderId || 'N/A'}</td>
            <td>${ticket.merchantName}</td>
            <td><span class="badge ${getPriorityBadgeClass(ticket.priority)}">${ticket.priority}</span></td>
            <td><span class="badge ${getStatusBadgeClass(ticket.status)}">${ticket.status}</span></td>
            <td><span class="badge ${slaClass}">${slaStatus}</span></td>
            <td>
                <div class="btn-group btn-group-sm">
                    <button class="btn btn-outline-primary" onclick="openChat(${ticket.id}, '${ticket.ticketId}')" title="Chat">
                        <i class="bi bi-chat-dots"></i>
                    </button>
                    <button class="btn btn-outline-success" onclick="viewTicketDetails(${ticket.id})" title="View Details">
                        <i class="bi bi-eye"></i>
                    </button>
                </div>
            </td>
        </tr>
    `;
}

function logout() {
    // Clear any polling intervals
    if (chatPollHandle) {
        clearInterval(chatPollHandle);
    }
    
    // Remove admin token
    localStorage.removeItem('adminJwtToken');
    
    // Redirect to login page
    window.location.href = 'index.html';
}

// Make logout function available globally
window.logout = logout;

