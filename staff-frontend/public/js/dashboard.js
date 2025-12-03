// public/js/dashboard.js

// --- CONFIGURATION ---
const API_BASE = 'http://localhost:5000/api'; // Change if needed
let currentPage = 1;
const pageSize = 10;
let currentOpenTicketId = null; // Tracks which ticket is open in the modal

// --- 1. HELPER: AUTH FETCH (Replaces api.js) ---
async function fetchWithAuth(endpoint, options = {}) {
    const token = localStorage.getItem('staffJwtToken');

    // Redirect if no token
    if (!token) {
        window.location.href = 'login.html';
        return null;
    }

    const defaultHeaders = {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
    };

    options.headers = { ...defaultHeaders, ...options.headers };

    try {
        const response = await fetch(`${API_BASE}${endpoint}`, options);

        if (response.status === 401) {
            logout(); // Token expired
            return null;
        }
        return response;
    } catch (error) {
        console.error("API Error:", error);
        return null;
    }
}

// --- 2. INITIALIZATION ---
document.addEventListener('DOMContentLoaded', () => {
    // Set user name
    const savedUser = localStorage.getItem('savedStaffUsername');
    if (savedUser) document.getElementById('staffNameDisplay').innerText = savedUser;

    loadDashboardStats();
    loadTickets();

    // Refresh button logic
    document.getElementById('refreshBtn').addEventListener('click', () => {
        loadDashboardStats();
        loadTickets();
    });
});

// --- 3. LOAD STATS ---
async function loadDashboardStats() {
    const response = await fetchWithAuth('/Staff/dashboard/stats');
    if (!response || !response.ok) return;

    const data = await response.json();
    document.getElementById('metric-total').innerText = data.totalTickets || 0;
    document.getElementById('metric-open').innerText = data.pendingTickets || 0;
    document.getElementById('metric-progress').innerText = data.inProgressTickets || 0;
    document.getElementById('metric-resolved').innerText = data.resolvedToday || 0;
}

// --- 4. LOAD TICKETS (TABLE) ---
let currentStatusFilter = ''; // Store current filter globally

async function filterTable(status) {
    currentStatusFilter = status;
    currentPage = 1;
    loadTickets();
}

async function loadTickets() {
    const tbody = document.getElementById('ticketTableBody');
    tbody.innerHTML = '<tr><td colspan="7" class="text-center py-4 text-muted"><div class="spinner-border text-primary"></div></td></tr>';

    const priority = document.getElementById('filterPriority').value;
    const search = document.getElementById('searchInput').value;

    // Build Query
    let query = `/Staff/tickets?Page=${currentPage}&PageSize=${pageSize}`;
    if (currentStatusFilter) query += `&Status=${currentStatusFilter}`;
    if (priority) query += `&Priority=${priority}`;
    if (search) query += `&SearchTerm=${search}`;

    const response = await fetchWithAuth(query);
    if (!response || !response.ok) {
        tbody.innerHTML = '<tr><td colspan="7" class="text-center py-4 text-danger">Error loading tickets.</td></tr>';
        return;
    }

    const result = await response.json();
    const tickets = result.data || [];
    const totalRecords = result.totalRecords || 0;

    renderTable(tickets);
    updatePagination(totalRecords);
}

function renderTable(tickets) {
    const tbody = document.getElementById('ticketTableBody');
    tbody.innerHTML = '';

    if (tickets.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" class="text-center py-4 text-muted">No tickets found.</td></tr>';
        return;
    }

    tickets.forEach(t => {
        // We add onclick="openModal(...)" to the ROW so it behaves like a "Motel"
        const row = `
            <tr style="cursor:pointer" onclick="openTicketModal(${t.id})">
                <td><span class="text-white fw-bold">${t.ticketId}</span></td>
                <td>${t.shortDescription || 'No Subject'}</td>
                <td>${t.merchantName || 'Unknown'}</td>
                <td>${new Date(t.createdAt).toLocaleDateString()}</td>
                <td>${getPriorityBadge(t.priority)}</td>
                <td>${getStatusBadge(t.status)}</td>
                <td class="text-end">
                    <button class="btn btn-sm btn-outline-primary"><i class="bi bi-eye"></i></button>
                </td>
            </tr>
        `;
        tbody.innerHTML += row;
    });
}

// --- 5. THE MODAL LOGIC (The "Motel") ---
async function openTicketModal(id) {
    currentOpenTicketId = id;

    // 1. Fetch Details
    const response = await fetchWithAuth(`/Staff/tickets/${id}`);
    if (!response || !response.ok) {
        alert("Could not load ticket details.");
        return;
    }
    const ticket = await response.json();

    // 2. Populate Modal HTML
    document.getElementById('modalTicketTitle').innerText = `Ticket #${ticket.ticketId}`;
    document.getElementById('modalTicketSub').innerText = ticket.categoryName || 'General Issue';
    document.getElementById('modalDescription').innerText = ticket.description || ticket.shortDescription || 'No description provided.';

    // Populate Sidebar Details
    document.getElementById('modalMerchant').innerText = ticket.merchantName;
    document.getElementById('modalPriority').innerHTML = getPriorityBadge(ticket.priority);
    document.getElementById('modalCreated').innerText = new Date(ticket.createdAt).toLocaleString();

    // Set Status Dropdown to current status
    document.getElementById('modalStatusSelect').value = ticket.status;
    document.getElementById('modalNoteInput').value = ""; // Clear note

    // 3. Populate History (Timeline)
    // Note: You might need a separate endpoint for history, or it might be in the ticket object
    // Assuming ticket.history exists based on your Controller logic
    renderHistory(id);

    // 4. Show Modal
    const modal = new bootstrap.Modal(document.getElementById('ticketDetailModal'));
    modal.show();
}

async function renderHistory(id) {
    const historyContainer = document.getElementById('modalHistory');
    historyContainer.innerHTML = '<small class="text-muted">Loading history...</small>';

    // Fetch history specifically
    const response = await fetchWithAuth(`/Staff/tickets/${id}/history`);
    if (response && response.ok) {
        const history = await response.json();
        historyContainer.innerHTML = '';

        if (history.length === 0) {
            historyContainer.innerHTML = '<small class="text-muted">No history yet.</small>';
            return;
        }

        history.forEach(h => {
            const item = `
                <div class="border-start border-secondary ps-3 pb-3">
                    <small class="text-muted">${new Date(h.updatedAt).toLocaleString()}</small>
                    <div class="text-white">Status: <strong>${h.status}</strong></div>
                    <div class="text-muted small">${h.notes || ''}</div>
                    <small class="text-primary fst-italic">by ${h.updatedByUsername || 'System'}</small>
                </div>
            `;
            historyContainer.innerHTML += item;
        });
    }
}

// --- 6. UPDATE TICKET (Inside Modal) ---
async function updateTicketStatus() {
    if (!currentOpenTicketId) return;

    const newStatus = document.getElementById('modalStatusSelect').value;
    const note = document.getElementById('modalNoteInput').value;

    const payload = {
        NewStatus: newStatus,
        InternalNotes: note
    };

    const response = await fetchWithAuth(`/Staff/tickets/${currentOpenTicketId}/status`, {
        method: 'PUT',
        body: JSON.stringify(payload)
    });

    if (response && response.ok) {
        // Close modal and refresh table
        const modalEl = document.getElementById('ticketDetailModal');
        const modal = bootstrap.Modal.getInstance(modalEl);
        modal.hide();

        loadTickets(); // Refresh table
        loadDashboardStats(); // Refresh stats
    } else {
        alert("Failed to update ticket.");
    }
}

// --- 7. UTILS ---
function changePage(dir) {
    if (dir === -1 && currentPage > 1) currentPage--;
    else if (dir === 1) currentPage++; // Ideally check total pages

    document.getElementById('pageInfo').innerText = `Page ${currentPage}`;
    loadTickets();
}

function getStatusBadge(status) {
    let color = 'secondary';
    if (status === 'Open') color = 'warning text-dark';
    if (status === 'In-Progress') color = 'info text-dark';
    if (status === 'Resolved') color = 'success';
    if (status === 'Closed') color = 'secondary';
    return `<span class="badge bg-${color}">${status}</span>`;
}

function getPriorityBadge(p) {
    let color = 'secondary';
    if (p === 'High' || p === 'Urgent') color = 'danger';
    if (p === 'Normal') color = 'primary';
    return `<span class="badge bg-${color}">${p}</span>`;
}

function logout() {
    localStorage.removeItem('staffJwtToken');
    window.location.href = 'login.html';
}