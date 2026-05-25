const API_URL = '';
let _editMasterId = null;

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

function closeAdminModal(id) { document.getElementById(id).classList.remove('open'); }
function closeModal(id) { document.getElementById(id).classList.remove('open'); }

function switchAdminTab(btn, tabId) {
    document.querySelectorAll('.backstage-tab').forEach(b => b.classList.remove('active'));
    document.querySelectorAll('.backstage-content').forEach(c => c.classList.remove('active'));
    btn.classList.add('active');

    const targetTab = document.getElementById('tab-' + tabId);
    if (targetTab) targetTab.classList.add('active');
}

async function loadBackstageData() {
    try {
        const [masters, styles, sessions, sketches] = await Promise.all([
            api('GET', '/api/Masters'),
            api('GET', '/api/Styles'),
            api('GET', '/api/Sessions'),
            api('GET', '/api/Sketches')
        ]);
        renderMasters(masters);
        renderStyles(styles);
        renderSessions(sessions);
        renderSketches(sketches);

        const mStyleSelect = document.getElementById('mStyles');
        if (mStyleSelect) {
            mStyleSelect.innerHTML = styles.map(s => `<option value="${s.id}">${s.name}</option>`).join('');
        }
    } catch (err) {
        console.error("Помилка завантаження:", err);
    }
}

String.prototype.getCleanJson = function () { return this.replace(/"/g, '&quot;'); };

// ВИПРАВЛЕНО КНОПКУ РЕДАГУВАННЯ
function renderMasters(masters) {
    const tbody = document.getElementById('t-masters');
    if (!tbody) return;
    tbody.innerHTML = masters.map(m => {
        const styleNames = m.masterStyles && m.masterStyles.length > 0
            ? m.masterStyles.map(ms => ms.style ? ms.style.name : '').filter(Boolean).join(', ')
            : 'Не вказано';
        return `
            <tr>
                <td>${m.id}</td>
                <td>${m.photoUrl ? `<img src="${m.photoUrl}" style="width:50px;height:50px;border-radius:8px;object-fit:cover;border:1px solid var(--ink);" />` : '🌵'}</td>
                <td><strong>${m.name}</strong></td>
                <td>${m.phone}</td>
                <td><small>${styleNames}</small></td>
                <td>${m.experience} р.</td>
                <td>
                    <div class="btn-gap">
                        <button class="btn-sm" onclick="openEditMasterModal(${JSON.stringify(m).getCleanJson()})">✏️ Ред.</button>
                        <button class="btn-sm btn-delete" onclick="deleteMaster(${m.id})">Видалити</button>
                    </div>
                </td>
            </tr>`;
    }).join('');
}

function openCreateMasterModal() {
    _editMasterId = null;
    document.getElementById('masterModalTitle').innerText = "Додати нового майстра";
    document.getElementById('mName').value = "";
    document.getElementById('mPhone').value = "";
    document.getElementById('mExp').value = "";
    document.getElementById('mFile').value = "";
    const options = document.getElementById('mStyles').options;
    for (let i = 0; i < options.length; i++) options[i].selected = false;
    document.getElementById('masterModal').classList.add('open');
}

function openEditMasterModal(masterObj) {
    _editMasterId = masterObj.id;
    document.getElementById('masterModalTitle').innerText = `Редагувати: ${masterObj.name}`;
    document.getElementById('mName').value = masterObj.name;
    document.getElementById('mPhone').value = masterObj.phone;
    document.getElementById('mExp').value = masterObj.experience;
    document.getElementById('mFile').value = "";

    const assignedStyleIds = masterObj.masterStyles ? masterObj.masterStyles.map(ms => ms.styleId) : [];
    const options = document.getElementById('mStyles').options;
    for (let i = 0; i < options.length; i++) {
        options[i].selected = assignedStyleIds.includes(parseInt(options[i].value));
    }
    document.getElementById('masterModal').classList.add('open');
}

// ВИПРАВЛЕНО: ЗАВАНТАЖЕННЯ ФОТО ЧЕРЕЗ FORMDATA ПРИ ЗБЕРЕЖЕННІ
async function saveMaster() {
    const name = document.getElementById('mName').value.trim();
    const phone = document.getElementById('mPhone').value.trim();
    const exp = parseInt(document.getElementById('mExp').value) || 0;
    const selectedStyles = Array.from(document.getElementById('mStyles').selectedOptions).map(o => parseInt(o.value));

    if (!name || !phone) { toast("Заповніть ім'я та телефон!", true); return; }

    try {
        let photoUrl = null;
        const fileInput = document.getElementById('mFile').files[0];

        if (fileInput) {
            const fd = new FormData();
            fd.append('file', fileInput);
            const uploadRes = await fetch('/api/Masters/upload-photo', { method: 'POST', body: fd });
            if (uploadRes.ok) {
                const uploadData = await uploadRes.json();
                photoUrl = uploadData.photoUrl;
            } else {
                const errText = await uploadRes.text();
                toast(`Не вдалося завантажити фото майстра: ${errText}`, true);
                return;
            }
        }

        const masterData = { name, phone, experience: exp, styleIds: selectedStyles };
        if (photoUrl) masterData.photoUrl = photoUrl;

        if (_editMasterId === null) {
            await api('POST', '/api/Masters', masterData);
            toast('Майстра додано 🌿');
        } else {
            masterData.id = _editMasterId;
            await api('PUT', `/api/Masters/${_editMasterId}`, masterData);
            toast('Дані оновлено ✨');
        }
        closeModal('masterModal');
        loadBackstageData();
    } catch (err) { console.error(err); }
}

async function deleteMaster(id) {
    if (!confirm('Видалити майстра?')) return;
    try { await api('DELETE', `/api/Masters/${id}`); toast('Видалено.'); loadBackstageData(); } catch { }
}

function renderStyles(styles) {
    const tbody = document.getElementById('t-styles');
    if (!tbody) return;
    tbody.innerHTML = styles.map(s => `
        <tr>
            <td>${s.id}</td>
            <td><strong>${s.name}</strong></td>
            <td><small>${s.description || '—'}</small></td>
            <td><button class="btn-sm btn-delete" onclick="deleteStyle(${s.id})">Видалити</button></td>
        </tr>`).join('');
}

function openModal(id) { document.getElementById(id).classList.add('open'); }

async function saveStyle() {
    const name = document.getElementById('sName').value.trim();
    const desc = document.getElementById('sDesc').value.trim();
    if (!name) { toast('Вкажіть назву!', true); return; }
    try { await api('POST', '/api/Styles', { name, description: desc }); toast('Стиль додано.'); closeModal('crudModal'); loadBackstageData(); } catch { }
}

async function deleteStyle(id) {
    if (!confirm('Видалити стиль?')) return;
    try { await api('DELETE', `/api/Styles/${id}`); toast('Видалено.'); loadBackstageData(); } catch { }
}

function renderSessions(sessions) {
    const tbody = document.getElementById('t-sessions');
    if (!tbody) return;
    const STATUS_UA = { Pending: 'Очікує', Confirmed: 'Підтверджено', Cancelled: 'Скасовано', Completed: 'Завершено' };
    const TRANSITIONS = { Pending: ['Confirmed', 'Cancelled'], Confirmed: ['Completed', 'Cancelled'], Completed: [], Cancelled: [] };
    if (!sessions || sessions.length === 0) {
        tbody.innerHTML = `<tr><td colspan="7" class="empty-state">Записів ще немає.</td></tr>`; return;
    }
    tbody.innerHTML = sessions.map(s => `
        <tr>
            <td>${s.id}</td>
            <td>${s.title || '—'}</td>
            <td><strong>${s.client ? s.client.name : 'Гість'}</strong><br><small>${s.client ? s.client.phone : ''}</small></td>
            <td>${s.master ? s.master.name : '—'}</td>
            <td>${s.scheduledAt ? new Date(s.scheduledAt).toLocaleString('uk-UA', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' }) : '—'}</td>
            <td><span class="master-tag" style="font-weight:700;">${STATUS_UA[s.status] || s.status}</span></td>
            <td>
                <div class="btn-gap">
                    ${TRANSITIONS[s.status]?.length ? `<button class="btn-sm btn-approve" onclick="openStatusModal(${s.id},'${s.status}')">Статус</button>` : ''}
                    <button class="btn-sm btn-delete" onclick="deleteSession(${s.id})">Видалити</button>
                </div>
            </td>
        </tr>`).join('');
}

function openStatusModal(id, currentStatus) {
    const STATUS_UA = { Pending: 'Очікує', Confirmed: 'Підтверджено', Cancelled: 'Скасовано', Completed: 'Завершено' };
    const TRANSITIONS = { Pending: ['Confirmed', 'Cancelled'], Confirmed: ['Completed', 'Cancelled'], Completed: [], Cancelled: [] };
    document.getElementById('status-session-id').value = id;
    document.getElementById('status-current').value = STATUS_UA[currentStatus] || currentStatus;
    document.getElementById('status-new').innerHTML = TRANSITIONS[currentStatus].map(s => `<option value="${s}">${STATUS_UA[s]}</option>`).join('');
    document.getElementById('statusModal').classList.add('open');
}

async function saveSessionStatus() {
    const id = document.getElementById('status-session-id').value;
    const newStatus = document.getElementById('status-new').value;
    try {
        await api('PATCH', `/api/Sessions/${id}/status`, { status: newStatus });
        toast('Статус оновлено ✨');
        closeAdminModal('statusModal');
        loadBackstageData();
    } catch { }
}

async function deleteSession(id) {
    if (!confirm('Видалити сеанс?')) return;
    try { await api('DELETE', `/api/Sessions/${id}`); toast('Видалено.'); loadBackstageData(); } catch { }
}

function renderSketches(sketches) {
    const tbody = document.getElementById('t-sketches');
    if (!tbody) return;
    if (!sketches || sketches.length === 0) {
        tbody.innerHTML = `<tr><td colspan="6" class="empty-state">Ескізів ще немає.</td></tr>`; return;
    }
    tbody.innerHTML = sketches.map(sk => `
        <tr>
            <td>${sk.id}</td>
            <td>${sk.imageUrl ? `<img src="${sk.imageUrl}" style="width:50px;height:50px;object-fit:cover;border-radius:4px;" />` : '🌿'}</td>
            <td><strong>${sk.name}</strong><br><small>${sk.description || ''}</small></td>
            <td>${sk.master ? sk.master.name : '—'}</td>
            <td><span class="master-tag" style="background:${sk.isApproved ? 'var(--pistachio)' : 'var(--lavender)'};">${sk.isApproved ? 'Опубліковано' : 'Модерація'}</span></td>
            <td>
                <div class="btn-gap">
                    ${!sk.isApproved ? `<button class="btn-sm btn-approve" onclick="approveSketch(${sk.id})">✓ Схвалити</button>` : ''}
                    <button class="btn-sm btn-delete" onclick="deleteSketch(${sk.id})">Видалити</button>
                </div>
            </td>
        </tr>`).join('');
}

async function approveSketch(id) {
    try { await api('PATCH', `/api/Sketches/${id}/approve`); toast('Опубліковано ✨'); loadBackstageData(); } catch { }
}

async function deleteSketch(id) {
    if (!confirm('Видалити ескіз?')) return;
    try { await api('DELETE', `/api/Sketches/${id}`); toast('Видалено.'); loadBackstageData(); } catch { }
}

function initAdminCursor() {
    const cursor = document.getElementById('cursor');
    const dot = document.getElementById('cursorDot');
    if (!cursor || !dot) return;
    document.addEventListener('mousemove', (e) => {
        cursor.style.left = e.clientX + 'px'; cursor.style.top = e.clientY + 'px';
        dot.style.left = e.clientX + 'px'; dot.style.top = e.clientY + 'px';
    });
    document.addEventListener('mouseover', (e) => {
        if (e.target.matches('button, a, select, input, textarea, th, td, label')) cursor.style.transform = 'translate(-50%, -50%) scale(1.4)';
    });
    document.addEventListener('mouseout', (e) => {
        if (e.target.matches('button, a, select, input, textarea, th, td, label')) cursor.style.transform = 'translate(-50%, -50%) scale(1)';
    });
}

document.addEventListener('DOMContentLoaded', () => {
    loadBackstageData();
    initAdminCursor();
});