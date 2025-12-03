const API_BASE = window.API_BASE_URL || 'http://localhost:5000';
const token = localStorage.getItem('adminJwtToken');
if (!token) { window.location.href = 'index.html'; }

const tbody = document.getElementById('requestsTbody');
const modal = new bootstrap.Modal(document.getElementById('requestModal'));
let currentReq = null;

async function loadRequests(){
  try{
    const res = await fetch(`${API_BASE}/api/admin/status-requests`, { headers: { Authorization: `Bearer ${token}` } });
    if (!res.ok) {
      const txt = await res.text();
      throw new Error(`Failed to load requests: ${res.status} ${res.statusText} ${txt}`);
    }
    const items = await res.json();
    render(items);
  }catch(e){ console.error(e); tbody.innerHTML = `<tr><td colspan="7">Could not load requests: ${escapeHtml(e.message)}</td></tr>`; }
}

function render(items){
  tbody.innerHTML = '';
  if (!items || items.length===0) { tbody.innerHTML = '<tr><td colspan="7">No requests</td></tr>'; return; }
  items.forEach(it=>{
    const tr = document.createElement('tr');
    tr.innerHTML = `<td>${it.id}</td><td>${it.complaintId}</td><td>${it.requestedStatus}</td><td>${it.requestedByUserId}</td><td>${new Date(it.createdAt).toLocaleString()}</td><td>${it.processedAt? new Date(it.processedAt).toLocaleString() : 'Pending'}</td><td><button class="btn btn-sm btn-primary view-btn" data-id="${it.id}">View</button></td>`;
    tbody.appendChild(tr);
  });
  document.querySelectorAll('.view-btn').forEach(b=> b.addEventListener('click', ()=> openRequest(b.dataset.id)));
}

async function openRequest(id){
  try{
    const res = await fetch(`${API_BASE}/api/admin/status-requests/${id}`, { headers:{ Authorization:`Bearer ${token}` } });
    if (!res.ok) {
      const txt = await res.text();
      throw new Error(`Failed to load request ${id}: ${res.status} ${res.statusText} ${txt}`);
    }
    const it = await res.json();
    currentReq = it;
    document.getElementById('modalReqId').textContent = it.id;
    document.getElementById('modalComplaintId').textContent = it.complaintId;
    document.getElementById('modalRequestedStatus').textContent = it.requestedStatus;
    document.getElementById('modalNotesText').textContent = it.notes || '';
    document.getElementById('modalRequestedBy').textContent = it.requestedByUserId;
    document.getElementById('modalCreatedAt').textContent = new Date(it.createdAt).toLocaleString();
    document.getElementById('modalProcessed').textContent = it.processedAt? new Date(it.processedAt).toLocaleString(): 'Pending';
    document.getElementById('processNotes').value = '';
    document.getElementById('processError').classList.add('d-none');
    modal.show();
  }catch(e){ console.error(e); alert('Could not load request: ' + e.message); }
}

document.getElementById('processBtn').addEventListener('click', async ()=>{
  if (!currentReq) return;
  const decision = document.getElementById('processDecision').value;
  const adminNotes = document.getElementById('processNotes').value.trim();
  const errEl = document.getElementById('processError'); errEl.classList.add('d-none');
  const btn = document.getElementById('processBtn'); btn.disabled = true; btn.textContent = 'Processing...';
  try{
    const res = await fetch(`${API_BASE}/api/admin/status-requests/${currentReq.id}/process`, {
      method: 'POST', headers: { 'Content-Type':'application/json', Authorization:`Bearer ${token}` },
      body: JSON.stringify({ decision, adminNotes })
    });
    if (!res.ok){ const t = await res.text(); throw new Error(`Server returned ${res.status} ${res.statusText}: ${t}`); }
    modal.hide();
    // reload list and close
    await loadRequests();
  }catch(e){ console.error(e); errEl.textContent = e.message || 'Failed to process'; errEl.classList.remove('d-none'); }
  finally{ btn.disabled = false; btn.textContent = 'Process'; }
});

// helper to escape html for safe messages
function escapeHtml(s){ if (!s) return ''; return String(s).replace(/[&<>"'`]/g, c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;',"`":'&#96;'})[c]); }

// initial load and open by id if provided
(async ()=>{
  await loadRequests();
  const params = new URLSearchParams(window.location.search);
  const reqId = params.get('id');
  if (reqId) {
    // try to open the request modal for this id
    openRequest(reqId);
  }
})();
