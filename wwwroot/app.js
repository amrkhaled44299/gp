const API_BASE = 'http://localhost:5188/api';

const storage = {
  get token() { return localStorage.getItem('parkiq_token'); },
  set token(v) { v ? localStorage.setItem('parkiq_token', v) : localStorage.removeItem('parkiq_token'); },
  get user() { return JSON.parse(localStorage.getItem('parkiq_user') || 'null'); },
  set user(v) { v ? localStorage.setItem('parkiq_user', JSON.stringify(v)) : localStorage.removeItem('parkiq_user'); },
  get bookingId() { return localStorage.getItem('parkiq_booking_id'); },
  set bookingId(v) { v ? localStorage.setItem('parkiq_booking_id', v) : localStorage.removeItem('parkiq_booking_id'); },
  clear() { this.token = null; this.user = null; this.bookingId = null; }
};

async function api(path, options = {}) {
  const headers = { 'Content-Type': 'application/json', ...options.headers };
  if (storage.token) headers['Authorization'] = `Bearer ${storage.token}`;
  const res = await fetch(`${API_BASE}${path}`, { ...options, headers });
  const data = await res.json().catch(() => ({}));
  if (!res.ok) throw new Error(data.message || data.title || 'Request failed');
  return data;
}

function toast(msg, type = 'info') {
  const el = document.getElementById('pkToast');
  el.className = `toast align-items-center text-bg-${type === 'error' ? 'danger' : type === 'success' ? 'success' : 'primary'} border-0 show`;
  el.querySelector('.toast-body').textContent = msg;
  bootstrap.Toast.getOrCreateInstance(el).show();
}

function updateAuthUI() {
  const loggedOut = document.getElementById('authLoggedOut');
  const loggedIn = document.getElementById('authLoggedIn');
  const user = storage.user;
  if (user) {
    loggedOut.classList.add('d-none');
    loggedIn.classList.remove('d-none');
    document.getElementById('userDisplayName').textContent = user.fullName;
    document.getElementById('walletBalance').textContent = `$${Number(user.walletBalance).toFixed(2)}`;
  } else {
    loggedOut.classList.remove('d-none');
    loggedIn.classList.add('d-none');
  }
}

function saveSession(auth) {
  storage.token = auth.token;
  storage.user = { userId: auth.userId, fullName: auth.fullName, email: auth.email, walletBalance: auth.walletBalance };
  updateAuthUI();
}

async function refreshProfile() {
  if (!storage.token) return;
  try {
    const profile = await api('/auth/me');
    storage.user = { userId: profile.userId, fullName: profile.fullName, email: profile.email, walletBalance: profile.walletBalance };
    updateAuthUI();
  } catch { storage.clear(); updateAuthUI(); }
}

document.getElementById('loginForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  const fd = new FormData(e.target);
  try {
    const auth = await api('/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email: fd.get('email'), password: fd.get('password') })
    });
    saveSession(auth);
    bootstrap.Modal.getInstance(document.getElementById('loginModal')).hide();
    e.target.reset();
    toast(`Welcome back, ${auth.fullName}!`, 'success');
  } catch (err) { toast(err.message, 'error'); }
});

document.getElementById('registerForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  const fd = new FormData(e.target);
  if (fd.get('password') !== fd.get('confirmPassword')) {
    toast('Passwords do not match.', 'error');
    return;
  }
  try {
    const auth = await api('/auth/register', {
      method: 'POST',
      body: JSON.stringify({
        fullName: fd.get('fullName'),
        email: fd.get('email'),
        password: fd.get('password')
      })
    });
    saveSession(auth);
    bootstrap.Modal.getInstance(document.getElementById('registerModal')).hide();
    e.target.reset();
    toast('Account created successfully!', 'success');
  } catch (err) { toast(err.message, 'error'); }
});

document.getElementById('logoutBtn').addEventListener('click', () => {
  storage.clear();
  updateAuthUI();
  toast('Logged out.', 'info');
});

function getSelectedSlot() {
  const slot = document.querySelector('.pk-slot.selected span');
  return slot ? slot.textContent : null;
}

function getDurationHours() {
  const map = { d1h: 1, d2h: 2, d4h: 4, dDay: 24 };
  const checked = document.querySelector('input[name="duration"]:checked');
  return checked ? (map[checked.id] || 2) : 2;
}

document.getElementById('bookingForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  if (!storage.token) {
    toast('Please log in to book a slot.', 'error');
    bootstrap.Modal.getOrCreateInstance(document.getElementById('loginModal')).show();
    return;
  }
  const fd = new FormData(e.target);
  try {
    const booking = await api('/bookings', {
      method: 'POST',
      body: JSON.stringify({
        fullName: fd.get('fullName'),
        carPlate: fd.get('carPlate'),
        vehicleType: fd.get('vehicleType'),
        parkingZone: fd.get('parkingZone'),
        slotCode: getSelectedSlot(),
        date: fd.get('date'),
        arrivalTime: fd.get('arrivalTime'),
        durationHours: getDurationHours(),
        specialRequests: fd.get('specialRequests') || null
      })
    });
    storage.bookingId = booking.id;
    await loadPaymentSummary(booking.id);
    toast(`Reservation ${booking.reference} confirmed!`, 'success');
    document.getElementById('payment').scrollIntoView({ behavior: 'smooth' });
  } catch (err) { toast(err.message, 'error'); }
});

async function loadPaymentSummary(bookingId) {
  const s = await api(`/bookings/${bookingId}/summary`);
  document.getElementById('receiptId').textContent = `#${s.reference}`;
  document.getElementById('receiptSlot').textContent = s.slotDisplay;
  document.getElementById('receiptDuration').textContent = `${s.durationHours} Hour${s.durationHours > 1 ? 's' : ''}`;
  document.getElementById('receiptDateTime').textContent = s.dateTimeDisplay;
  document.getElementById('receiptVehicle').textContent = s.vehicleDisplay;
  document.getElementById('receiptRate').textContent = `$${s.hourlyRate.toFixed(2)} / hour`;
  document.getElementById('receiptSubtotal').textContent = `$${s.subtotal.toFixed(2)}`;
  document.getElementById('receiptFee').textContent = `$${s.serviceFee.toFixed(2)}`;
  document.getElementById('receiptTotal').textContent = `$${s.total.toFixed(2)}`;
}

document.querySelectorAll('[data-pay-method]').forEach(btn => {
  btn.addEventListener('click', async () => {
    if (!storage.token) {
      toast('Please log in to pay.', 'error');
      bootstrap.Modal.getOrCreateInstance(document.getElementById('loginModal')).show();
      return;
    }
    const bookingId = storage.bookingId;
    if (!bookingId) {
      toast('Create a booking first.', 'error');
      document.getElementById('booking').scrollIntoView({ behavior: 'smooth' });
      return;
    }
    try {
      const payment = await api('/payments', {
        method: 'POST',
        body: JSON.stringify({ bookingId: Number(bookingId), method: btn.dataset.payMethod })
      });
      await refreshProfile();
      toast(`Payment successful! Transaction ${payment.transactionId}`, 'success');
    } catch (err) { toast(err.message, 'error'); }
  });
});

updateAuthUI();
refreshProfile();
if (storage.bookingId) loadPaymentSummary(storage.bookingId).catch(() => {});

async function loadDashboardStats() {
  try {
    const stats = await api('/slots/stats');
    
    document.getElementById('stat-total').textContent = stats.totalSlots;
    document.getElementById('stat-available').textContent = stats.available;
    document.getElementById('stat-occupied').textContent = stats.occupied;
    document.getElementById('stat-reserved').textContent = stats.reserved;
    
    document.getElementById('legend-available').textContent = stats.available;
    document.getElementById('legend-occupied').textContent = stats.occupied;
    document.getElementById('legend-reserved').textContent = stats.reserved;
    
    if (stats.totalSlots > 0) {
      const pAvail = ((stats.available / stats.totalSlots) * 100).toFixed(1);
      const pOcc = ((stats.occupied / stats.totalSlots) * 100).toFixed(1);
      const pRes = ((stats.reserved / stats.totalSlots) * 100).toFixed(1);
      
      document.getElementById('pct-available-text').textContent = pAvail + '%';
      document.getElementById('pct-available-bar').style.width = pAvail + '%';
      
      document.getElementById('pct-occupied-text').textContent = pOcc + '%';
      document.getElementById('pct-occupied-bar').style.width = pOcc + '%';
      
      document.getElementById('pct-reserved-text').textContent = pRes + '%';
      document.getElementById('pct-reserved-bar').style.width = pRes + '%';
    }
  } catch (err) {
    console.error('Failed to load stats:', err);
  }
}

async function loadSlots(floor = 'Level B1') {
  const container = document.getElementById('slotsContainer');
  if (!container) return;
  
  try {
    const slots = await api(`/slots?floor=${encodeURIComponent(floor)}`);
    
    const rows = {};
    slots.forEach(slot => {
      const row = slot.code.charAt(0);
      if (!rows[row]) rows[row] = [];
      rows[row].push(slot);
    });
    
    let html = '<div class="pk-road-label mb-3"><span>← ENTRANCE / EXIT →</span></div>';
    
    const rowKeys = Object.keys(rows).sort();
    rowKeys.forEach((row, index) => {
      html += `
        <div class="pk-slots-row mb-2">
          <div class="pk-row-label">${row}</div>
          <div class="pk-slots-grid">
      `;
      
      rows[row].forEach(slot => {
        const statusClass = slot.status.toLowerCase();
        const iconClass = statusClass === 'available' ? 'bi-car-front' : 'bi-car-front-fill';
        const title = `${slot.code} - ${slot.status}`;
        html += `
          <div class="pk-slot ${statusClass}" title="${title}" data-code="${slot.code}" data-zone="${slot.zone}">
            <i class="bi ${iconClass}"></i><span>${slot.code}</span>
          </div>
        `;
      });
      
      html += `
          </div>
        </div>
      `;
      
      if (index < rowKeys.length - 1) {
        html += '<div class="pk-road-divider my-3"></div>';
      }
    });
    
    container.innerHTML = html || '<div class="text-center text-muted py-5">No slots available on this floor.</div>';
    
    document.querySelectorAll('.pk-slot.available').forEach(slot => {
      slot.addEventListener('click', function () {
        document.querySelectorAll('.pk-slot').forEach(s => s.classList.remove('selected'));
        this.classList.add('selected');
        
        const zone = this.dataset.zone;
        const select = document.querySelector('select[name="parkingZone"]');
        for (let i = 0; i < select.options.length; i++) {
          if (select.options[i].text.includes(zone) || select.options[i].text.includes(floor)) {
            select.selectedIndex = i;
            break;
          }
        }
      });
    });
    
  } catch (err) {
    console.error('Failed to load slots:', err);
    container.innerHTML = '<div class="text-center text-danger py-5">Failed to load parking layout.</div>';
  }
}

document.querySelectorAll('.pk-floor-btn').forEach(btn => {
  btn.addEventListener('click', function () {
    document.querySelectorAll('.pk-floor-btn').forEach(b => b.classList.remove('active'));
    this.classList.add('active');
    loadSlots(this.textContent.trim());
  });
});

loadDashboardStats();
loadSlots();
