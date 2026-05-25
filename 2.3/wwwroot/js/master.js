const API_URL = '';
let _allStyles = [];

async function api(method, endpoint, body = null) {
    const options = { method, headers: { 'Content-Type': 'application/json' } };
    if (body) options.body = JSON.stringify(body);
    const response = await fetch(`${API_URL}${endpoint}`, options);
    if (!response.ok) {
        const errText = await response.text();
        toast(`Помилка: ${errText}`, true);
        throw new Error(errText);
    }
    if (response.status === 204) return null;
    return await response.json();
}

function toast(msg, isError = false) {
    const t = document.getElementById('toast');
    if (!t) return;
    t.innerText = msg;
    t.style.borderLeft = isError ? '4px solid #ff4a4a' : '4px solid var(--neon-lime)';
    t.classList.add('show');
    setTimeout(() => t.classList.remove('show'), 3500);
}

function closeMasterModal(id) { document.getElementById(id).classList.remove('open'); }

async function onMasterChanged() {
    const rawMasterId = document.getElementById('current-master-select').value;
    const cleanId = parseInt(rawMasterId);
    if (!cleanId || isNaN(cleanId)) return;

    try {
        const [sessions, sketches] = await Promise.all([
            api('GET', '/api/Sessions'),
            api('GET', '/api/Sketches')
        ]);
        const masterSessions = sessions.filter(s => s.masterId === cleanId || (s.master && s.master.id === cleanId));
        const masterSketches = sketches.filter(sk => sk.master && sk.master.id === cleanId);

        renderMasterSessions(masterSessions);
        renderMasterSketches(masterSketches);
    } catch (err) {
        console.error("Помилка завантаження даних майстра:", err);
    }
}

async function initMasterPage() {
    try {
        const [masters, styles] = await Promise.all([
            api('GET', '/api/Masters'),
            api('GET', '/api/Styles')
        ]);
        _allStyles = styles;
        const masterSelect = document.getElementById('current-master-select');
        if (masterSelect) {
            masterSelect.innerHTML = masters.map(m => `<option value="${m.id}">${m.name}</option>`).join('');
        }
        const styleSelect = document.getElementById('skStyle');
        if (styleSelect) {
            styleSelect.innerHTML = styles.map(s => `<option value="${s.id}">${s.name}</option>`).join('');
        }
        onMasterChanged();
    } catch (err) { console.error(err); }
}

function renderMasterSessions(sessions) {
    const tbody = document.getElementById('t-master-sessions');
    if (!tbody) return;
    if (!sessions || sessions.length === 0) {
        tbody.innerHTML = `<tr><td colspan="4" style="text-align:center;color:var(--ink-muted);">У вас немає запланованих сеансів.</td></tr>`; return;
    }
    tbody.innerHTML = sessions.map(s => {
        const statusUa = { Pending: 'Очікує', Confirmed: 'Підтверджено', Cancelled: 'Скасовано', Completed: 'Завершено' };
        return `
        <tr>
            <td><strong>${s.client ? s.client.name : 'Гість'}</strong><br><small>${s.client ? s.client.phone : ''}</small></td>
            <td><span class="mono-date">${new Date(s.scheduledAt).toLocaleString('uk-UA', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })}</span></td>
            <td><span class="master-tag" style="background:${s.status === 'Confirmed' ? 'var(--pistachio)' : s.status === 'Pending' ? 'var(--lavender)' : 'var(--linen)'}; color:var(--ink); font-weight:700;">${statusUa[s.status] || s.status}</span></td>
            <td>
                <button class="btn-sm" style="background:var(--ink); color:var(--canvas); padding:0.3rem 0.6rem; font-size:0.8rem;" onclick="openRescheduleModal(${s.id}, '${s.scheduledAt}')">🗓️ Перенести</button>
            </td>
        </tr>`;
    }).join('');
}

function renderMasterSketches(sketches) {
    const container = document.getElementById('master-sketches-list');
    if (!container) return;
    if (!sketches || sketches.length === 0) {
        container.innerHTML = `<div style="text-align:center; padding:2rem; color:var(--ink-muted);">Ескізів ще немає.</div>`; return;
    }
    container.innerHTML = sketches.map(sk => {
        const currentStyle = sk.style ? sk.style.name : 'Вільний стиль';
        return `
            <div class="sketch-card-mini">
                ${sk.imageUrl ? `<img src="${sk.imageUrl}" alt="" />` : `<div class="no-img">🌿</div>`}
                <div style="flex-grow:1; margin-left:1rem;">
                    <div style="font-weight:700; font-size:0.95rem;">${sk.name}</div>
                    <div style="font-size:0.8rem; color:var(--ink-muted);">${currentStyle}</div>
                </div>
                <span class="master-tag" style="background:${sk.isApproved ? 'var(--pistachio)' : 'var(--lavender)'}; color:var(--ink); font-weight:700;">${sk.isApproved ? 'Опубліковано' : 'Модерація'}</span>
            </div>`;
    }).join('');
}

function openMasterModal(id) { document.getElementById(id).classList.add('open'); }
function openAddSketchModal() { openMasterModal('addSketchModal'); }

async function saveNewMasterSketch() {
    const masterId = document.getElementById('current-master-select').value;
    const name = document.getElementById('skName').value.trim();
    const description = document.getElementById('skDesc').value.trim();
    const styleId = document.getElementById('skStyle').value;
    const fileInput = document.getElementById('skFile').files[0];

    const cleanMasterId = parseInt(masterId);
    if (!cleanMasterId || isNaN(cleanMasterId)) { toast('Оберіть майстра!', true); return; }
    if (!name) { toast('Вкажіть назву ескізу!', true); return; }
    if (!fileInput) { toast('Будь ласка, оберіть файл зображення!', true); return; }

    const btn = document.querySelector('#addSketchModal .btn-submit');
    if (btn) { btn.disabled = true; btn.innerText = 'Завантаження...'; }

    try {
        let photoUrl = null;
        const fd = new FormData();
        fd.append('file', fileInput);
        const uploadRes = await fetch('/api/Masters/upload-photo', { method: 'POST', body: fd });
        if (uploadRes.ok) {
            const uploadData = await uploadRes.json();
            photoUrl = uploadData.photoUrl;
        } else { throw new Error('Не вдалося завантажити зображення.'); }

        await api('POST', '/api/Sketches', {
            name: name, description: description, masterId: cleanMasterId, styleId: styleId ? parseInt(styleId) : null, imageUrl: photoUrl
        });

        toast('Ескіз надіслано адміну на модерацію 🌾');
        closeMasterModal('addSketchModal');
        document.getElementById('skName').value = ''; document.getElementById('skDesc').value = '';
        document.getElementById('skFile').value = ''; document.getElementById('skStyle').value = '';
        onMasterChanged();
    } catch (err) { console.error(err); }
    finally { if (btn) { btn.disabled = false; btn.innerText = 'Надіслати на модерацію'; } }
}

function openRescheduleModal(sessionId, currentIsoDate) {
    document.getElementById('reschedule-session-id').value = sessionId;
    if (currentIsoDate) {
        const localDate = new Date(currentIsoDate);
        localDate.setMinutes(localDate.getMinutes() - localDate.getTimezoneOffset());
        document.getElementById('reschedule-new-time').value = localDate.toISOString().slice(0, 16);
    }
    document.getElementById('rescheduleModal').classList.add('open');
}

async function saveReschedule() {
    const id = document.getElementById('reschedule-session-id').value;
    const newTime = document.getElementById('reschedule-new-time').value;
    if (!newTime) { toast('Будь ласка, оберіть час!', true); return; }

    // Зберігаємо локальний час без UTC-корекції 'Z'
    const localDate = new Date(newTime);
    const isoDate = new Date(localDate.getTime() - localDate.getTimezoneOffset() * 60000).toISOString().slice(0, -1);

    try {
        const response = await fetch(`/api/Sessions/${id}/reschedule`, {
            method: 'PATCH',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(isoDate) // Надсилаємо строго чистий рядок дати
        });

        if (response.ok) {
            toast('Сеанс успішно перенесено! ✨');
            closeMasterModal('rescheduleModal');
            onMasterChanged();
        } else {
            const errText = await response.text();
            toast(`Помилка: ${errText}`, true);
        }
    } catch (err) { console.error(err); }
}

function initMasterCursor() {
    const cursor = document.getElementById('cursor'); const dot = document.getElementById('cursorDot');
    if (!cursor || !dot) return;
    document.addEventListener('mousemove', (e) => {
        cursor.style.left = e.clientX + 'px'; cursor.style.top = e.clientY + 'px';
        dot.style.left = e.clientX + 'px'; dot.style.top = e.clientY + 'px';
    });
    document.addEventListener('mouseover', (e) => {
        if (e.target.tagName === 'OPTION') return;
        if (e.target.matches('button, a, select, input, textarea, td, label')) cursor.style.transform = 'translate(-50%, -50%) scale(1.4)';
    });
    document.addEventListener('mouseout', (e) => {
        if (e.target.tagName === 'OPTION') return;
        if (e.target.matches('button, a, select, input, textarea, td, label')) cursor.style.transform = 'translate(-50%, -50%) scale(1)';
    });
}

document.addEventListener('DOMContentLoaded', () => { initMasterPage(); initMasterCursor(); });