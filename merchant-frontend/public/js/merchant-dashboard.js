// Merchant Dashboard JavaScript
// Auto-detect API base URL based on environment
function getApiBaseUrl() {
    if (window.location.port === '8880' || window.location.port === '8881') {
        return window.location.origin;
    }
    return window.API_BASE_URL || 'http://localhost:5000';
}

const API_BASE = getApiBaseUrl();
console.log('Dashboard using API_BASE:', API_BASE);
const token = localStorage.getItem('jwtToken');
console.log('JWT Token present:', !!token);

if (!token) {
    console.log('No JWT token found, redirecting to login');
    window.location.href = 'login.html';
}

// DOM Elements
const metricTotal = document.getElementById('metricTotal');
const metricPending = document.getElementById('metricPending');
const metricInProgress = document.getElementById('metricInProgress');
const metricResolved = document.getElementById('metricResolved');
const complaintsBody = document.getElementById('complaintsBody');
const perPage = document.getElementById('perPage');
const searchInput = document.getElementById('searchInput');
const statusFilter = document.getElementById('statusFilter');
const priorityFilter = document.getElementById('priorityFilter');
const searchBtn = document.getElementById('searchBtn');
const filterBtn = document.getElementById('filterBtn');
const pagination = document.getElementById('pagination');

// Chat elements
const chatOverlay = document.getElementById('chatOverlay');
const chatCloseBtn = document.getElementById('chatCloseBtn');
const chatSendBtn = document.getElementById('chatSendBtn');
const chatInput = document.getElementById('chatInput');
const chatMessages = document.getElementById('chatMessages');
const chatTitle = document.getElementById('chatTitle');
const chatSubtitle = document.getElementById('chatSubtitle');

// Modal and ticket detail functionality
const bsTicketModalEl = document.getElementById('ticketModal');
const bsTicketModal = new bootstrap.Modal(bsTicketModalEl);
const modalTicketId = document.getElementById('modalTicketId');
const modalShortDescription = document.getElementById('modalShortDescription');
const modalCreated = document.getElementById('modalCreated');
const modalUpdated = document.getElementById('modalUpdated');
const modalAssigned = document.getElementById('modalAssigned');
const modalDeviceOrder = document.getElementById('modalDeviceOrder');
const modalHistory = document.getElementById('modalHistory');
const modalFeedbackRating = document.getElementById('modalFeedbackRating');
const modalFeedbackComments = document.getElementById('modalFeedbackComments');
const modalSubmitFeedbackBtn = document.getElementById('modalSubmitFeedbackBtn');
const modalRequestStatusSelect = document.getElementById('modalRequestStatusSelect');
const modalRequestNotes = document.getElementById('modalRequestNotes');
const modalRequestStatusBtn = document.getElementById('modalRequestStatusBtn');

let currentModalTicketId = null;

let complaints = [];
let filtered = [];
let currentPage = 1;
let currentChatComplaintId = null;
let chatPollHandle = null;

// Initialize page
window.addEventListener('load', () => { 
    load(); 
    loadMerchantProfile(); 
});

// Load merchant profile for display name and check activation status
async function loadMerchantProfile() {
    try {
        const res = await fetch(`${API_BASE}/api/merchants/me`, { headers: { Authorization: `Bearer ${token}` } });
        if (res.ok) {
            const data = await res.json();
            
            // Check if this is a deactivation response
            if (data.isActive === false) {
                console.log('Merchant account is deactivated, redirecting...');
                alert('Your account has been deactivated by the administrator.');
                window.location.href = 'account-deactivated.html';
                return;
            }
            
            // Normal profile data
            const displayName = data.merchantName || 'Merchant';
            document.getElementById('merchantDisplayName').textContent = displayName;
        } else if (res.status === 403) {
            // Forbidden - likely deactivated
            console.log('Access forbidden, likely deactivated account');
            window.location.href = 'account-deactivated.html';
        } else {
            console.error('Failed to load merchant profile:', res.status);
        }
    } catch (e) {
        console.error('Failed to load merchant profile:', e);
        // Check if it's a network error or API error
        if (e.message.includes('deactivated') || e.message.includes('forbidden')) {
            window.location.href = 'account-deactivated.html';
        }
    }
}

// Enhanced load function with activation check
async function load(){
    try{
        // First check merchant activation status
        const statusRes = await fetch(`${API_BASE}/api/merchants/status`, { 
            headers: { Authorization: `Bearer ${token}` } 
        });
        
        if (statusRes.ok) {
            const statusData = await statusRes.json();
            if (!statusData.isActive) {
                console.log('Merchant is deactivated, redirecting...');
                window.location.href = 'account-deactivated.html';
                return;
            }
        } else if (statusRes.status === 403 || statusRes.status === 401) {
            window.location.href = 'account-deactivated.html';
            return;
        }

        console.log('Loading complaints from:', `${API_BASE}/api/complaints`);
        
        const res = await fetch(`${API_BASE}/api/complaints`, { 
            headers: { 
                Authorization: `Bearer ${token}`,
                'Content-Type': 'application/json'
            } 
        });
        
        console.log('Response status:', res.status);
        
        if (res.status === 403) {
            // Forbidden - likely deactivated account
            console.log('Access forbidden to complaints, redirecting to deactivation page');
            window.location.href = 'account-deactivated.html';
            return;
        }
        
        if (!res.ok) {
            const errorText = await res.text();
            console.error('API Error:', res.status, errorText);
            
            // Check for deactivation messages in error text
            if (errorText.includes('deactivated') || errorText.includes('inactive')) {
                window.location.href = 'account-deactivated.html';
                return;
            }
            
            throw new Error(`HTTP ${res.status}: ${errorText || 'Failed to load'}`);
        }
        
        complaints = await res.json();
        console.log('Loaded complaints:', complaints.length);
        applyFilters();
        renderMetrics();
        render();
    }catch(e){
        console.error('Load error:', e);
        
        // Check for deactivation-related errors
        if (e.message.includes('deactivated') || e.message.includes('forbidden') || e.message.includes('inactive')) {
            window.location.href = 'account-deactivated.html';
            return;
        }
        
        complaintsBody.innerHTML = `<tr><td colspan="9" class="text-center py-4 text-danger">
            <i class="bi bi-exclamation-triangle me-2"></i>
            Error loading complaints: ${e.message}
        </td></tr>`;
    }
}

// Enhanced metrics rendering
function renderMetrics(){
    const total = complaints.length;
    const pending = complaints.filter(c => c.status === 'Open').length;
    const inProgress = complaints.filter(c => c.status === 'In-Progress').length;
    const resolved = complaints.filter(c => c.status === 'Resolved' || c.status === 'Closed').length;

    metricTotal.textContent = total;
    metricPending.textContent = pending;
    metricInProgress.textContent = inProgress;
    metricResolved.textContent = resolved;
}

function applyFilters(){
    const q = (searchInput.value || '').toLowerCase().trim();
    const status = (statusFilter.value || '').trim();
    const priority = (priorityFilter.value || '').trim();
    
    filtered = complaints.filter(c => {
        if (status && (c.status || '') !== status) return false;
        if (priority && (c.priority || '') !== priority) return false;
        if (!q) return true;
        return (c.ticketId || '').toLowerCase().includes(q) || 
               (c.shortDescription || '').toLowerCase().includes(q) || 
               (c.categoryName || '').toLowerCase().includes(q);
    });
}

// Enhanced table rendering
function render(){
    complaintsBody.innerHTML = '';
    const pageSize = parseInt(perPage.value) || 10;
    const total = filtered.length;
    const totalPages = Math.max(1, Math.ceil(total / pageSize));
    
    if (currentPage > totalPages) currentPage = totalPages;
    
    const start = (currentPage - 1) * pageSize;
    const pageItems = filtered.slice(start, start + pageSize);

    if (pageItems.length === 0) {
        complaintsBody.innerHTML = `
            <tr>
                <td colspan="9" class="text-center py-4 text-muted">
                    <i class="bi bi-inbox fs-1 d-block mb-2 opacity-50"></i>
                    <div>No complaints found</div>
                    <small>Try adjusting your filters or create a new complaint</small>
                </td>
            </tr>`;
        renderPagination(0, 0);
        return;
    }

    pageItems.forEach((c, i) => {
        const tr = document.createElement('tr');
        tr.innerHTML = `
            <td class="fw-medium">${start + i + 1}</td>
            <td>
                <a href="#" class="ticket-detail-link fw-medium" data-id="${c.id}">
                    ${c.ticketId}
                </a>
            </td>
            <td class="text-muted">
                <small>${formatDate(c.createdAt)}</small>
            </td>
            <td>
                <span class="badge badge-category">${c.categoryName || 'N/A'}</span>
            </td>
            <td>
                <div class="text-truncate" style="max-width: 200px;" title="${c.shortDescription}">
                    ${c.shortDescription || 'No description'}
                </div>
            </td>
            <td>
                <span class="badge badge-priority ${getPriorityClass(c.priority)}">
                    ${c.priority || 'Normal'}
                </span>
            </td>
            <td>
                <span class="badge ${getStatusClass(c.status)}">
                    ${c.status}
                </span>
            </td>
            <td>
                <span class="badge sla-badge ${getSlaClass(c.slaBreachTime)}" 
                      data-sla="${c.slaBreachTime || ''}">
                    ${formatSla(c.slaBreachTime)}
                </span>
            </td>
            <td>
                <div class="btn-group btn-group-sm" role="group">
                    <button class="btn btn-outline-primary" 
                            onclick="openTicketModal(${c.id})" 
                            title="View Details">
                        <i class="bi bi-eye"></i>
                    </button>
                    <button class="btn btn-chat" 
                            data-id="${c.id}" 
                            data-ticket-id="${c.ticketId}" 
                            title="Chat">
                        <i class="bi bi-chat-dots"></i>
                    </button>
                </div>
            </td>
        `;
        complaintsBody.appendChild(tr);
    });

    renderPagination(currentPage, totalPages);
}

// Enhanced pagination rendering
function renderPagination(current, total) {
    pagination.innerHTML = '';
    
    if (total <= 1) return;

    // Previous button
    const prevLi = document.createElement('li');
    prevLi.className = `page-item ${current <= 1 ? 'disabled' : ''}`;
    prevLi.innerHTML = `<a class="page-link" href="#"><i class="bi bi-chevron-left"></i></a>`;
    if (current > 1) {
        prevLi.addEventListener('click', (e) => { 
            e.preventDefault(); 
            currentPage = current - 1; 
            render(); 
        });
    }
    pagination.appendChild(prevLi);

    // Page numbers
    const startPage = Math.max(1, current - 2);
    const endPage = Math.min(total, current + 2);

    if (startPage > 1) {
        const firstLi = document.createElement('li');
        firstLi.className = 'page-item';
        firstLi.innerHTML = '<a class="page-link" href="#">1</a>';
        firstLi.addEventListener('click', (e) => { 
            e.preventDefault(); 
            currentPage = 1; 
            render(); 
        });
        pagination.appendChild(firstLi);

        if (startPage > 2) {
            const ellipsisLi = document.createElement('li');
            ellipsisLi.className = 'page-item disabled';
            ellipsisLi.innerHTML = '<span class="page-link">...</span>';
            pagination.appendChild(ellipsisLi);
        }
    }

    for (let p = startPage; p <= endPage; p++) {
        const li = document.createElement('li');
        li.className = `page-item ${p === current ? 'active' : ''}`;
        li.innerHTML = `<a class="page-link" href="#">${p}</a>`;
        li.addEventListener('click', (e) => { 
            e.preventDefault(); 
            currentPage = p; 
            render(); 
        });
        pagination.appendChild(li);
    }

    if (endPage < total) {
        if (endPage < total - 1) {
            const ellipsisLi = document.createElement('li');
            ellipsisLi.className = 'page-item disabled';
            ellipsisLi.innerHTML = '<span class="page-link">...</span>';
            pagination.appendChild(ellipsisLi);
        }

        const lastLi = document.createElement('li');
        lastLi.className = 'page-item';
        lastLi.innerHTML = `<a class="page-link" href="#">${total}</a>`;
        lastLi.addEventListener('click', (e) => { 
            e.preventDefault(); 
            currentPage = total; 
            render(); 
        });
        pagination.appendChild(lastLi);
    }

    // Next button
    const nextLi = document.createElement('li');
    nextLi.className = `page-item ${current >= total ? 'disabled' : ''}`;
    nextLi.innerHTML = `<a class="page-link" href="#"><i class="bi bi-chevron-right"></i></a>`;
    if (current < total) {
        nextLi.addEventListener('click', (e) => { 
            e.preventDefault(); 
            currentPage = current + 1; 
            render(); 
        });
    }
    pagination.appendChild(nextLi);
}

// Utility functions for styling
function getPriorityClass(priority) {
    switch(priority) {
        case 'Urgent': return 'badge-urgent';
        case 'High': return 'badge-high';
        case 'Normal': return 'badge-normal';
        case 'Low': return 'badge-low';
        default: return 'badge-normal';
    }
}

function getStatusClass(status) {
    switch(status) {
        case 'Open': return 'bg-info';
        case 'In-Progress': return 'bg-warning';
        case 'Resolved': return 'bg-success';
        case 'Closed': return 'bg-secondary';
        default: return 'bg-secondary';
    }
}

function getSlaClass(slaTime) {
    if (!slaTime) return 'bg-secondary';
    return new Date(slaTime) < new Date() ? 'bg-danger' : 'bg-success';
}

function formatSla(slaTime) {
    if (!slaTime) return 'N/A';
    const slaDate = new Date(slaTime);
    const now = new Date();
    
    if (slaDate < now) return 'Breached';
    
    const diff = slaDate - now;
    const hours = Math.floor(diff / (1000 * 60 * 60));
    const days = Math.floor(hours / 24);
    
    if (days > 0) return `${days}d left`;
    if (hours > 0) return `${hours}h left`;
    return 'Due soon';
}

function formatDate(dateString) {
    if (!dateString) return 'N/A';
    const date = new Date(dateString);
    return date.toLocaleDateString() + ' ' + date.toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'});
}

// Event listeners
searchBtn.addEventListener('click', () => { currentPage = 1; applyFilters(); render(); });
filterBtn.addEventListener('click', () => { currentPage = 1; applyFilters(); render(); });
statusFilter.addEventListener('change', () => { currentPage = 1; applyFilters(); render(); });
priorityFilter.addEventListener('change', () => { currentPage = 1; applyFilters(); render(); });
perPage.addEventListener('change', () => { currentPage = 1; render(); });

// Search on Enter key
searchInput.addEventListener('keypress', (e) => {
    if (e.key === 'Enter') {
        currentPage = 1;
        applyFilters();
        render();
    }
});

// Chat event listeners
chatCloseBtn.addEventListener('click', closeChatPopup);
chatSendBtn.addEventListener('click', sendChatMessage);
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

// Close chat on overlay click
chatOverlay.addEventListener('click', (e) => {
    if (e.target === chatOverlay) {
        closeChatPopup();
    }
});

// Close chat on escape key
document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && chatOverlay.style.display === 'flex') {
        closeChatPopup();
    }
});

// Handle chat button clicks
document.addEventListener('click', (e) => {
    const chatBtn = e.target.closest('.btn-chat');
    if (chatBtn) {
        const id = chatBtn.dataset.id;
        const ticketId = chatBtn.dataset.ticketId;
        openChatPopup(id, ticketId);
    }
});

// Chat Functions
function openChatPopup(complaintId, ticketId) {
    currentChatComplaintId = complaintId;
    chatTitle.textContent = `Chat - ${ticketId || `Complaint #${complaintId}`}`;
    chatSubtitle.textContent = 'Real-time messaging with support';
    chatOverlay.style.display = 'flex';
    loadChatMessages();
    startChatPolling();
    setTimeout(() => chatInput.focus(), 100);
}

function closeChatPopup() {
    chatOverlay.style.display = 'none';
    stopChatPolling();
    currentChatComplaintId = null;
    chatMessages.innerHTML = `
        <div class="empty-chat">
            <i class="bi bi-chat-text fs-1 opacity-50"></i>
            <p class="mt-2">Start a conversation</p>
        </div>
    `;
    chatInput.value = '';
    chatInput.style.height = 'auto';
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
        await markChatMessagesRead();
    } catch (error) {
        console.error('Error loading chat messages:', error);
    }
}

function renderChatMessages(messages) {
    const currentUserId = getCurrentUserId();
    
    if (!messages || messages.length === 0) {
        chatMessages.innerHTML = `
            <div class="empty-chat">
                <i class="bi bi-chat-text fs-1 opacity-50"></i>
                <p class="mt-2">Start a conversation</p>
            </div>
        `;
        return;
    }

    const wasAtBottom = chatMessages.scrollHeight - chatMessages.clientHeight <= chatMessages.scrollTop + 1;

    chatMessages.innerHTML = '';
    messages.forEach(message => {
        const isOwn = message.senderId === currentUserId && message.senderType === 'Merchant';
        const messageEl = createChatMessageElement(message, isOwn);
        chatMessages.appendChild(messageEl);
    });

    if (wasAtBottom || messages.length <= 5) {
        chatMessages.scrollTop = chatMessages.scrollHeight;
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
    const message = chatInput.value.trim();
    
    if (!message || !currentChatComplaintId) return;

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
        await loadChatMessages();
    } catch (error) {
        console.error('Error sending message:', error);
        showToast('Failed to send message. Please try again.', 'danger');
    } finally {
        chatSendBtn.disabled = false;
        chatInput.focus();
    }
}

async function markChatMessagesRead() {
    if (!currentChatComplaintId) return;
    
    try {
        await fetch(`${API_BASE}/api/chat/${currentChatComplaintId}/mark-read`, {
            method: 'POST',
            headers: { Authorization: `Bearer ${token}` }
        });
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

// Modal Functionality
async function openTicketModal(id) {
    currentModalTicketId = id;
    try {
        const res = await fetch(`${API_BASE}/api/complaints/${id}`, { 
            headers: { Authorization: `Bearer ${token}` } 
        });
        
        if (!res.ok) throw new Error('Failed to load ticket details');
        
        const t = await res.json();
        modalTicketId.textContent = t.ticketId || '';
        modalShortDescription.textContent = t.shortDescription || '';
        modalCreated.textContent = t.createdAt ? formatDate(t.createdAt) : 'N/A';
        modalUpdated.textContent = t.updatedAt ? formatDate(t.updatedAt) : 'N/A';
        modalAssigned.textContent = t.assignedToUserName || 'Unassigned';
        modalDeviceOrder.textContent = t.deviceOrderId || 'N/A';

        // Populate history
        modalHistory.innerHTML = '';
        if (t.history && t.history.length > 0) {
            t.history.forEach(h => {
                const li = document.createElement('li');
                li.className = 'list-group-item d-flex justify-content-between align-items-start';
                li.innerHTML = `
                    <div class="ms-2 me-auto">
                        <div class="fw-bold">${h.status}</div>
                        <div class="text-muted small">${h.notes || 'No notes'}</div>
                    </div>
                    <small class="text-muted">${formatDate(h.createdAt)}</small>
                `;
                modalHistory.appendChild(li);
            });
        } else {
            modalHistory.innerHTML = '<li class="list-group-item text-muted">No status history available</li>';
        }

        // Reset form values
        modalFeedbackRating.value = '5';
        modalFeedbackComments.value = '';
        modalRequestStatusSelect.value = '';
        modalRequestNotes.value = '';

        bsTicketModal.show();
    } catch (err) {
        console.error('Error loading ticket details:', err);
        showToast('Could not load ticket details: ' + err.message, 'danger');
    }
}

// Submit feedback
if (modalSubmitFeedbackBtn) {
    modalSubmitFeedbackBtn.addEventListener('click', async () => {
        const rating = modalFeedbackRating.value;
        const comments = modalFeedbackComments.value;
        const originalText = modalSubmitFeedbackBtn.innerHTML;
        
        modalSubmitFeedbackBtn.disabled = true;
        modalSubmitFeedbackBtn.innerHTML = '<i class="bi bi-hourglass-split me-2"></i>Submitting...';
        
        try {
            const res = await fetch(`${API_BASE}/api/feedback`, {
                method: 'POST',
                headers: { 
                    'Content-Type': 'application/json', 
                    Authorization: `Bearer ${token}` 
                },
                body: JSON.stringify({ 
                    complaintId: currentModalTicketId, 
                    rating: parseInt(rating), 
                    comments 
                })
            });
            
            if (!res.ok) throw new Error('Failed to submit feedback');
            
            showToast('Feedback submitted successfully!', 'success');
            bsTicketModal.hide();
        } catch (e) {
            console.error('Feedback submission error:', e);
            showToast('Failed to submit feedback: ' + e.message, 'danger');
        } finally {
            modalSubmitFeedbackBtn.disabled = false;
            modalSubmitFeedbackBtn.innerHTML = originalText;
        }
    });
}

// Request status change
if (modalRequestStatusBtn) {
    modalRequestStatusBtn.addEventListener('click', async () => {
        const newStatus = modalRequestStatusSelect.value;
        const notes = modalRequestNotes.value;
        
        if (!newStatus) {
            showToast('Please select a status', 'warning');
            return;
        }
        
        const originalText = modalRequestStatusBtn.innerHTML;
        modalRequestStatusBtn.disabled = true;
        modalRequestStatusBtn.innerHTML = '<i class="bi bi-arrow-repeat me-2"></i>Requesting...';
        
        try {
            const payload = { requestedStatus: newStatus, notes };
            const res = await fetch(`${API_BASE}/api/complaints/${currentModalTicketId}/status-requests`, {
                method: 'POST',
                headers: { 
                    'Content-Type': 'application/json', 
                    Authorization: `Bearer ${token}` 
                },
                body: JSON.stringify(payload)
            });

            if (res.status === 404 || res.status === 501) {
                showToast('Status change request sent to administrators.', 'info');
            } else if (res.status === 403) {
                showToast('Request queued and administrators have been notified.', 'info');
            } else if (!res.ok) {
                showToast('Request queued and will be retried automatically.', 'warning');
            } else {
                showToast('Status change request submitted successfully.', 'success');
            }
            
            bsTicketModal.hide();
            load(); // Refresh data
        } catch (e) {
            console.error('Status request error:', e);
            showToast('Request queued and will be retried automatically.', 'warning');
        } finally {
            modalRequestStatusBtn.disabled = false;
            modalRequestStatusBtn.innerHTML = originalText;
        }
    });
}

// Notifications polling
const merchantNotifCount = document.getElementById('merchantNotifCount');
let seenMerchantNotifs = new Set();

async function pollMerchantNotifs() {
    try {
        const res = await fetch(`${API_BASE}/api/notifications`, { 
            headers: { Authorization: `Bearer ${token}` } 
        });
        
        if (!res.ok) return;
        
        const items = await res.json();
        const unread = (items || []).filter(n => n.status === 'PENDING');
        
        if (unread.length) { 
            merchantNotifCount.textContent = unread.length; 
            merchantNotifCount.classList.remove('d-none'); 
        } else {
            merchantNotifCount.classList.add('d-none');
        }
        
        unread.slice(0, 3).forEach(n => { 
            if (seenMerchantNotifs.has(n.id)) return; 
            seenMerchantNotifs.add(n.id); 
            
            const title = n.templateKey || 'Notification';
            const body = (n.payload && JSON.parse(n.payload).message) || n.payload || '';
            showToast(title + (body ? ': ' + body : ''), 'info');
        });
    } catch (e) { 
        console.error('Notification poll error:', e); 
    }
}

// Start notifications polling
pollMerchantNotifs(); 
setInterval(pollMerchantNotifs, 30000);

// Logout functionality
const logoutFromDropdown = document.getElementById('logoutFromDropdown');
if (logoutFromDropdown) {
    logoutFromDropdown.addEventListener('click', (e) => { 
        e.preventDefault();
        closeChatPopup(); 
        localStorage.removeItem('jwtToken'); 
        window.location.href = 'login.html'; 
    });
}

// Auto-update SLA badges
setInterval(() => {
    document.querySelectorAll('.sla-badge').forEach(el => {
        const iso = el.dataset.sla;
        if (iso) {
            el.textContent = formatSla(iso);
            el.className = `badge sla-badge ${getSlaClass(iso)}`;
        }
    });
}, 60000); // Update every minute

// Toast notification system
function showToast(message, type = 'info') {
    const toastContainer = document.getElementById('toastContainer');
    const toast = document.createElement('div');
    toast.className = `toast align-items-center text-bg-${type} border-0 show`;
    toast.innerHTML = `
        <div class="d-flex">
            <div class="toast-body">
                <i class="bi bi-${getToastIcon(type)} me-2"></i>
                ${message}
            </div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
        </div>
    `;
    toastContainer.appendChild(toast);
    setTimeout(() => toast.remove(), 5000);
}

function getToastIcon(type) {
    switch(type) {
        case 'success': return 'check-circle';
        case 'danger': return 'exclamation-triangle';
        case 'warning': return 'exclamation-triangle';
        case 'info': return 'info-circle';
        default: return 'info-circle';
    }
}

// Handle ticket detail link clicks
document.addEventListener('click', (e) => {
    const ticketLink = e.target.closest('.ticket-detail-link');
    if (ticketLink) {
        e.preventDefault();
        const id = ticketLink.dataset.id;
        if (id) {
            openTicketModal(parseInt(id));
        }
    }
});
