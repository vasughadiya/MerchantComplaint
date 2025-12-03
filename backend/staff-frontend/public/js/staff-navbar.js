<!doctype html>
<html lang="en">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>Notifications - Staff Panel</title>
    <link rel="icon" href="data:image/svg+xml,<svg xmlns=%22http://www.w3.org/2000/svg%22 viewBox=%220 0 100 100%22><text y=%22.9em%22 font-size=%2290%22>🎫</text></svg>">
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/css/bootstrap.min.css" rel="stylesheet">
    <link href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.10.5/font/bootstrap-icons.css" rel="stylesheet">
    <link rel="stylesheet" href="css/dark-theme.css">
    <link rel="stylesheet" href="css/staff-navbar.css">
    <style>
        body {
            background: linear-gradient(135deg, #0f172a 0%, #1e293b 50%, #0f172a 100%);
            min-height: 100vh;
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            color: #e6eef8;
        }

        .main-content {
            padding: 2rem 0;
        }

        .page-title {
            color: #f1f5f9;
            font-weight: 700;
            font-size: 1.75rem;
            margin-bottom: 0.5rem;
        }

        .page-subtitle {
            color: #94a3b8;
            font-size: 0.95rem;
        }

        .card {
            background: rgba(30, 41, 59, 0.6);
            backdrop-filter: blur(10px);
            border: 1px solid rgba(71, 85, 105, 0.3);
            border-radius: 12px;
            color: #f1f5f9;
        }

        .muted {
            color: #98a6bb;
        }

        .notif-item {
            background: rgba(30, 41, 59, 0.4);
            border: 1px solid rgba(71, 85, 105, 0.2);
            border-radius: 8px;
            transition: all 0.2s ease;
            cursor: pointer;
        }

        .notif-item.unread {
            background: rgba(59, 130, 246, 0.08);
            border-left: 3px solid #3b82f6;
        }

        .notif-item.chat-message {
            border-left: 3px solid #10b981;
        }

        .notif-item:hover {
            background: rgba(59, 130, 246, 0.12);
        }

        .notification-icon {
            width: 24px;
            height: 24px;
            border-radius: 50%;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            margin-right: 8px;
        }

        .notification-icon.chat {
            background: #10b981;
        }

        .notification-icon.status {
            background: #3b82f6;
        }

        .notification-icon.default {
            background: #6b7280;
        }

        /* Chat popup styles */
        .chat-overlay {
            position: fixed;
            top: 0;
            left: 0;
            width: 100vw;
            height: 100vh;
            background: rgba(0,0,0,0.7);
            backdrop-filter: blur(4px);
            display: none;
            align-items: center;
            justify-content: center;
            z-index: 2000;
        }

        .chat-popup {
            width: 90%;
            max-width: 500px;
            height: 70vh;
            max-height: 600px;
            background: rgba(30, 41, 59, 0.95);
            backdrop-filter: blur(20px);
            border: 1px solid rgba(71, 85, 105, 0.3);
            border-radius: 16px;
            box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5);
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }

        .chat-header {
            background: linear-gradient(135deg, #10b981, #059669);
            color: white;
            padding: 1.25rem 1.5rem;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-shrink: 0;
        }

        .chat-body {
            flex: 1;
            overflow-y: auto;
            padding: 1.5rem;
            background: rgba(15, 23, 42, 0.5);
        }

        .chat-message {
            margin-bottom: 15px;
            display: flex;
            flex-direction: column;
        }

        .chat-message.own {
            align-items: flex-end;
        }

        .message-bubble {
            max-width: 80%;
            padding: 10px 15px;
            border-radius: 15px;
            word-wrap: break-word;
        }

        .message-bubble.own {
            background: linear-gradient(135deg, #10b981, #059669);
            color: white;
        }

        .message-bubble.other {
            background: rgba(71, 85, 105, 0.3);
            color: #f1f5f9;
        }

        .message-time {
            font-size: 11px;
            color: #98a6bb;
            margin-top: 5px;
        }

        .message-sender {
            font-size: 12px;
            color: #98a6bb;
            margin-bottom: 5px;
            font-weight: 500;
        }

        .chat-footer {
            padding: 1.25rem 1.5rem;
            background: rgba(30, 41, 59, 0.95);
            border-top: 1px solid rgba(71, 85, 105, 0.3);
            display: flex;
            gap: 10px;
            flex-shrink: 0;
        }

        .chat-input {
            flex: 1;
            border: 1px solid rgba(71, 85, 105, 0.5);
            background: rgba(30, 41, 59, 0.8);
            color: #f1f5f9;
            border-radius: 25px;
            padding: 10px 15px;
            resize: none;
            max-height: 100px;
        }

        .chat-input:focus {
            background: rgba(30, 41, 59, 0.9);
            border-color: #10b981;
            box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.15);
            color: #f1f5f9;
            outline: none;
        }

        .chat-send-btn {
            border-radius: 50%;
            width: 45px;
            height: 45px;
            display: flex;
            align-items: center;
            justify-content: center;
            background: linear-gradient(135deg, #10b981, #059669);
            border: none;
            transition: all 0.3s ease;
        }

        .chat-send-btn:hover {
            transform: scale(1.05);
            box-shadow: 0 5px 15px rgba(16, 185, 129, 0.4);
        }

        .empty-chat {
            text-align: center;
            color: #98a6bb;
            margin-top: 50px;
        }

        .toast-container {
            position: fixed;
            right: 16px;
            bottom: 16px;
            z-index: 1200;
        }

        @media (max-width: 768px) {
            .chat-popup {
                width: 95%;
                height: 80vh;
            }
        }
    </style>
</head>
<body>
    <!-- Navigation loaded by staff-navbar.js -->

    <div class="container-fluid px-4 main-content">
        <!-- Page Header -->
        <div class="page-header mb-4">
            <h1 class="page-title">
                <i class="bi bi-bell me-2"></i>Notifications
                <small id="countInfo" class="text-muted"></small>
            </h1>
            <p class="page-subtitle">Recent notifications and alerts</p>
        </div>

        <div class="card">
            <div class="card-body">
                <div class="d-flex justify-content-between align-items-center mb-3">
                    <div class="muted">Staff notifications</div>
                    <div>
                        <button id="markAllBtn" class="btn btn-sm btn-primary">
                            <i class="bi bi-check-all me-2"></i>Mark all as read
                        </button>
                        <button id="refreshBtn" class="btn btn-sm btn-outline-success">
                            <i class="bi bi-arrow-clockwise me-2"></i>Refresh
                        </button>
                    </div>
                </div>

                <!-- Loading State -->
                <div id="loadingSpinner" class="text-center py-5">
                    <div class="spinner-border text-primary" role="status">
                        <span class="visually-hidden">Loading...</span>
                    </div>
                    <p class="mt-2 text-muted">Loading notifications...</p>
                </div>

                <div id="notificationsList" style="display: none;"></div>
                <div id="noNotifs" class="text-center muted mt-3 d-none">
                    <i class="bi bi-bell-slash" style="font-size: 3rem; opacity: 0.3;"></i>
                    <h5 class="mt-3">No Notifications</h5>
                    <p class="text-muted">You're all caught up!</p>
                </div>
            </div>
        </div>
    </div>

    <!-- Chat Popup -->
    <div class="chat-overlay" id="chatOverlay">
        <div class="chat-popup">
            <div class="chat-header">
                <div>
                    <h6 class="mb-0">
                        <i class="bi bi-chat-dots me-2"></i>
                        <span id="chatTitle">Support Chat</span>
                    </h6>
                    <small id="chatSubtitle" class="opacity-75"></small>
                </div>
                <button id="chatCloseBtn" class="btn btn-sm btn-light">
                    <i class="bi bi-x-lg"></i>
                </button>
            </div>
            <div class="chat-body" id="chatMessages">
                <div class="empty-chat">
                    <i class="bi bi-chat-text fs-1 opacity-50"></i>
                    <p class="mt-2">No messages yet</p>
                </div>
            </div>
            <div class="chat-footer">
                <textarea id="chatInput" class="chat-input" placeholder="Type your message..." rows="1"></textarea>
                <button id="chatSendBtn" class="btn chat-send-btn">
                    <i class="bi bi-send text-white"></i>
                </button>
            </div>
        </div>
    </div>

    <div class="toast-container" id="toastContainer"></div>

    <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/js/bootstrap.bundle.min.js"></script>
    <script src="js/staff-navbar.js"></script>
    <script>
        // API Configuration
        function getApiBaseUrl() {
            if (window.location.port === '8880' || window.location.port === '8881' || window.location.port === '8882') {
                return window.location.origin;
            }
            return window.API_BASE_URL || 'http://localhost:5000';
        }

        const API_BASE = getApiBaseUrl();
        const token = localStorage.getItem('staffJwtToken');
        
        console.log('Staff Notifications - API Base:', API_BASE);
        console.log('Staff Notifications - Token present:', !!token);
        
        // Check authentication
        if (!token) {
            console.error('No staff token found, redirecting to login');
            window.location.href = 'login.html';
        }

        // Global state
        let allNotifications = [];
        let currentChatComplaintId = null;
        let chatPollHandle = null;

        // DOM elements
        const elements = {
            loadingSpinner: document.getElementById('loadingSpinner'),
            notificationsList: document.getElementById('notificationsList'),
            noNotifs: document.getElementById('noNotifs'),
            markAllBtn: document.getElementById('markAllBtn'),
            refreshBtn: document.getElementById('refreshBtn'),
            countInfo: document.getElementById('countInfo'),
            toastContainer: document.getElementById('toastContainer'),
            chatOverlay: document.getElementById('chatOverlay'),
            chatCloseBtn: document.getElementById('chatCloseBtn'),
            chatSendBtn: document.getElementById('chatSendBtn'),
            chatInput: document.getElementById('chatInput'),
            chatMessages: document.getElementById('chatMessages'),
            chatTitle: document.getElementById('chatTitle'),
            chatSubtitle: document.getElementById('chatSubtitle')
        };

        // Main load function - Fixed to try the correct endpoints
        async function loadNotifications() {
            console.log('Loading notifications...');
            showLoading();

            try {
                // First try the general notifications endpoint (used by other frontends)
                let response = await fetch(`${API_BASE}/api/notifications`, {
                    headers: {
                        'Authorization': `Bearer ${token}`,
                        'Content-Type': 'application/json'
                    }
                });

                // If that fails, try the staff-specific endpoint
                if (!response.ok) {
                    console.log('General endpoint failed, trying staff endpoint...');
                    response = await fetch(`${API_BASE}/api/staff/notifications`, {
                        headers: {
                            'Authorization': `Bearer ${token}`,
                            'Content-Type': 'application/json'
                        }
                    });
                }

                console.log('Response status:', response.status);

                if (!response.ok) {
                    if (response.status === 401) {
                        console.error('Unauthorized, redirecting to login');
                        window.location.href = 'login.html';
                        return;
                    }
                    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
                }

                const text = await response.text();
                console.log('Raw response length:', text.length);
                
                try {
                    allNotifications = JSON.parse(text);
                    console.log('Successfully parsed notifications:', allNotifications.length);
                    
                    elements.countInfo.textContent = `(${allNotifications.length} total)`;
                    renderNotifications(allNotifications);
                    
                } catch (parseError) {
                    console.error('JSON parse error:', parseError);
                    console.error('Raw response:', text);
                    throw new Error('Invalid JSON response from server');
                }

            } catch (error) {
                console.error('Error loading notifications:', error);
                showError(`Failed to load notifications: ${error.message}`);
                
                elements.notificationsList.style.display = 'none';
                elements.noNotifs.classList.remove('d-none');
            } finally {
                hideLoading();
            }
        }

        // Render notifications
        function renderNotifications(items) {
            console.log('Rendering notifications:', items.length);
            
            elements.notificationsList.innerHTML = '';

            if (!items || items.length === 0) {
                elements.notificationsList.style.display = 'none';
                elements.noNotifs.classList.remove('d-none');
                return;
            }

            elements.notificationsList.style.display = 'block';
            elements.noNotifs.classList.add('d-none');

            items.forEach((n, index) => {
                const notifInfo = getNotificationInfo(n);
                const isPending = (n.status || '').toUpperCase() === 'PENDING';

                const row = document.createElement('div');
                row.className = `p-3 mb-2 notif-item ${isPending ? 'unread' : ''}`;

                if (notifInfo.icon === 'chat') {
                    row.classList.add('chat-message');
                }

                const iconClass = notifInfo.icon === 'chat' ? 'bi-chat-dots' :
                    notifInfo.icon === 'status' ? 'bi-info-circle' : 'bi-bell';

                let actionButtons = `<button class="btn btn-sm btn-outline-light mark-read-btn" data-id="${n.id}">Mark read</button>`;

                if (notifInfo.actionText && notifInfo.icon === 'chat') {
                    const complaintId = notifInfo.payload?.complaintId;
                    const ticketId = notifInfo.payload?.ticketId || `#${complaintId}`;
                    const customerName = notifInfo.payload?.senderName || 'Customer';
                    actionButtons = `
                        <button class="btn btn-sm btn-success me-2 chat-open-btn" 
                                data-complaint-id="${complaintId}"
                                data-ticket-id="${ticketId}"
                                data-customer-name="${customerName}">${notifInfo.actionText}</button>
                        ${actionButtons}
                    `;
                } else if (notifInfo.actionUrl && notifInfo.actionText) {
                    actionButtons = `
                        <a href="${notifInfo.actionUrl}" class="btn btn-sm btn-primary me-2">${notifInfo.actionText}</a>
                        ${actionButtons}
                    `;
                }

                let displayText = safePayloadText(n);
                if (notifInfo.payload && notifInfo.payload.senderName && notifInfo.payload.message) {
                    displayText = `${notifInfo.payload.senderName}: ${notifInfo.payload.message}`;
                }

                row.innerHTML = `
                    <div class="d-flex justify-content-between align-items-start">
                        <div class="flex-grow-1">
                            <div class="d-flex align-items-center mb-1">
                                <div class="notification-icon ${notifInfo.icon}">
                                    <i class="${iconClass} text-white"></i>
                                </div>
                                <div style="font-weight:600">${escapeHtml(notifInfo.title)}</div>
                            </div>
                            <div class="muted small">${formatTimeAgo(n.createdAt)}</div>
                            <div class="mt-1">${escapeHtml(displayText)}</div>
                            ${notifInfo.payload && notifInfo.payload.ticketId ? 
                                `<div class="small muted mt-1">Ticket: ${escapeHtml(notifInfo.payload.ticketId)}</div>` : ''}
                        </div>
                        <div class="text-end">
                            ${actionButtons}
                        </div>
                    </div>
                `;

                elements.notificationsList.appendChild(row);
            });

            // Attach event handlers
            attachEventHandlers();
        }

        // Attach event handlers
        function attachEventHandlers() {
            document.querySelectorAll('.mark-read-btn').forEach(btn => {
                btn.addEventListener('click', async (e) => {
                    e.stopPropagation();
                    const id = e.currentTarget.dataset.id;
                    await markAsRead(id);
                });
            });

            document.querySelectorAll('.chat-open-btn').forEach(btn => {
                btn.addEventListener('click', (e) => {
                    e.stopPropagation();
                    const complaintId = btn.dataset.complaintId;
                    const ticketId = btn.dataset.ticketId;
                    const customerName = btn.dataset.customerName;
                    openChatPopup(complaintId, ticketId, customerName);
                });
            });
        }

        // Get notification info
        function getNotificationInfo(n) {
            const payload = safeParsePayload(n);
            const templateKey = n.templateKey || '';

            let icon = 'default';
            let title = 'Notification';
            let actionUrl = null;
            let actionText = null;

            if (templateKey === 'new_chat_message') {
                icon = 'chat';
                title = 'New Chat Message';
                if (payload && payload.complaintId) {
                    actionText = 'Open Chat';
                }
            } else if (templateKey.includes('ticket') || templateKey.includes('assigned')) {
                icon = 'status';
                title = 'Ticket Assignment';
                if (payload && payload.complaintId) {
                    actionUrl = `ticket-detail.html?id=${payload.complaintId}`;
                    actionText = 'View Ticket';
                }
            } else if (templateKey.includes('status') || templateKey.includes('update')) {
                icon = 'status';
                title = 'Status Update';
                if (payload && payload.complaintId) {
                    actionUrl = `dashboard.html`;
                    actionText = 'View Dashboard';
                }
            }

            return { icon, title, actionUrl, actionText, payload };
        }

        // Safe parse payload
        function safeParsePayload(n) {
            if (!n) return null;
            const raw = n.payload || n.Payload || n.PayloadRaw || '';
            if (!raw) return null;
            try {
                return (typeof raw === 'string') ? JSON.parse(raw) : raw;
            } catch {
                return { text: raw };
            }
        }

        // Safe payload text
        function safePayloadText(n) {
            if (!n) return '';
            const raw = n.payload || n.Payload || n.PayloadRaw || '';
            if (!raw) return '';
            try {
                const obj = (typeof raw === 'string') ? JSON.parse(raw) : raw;
                return obj?.message || obj?.body || JSON.stringify(obj);
            } catch {
                return typeof raw === 'string' ? raw : JSON.stringify(raw);
            }
        }

        // Mark as read - Fixed to try both endpoints
        async function markAsRead(id) {
            try {
                console.log('Marking notification as read:', id);
                
                // Try general endpoint first (POST method like other frontends)
                let response = await fetch(`${API_BASE}/api/notifications/${id}/mark-read`, {
                    method: 'POST',
                    headers: {
                        'Authorization': `Bearer ${token}`,
                        'Content-Type': 'application/json'
                    }
                });

                // If that fails, try staff endpoint with PUT
                if (!response.ok) {
                    response = await fetch(`${API_BASE}/api/staff/notifications/${id}/mark-read`, {
                        method: 'PUT',
                        headers: {
                            'Authorization': `Bearer ${token}`,
                            'Content-Type': 'application/json'
                        }
                    });
                }

                if (response.ok) {
                    const notification = allNotifications.find(n => n.id === parseInt(id));
                    if (notification) {
                        notification.status = 'read';
                    }
                    renderNotifications(allNotifications);
                    showToast('Success', 'Notification marked as read', 'success');
                    
                    // Refresh navbar badge
                    if (window.staffNavbar && window.staffNavbar.refreshNotificationCount) {
                        window.staffNavbar.refreshNotificationCount();
                    }
                } else {
                    throw new Error(`Failed to mark as read: ${response.status}`);
                }
            } catch (error) {
                console.error('Error marking as read:', error);
                showToast('Error', 'Failed to mark as read', 'error');
            }
        }

        // Mark all as read
        async function markAllAsRead() {
            const btn = elements.markAllBtn;
            const originalText = btn.innerHTML;
            btn.disabled = true;
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Processing...';

            try {
                // Try general endpoint first
                let response = await fetch(`${API_BASE}/api/notifications/mark-all-read`, {
                    method: 'POST',
                    headers: {
                        'Authorization': `Bearer ${token}`,
                        'Content-Type': 'application/json'
                    }
                });

                // If that fails, try staff endpoint
                if (!response.ok) {
                    response = await fetch(`${API_BASE}/api/staff/notifications/mark-all-read`, {
                        method: 'PUT',
                        headers: {
                            'Authorization': `Bearer ${token}`,
                            'Content-Type': 'application/json'
                        }
                    });
                }

                if (response.ok) {
                    allNotifications.forEach(n => n.status = 'read');
                    renderNotifications(allNotifications);
                    showToast('Success', 'All notifications marked as read', 'success');
                    
                    // Refresh navbar badge
                    if (window.staffNavbar && window.staffNavbar.refreshNotificationCount) {
                        window.staffNavbar.refreshNotificationCount();
                    }
                } else {
                    throw new Error(`Failed to mark all as read: ${response.status}`);
                }
            } catch (error) {
                console.error('Error marking all as read:', error);
                showToast('Error', 'Failed to mark all as read', 'error');
            } finally {
                btn.disabled = false;
                btn.innerHTML = originalText;
            }
        }

        // Chat functions
        function openChatPopup(complaintId, ticketId, customerName) {
            currentChatComplaintId = complaintId;
            elements.chatTitle.textContent = `Support Chat - ${ticketId || `#${complaintId}`}`;
            elements.chatSubtitle.textContent = customerName ? `With ${customerName}` : 'Customer support';
            elements.chatOverlay.style.display = 'flex';
            loadChatMessages();
            startChatPolling();
            setTimeout(() => elements.chatInput.focus(), 100);
        }

        function closeChatPopup() {
            elements.chatOverlay.style.display = 'none';
            stopChatPolling();
            currentChatComplaintId = null;
            elements.chatMessages.innerHTML = `
                <div class="empty-chat">
                    <i class="bi bi-chat-text fs-1 opacity-50"></i>
                    <p class="mt-2">No messages yet</p>
                </div>
            `;
            elements.chatInput.value = '';
            elements.chatInput.style.height = 'auto';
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
                elements.chatMessages.innerHTML = '<p class="text-center text-danger">Error loading messages</p>';
            }
        }

        function renderChatMessages(messages) {
            const currentUserId = getCurrentUserId();

            if (!messages || messages.length === 0) {
                elements.chatMessages.innerHTML = `
                    <div class="empty-chat">
                        <i class="bi bi-chat-text fs-1 opacity-50"></i>
                        <p class="mt-2">No messages yet</p>
                    </div>
                `;
                return;
            }

            const wasAtBottom = elements.chatMessages.scrollHeight - elements.chatMessages.clientHeight <= elements.chatMessages.scrollTop + 1;

            elements.chatMessages.innerHTML = '';
            messages.forEach(message => {
                const isOwn = message.senderId === currentUserId &&
                    (message.senderType === 'Admin' || message.senderType === 'Agent' || message.senderType === 'SupportAgent');
                const messageEl = createChatMessageElement(message, isOwn);
                elements.chatMessages.appendChild(messageEl);
            });

            if (wasAtBottom || messages.length <= 5) {
                elements.chatMessages.scrollTop = elements.chatMessages.scrollHeight;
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
            const message = elements.chatInput.value.trim();

            if (!message || !currentChatComplaintId) return;

            elements.chatSendBtn.disabled = true;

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

                elements.chatInput.value = '';
                elements.chatInput.style.height = 'auto';
                await loadChatMessages();

            } catch (error) {
                console.error('Error sending message:', error);
                showToast('Error', 'Failed to send message', 'error');
            } finally {
                elements.chatSendBtn.disabled = false;
                elements.chatInput.focus();
            }
        }

        async function markChatMessagesRead() {
            if (!currentChatComplaintId) return;

            try {
                await fetch(`${API_BASE}/api/chat/${currentChatComplaintId}/mark-read`, {
                    method: 'POST',
                    headers: { Authorization: `Bearer ${token}` }
                });

                await loadNotifications();

            } catch (error) {
                console.error('Error marking chat messages as read:', error);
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

        // Utility functions
        function formatTimeAgo(dateString) {
            const date = new Date(dateString);
            const now = new Date();
            const diffInSeconds = Math.floor((now - date) / 1000);

            if (diffInSeconds < 60) return 'Just now';
            if (diffInSeconds < 3600) return `${Math.floor(diffInSeconds / 60)}m ago`;
            if (diffInSeconds < 86400) return `${Math.floor(diffInSeconds / 3600)}h ago`;
            if (diffInSeconds < 604800) return `${Math.floor(diffInSeconds / 86400)}d ago`;

            return date.toLocaleDateString();
        }

        function escapeHtml(s) {
            if (!s) return '';
            return String(s).replace(/[&<>"'`]/g, c => ({
                '&': '&amp;',
                '<': '&lt;',
                '>': '&gt;',
                '"': '&quot;',
                "'": '&#39;',
                "`": '&#96;'
            })[c]);
        }

        function showLoading() {
            elements.loadingSpinner.style.display = 'block';
            elements.notificationsList.style.display = 'none';
            elements.noNotifs.classList.add('d-none');
        }

        function hideLoading() {
            elements.loadingSpinner.style.display = 'none';
        }

        function showError(message) {
            showToast('Error', message, 'error');
        }

        function showToast(title, body, type = 'default') {
            const iconClass = type === 'success' ? 'bi-check-circle' :
                type === 'error' ? 'bi-exclamation-triangle' : 'bi-info-circle';

            const bgClass = type === 'success' ? 'text-bg-success' :
                type === 'error' ? 'text-bg-danger' : 'text-bg-dark';

            const toast = document.createElement('div');
            toast.className = `toast align-items-center ${bgClass} border-0 show`;
            toast.role = 'alert';

            toast.innerHTML = `
                <div class="d-flex">
                    <div class="toast-body">
                        <div class="d-flex align-items-center">
                            <i class="${iconClass} me-2"></i>
                            <div>
                                <strong>${escapeHtml(title)}</strong>
                                <div>${escapeHtml(body)}</div>
                            </div>
                        </div>
                    </div>
                    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
                </div>
            `;

            elements.toastContainer.appendChild(toast);
            setTimeout(() => toast.remove(), 5000);
        }

        // Event listeners and initialization
        document.addEventListener('DOMContentLoaded', function() {
            console.log('DOM loaded, setting up staff notifications...');

            // Main buttons
            elements.markAllBtn.addEventListener('click', markAllAsRead);
            elements.refreshBtn.addEventListener('click', loadNotifications);

            // Chat events
            elements.chatCloseBtn.addEventListener('click', closeChatPopup);
            elements.chatSendBtn.addEventListener('click', sendChatMessage);

            elements.chatInput.addEventListener('keydown', (e) => {
                if (e.key === 'Enter' && !e.shiftKey) {
                    e.preventDefault();
                    sendChatMessage();
                }
            });

            elements.chatInput.addEventListener('input', () => {
                elements.chatInput.style.height = 'auto';
                elements.chatInput.style.height = Math.min(elements.chatInput.scrollHeight, 100) + 'px';
            });

            elements.chatOverlay.addEventListener('click', (e) => {
                if (e.target === elements.chatOverlay) {
                    closeChatPopup();
                }
            });

            document.addEventListener('keydown', (e) => {
                if (e.key === 'Escape' && elements.chatOverlay.style.display === 'flex') {
                    closeChatPopup();
                }
            });

            // Start loading notifications
            loadNotifications();
        });

        // Auto-refresh every 30 seconds
        setInterval(loadNotifications, 30000);

        console.log('Staff notifications script loaded successfully');
    </script>
</body>
</html>