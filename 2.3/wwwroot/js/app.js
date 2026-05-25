// ─── КОНФІГУРАЦІЯ API БАЗИ ДАНИХ ───
const API_URL = '';
let _publicSketches = []; // Глобальний масив для зв'язування селектів

async function api(method, endpoint, body = null) {
    const options = {
        method: method,
        headers: { 'Content-Type': 'application/json' }
    };
    if (body) {
        options.body = JSON.stringify(body);
    }
    const response = await fetch(`${API_URL}${endpoint}`, options);
    if (!response.ok) {
        const errText = await response.text();
        toast(`Помилка: ${errText || response.statusText}`, true);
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
    setTimeout(() => t.classList.remove('show'), 4000);
}

async function checkApi() {
    const dot = document.getElementById('apiDot');
    const txt = document.getElementById('apiText');
    try {
        const res = await fetch(`${API_URL}/api/Styles`);
        if (res.ok) { dot.className = 'api-dot online'; txt.innerText = 'API ONLINE'; }
        else { dot.className = 'api-dot offline'; txt.innerText = 'API ERROR'; }
    } catch {
        dot.className = 'api-dot offline'; txt.innerText = 'API OFFLINE';
    }
}

function initCursor() {
    const cursor = document.getElementById('cursor');
    const dot = document.getElementById('cursorDot');
    if (!cursor || !dot) return;

    document.addEventListener('mousemove', (e) => {
        cursor.style.left = e.clientX + 'px'; cursor.style.top = e.clientY + 'px';
        dot.style.left = e.clientX + 'px'; dot.style.top = e.clientY + 'px';
    });

    const clickables = document.querySelectorAll('a, button, select, input, textarea');
    clickables.forEach(el => {
        el.addEventListener('mouseenter', () => {
            cursor.style.transform = 'translate(-50%, -50%) scale(1.5)';
            cursor.style.borderColor = 'var(--terracotta)';
        });
        el.addEventListener('mouseleave', () => {
            cursor.style.transform = 'translate(-50%, -50%) scale(1)';
            cursor.style.borderColor = 'var(--ink)';
        });
    });
}

async function loadPublicContent() {
    try {
        const [masters, sketches, styles, sessions, clients] = await Promise.all([
            api('GET', '/api/Masters'),
            api('GET', '/api/Sketches/approved'),
            api('GET', '/api/Styles'),
            api('GET', '/api/Sessions'),
            api('GET', '/api/Clients')
        ]);

        _publicSketches = sketches; // Зберігаємо схвалені флеші

        document.getElementById('statClients').innerText = clients.length || 0;
        document.getElementById('statSessions').innerText = sessions.length || 0;
        document.getElementById('statMasters').innerText = masters.length || 0;
        document.getElementById('statSketches').innerText = sketches.length || 0;

        renderMasters(masters);
        renderSketches(sketches);
        populateBookingForm(masters, sketches);
        initFormInteractivity(); // Включаємо інтерактив зв'язків селектів

    } catch (err) {
        console.error("Помилка завантаження контенту:", err);
    }
}

function renderMasters(masters) {
    const container = document.getElementById('mastersGrid');
    if (!container) return;
    if (!masters || masters.length === 0) {
        container.innerHTML = `<div class="empty-state"><span class="em">🌾</span>Майстрів поки немає у штаті.</div>`; return;
    }
    container.innerHTML = masters.map(m => `
        <div class="master-card">
            <div class="master-avatar-wrap">
                ${m.photoUrl ? `<img src="${m.photoUrl}" class="master-avatar" alt="${m.name}" />` : `<div class="master-avatar-placeholder">${m.name.charAt(0)}</div>`}
            </div>
            <h3 class="master-name">${m.name}</h3>
            <div class="master-exp">Досвід: ${m.experience} ${getYearWord(m.experience)}</div>
            <div class="master-tags">${m.styles && m.styles.length > 0 ? m.styles.map(s => `<span class="master-tag">#${s.name}</span>`).join('') : `<span class="master-tag">Всі стилі</span>`}</div>
        </div>
    `).join('');
}

function renderSketches(sketches) {
    const container = document.getElementById('portfolioGrid');
    if (!container) return;
    if (!sketches || sketches.length === 0) {
        container.innerHTML = `<div class="empty-state"><span class="em">🌵</span>Каталог флешів порожній.</div>`; return;
    }
    container.innerHTML = sketches.map(sk => `
        <div class="flash-card">
            <div class="flash-img-wrap">
                ${sk.imageUrl ? `<img src="${sk.imageUrl}" class="flash-img" alt="${sk.name}" />` : `<span class="flash-placeholder">✨</span>`}
                <div class="flash-badge">${sk.style ? sk.style.name : 'Вільний стиль'}</div>
            </div>
            <div class="flash-info">
                <h3 class="flash-name">${sk.name}</h3>
                <p class="flash-desc">${sk.description || 'Опис відсутній.'}</p>
                <div class="flash-meta"><span>Майстер: <strong>${sk.master.name}</strong></span></div>
            </div>
        </div>
    `).join('');
}

function populateBookingForm(masters, sketches) {
    const mSelect = document.getElementById('bMaster');
    const sSelect = document.getElementById('bSketch');
    if (mSelect) {
        mSelect.innerHTML = '<option value="">Порадьте найкращого майстра</option>' + masters.map(m => `<option value="${m.id}">${m.name}</option>`).join('');
    }
    if (sSelect) {
        sSelect.innerHTML = '<option value="">Кастомна ідея (обговоримо на сеансі)</option>' + sketches.map(sk => `<option value="${sk.id}">Флеш: ${sk.name}</option>`).join('');
    }
}

// РОЗУМНЕ ЗВ'ЯЗУВАННЯ СЕЛЕКТІВ (Виправляє запис до чужого майстра)
function initFormInteractivity() {
    const sSelect = document.getElementById('bSketch');
    const mSelect = document.getElementById('bMaster');
    if (!sSelect || !mSelect) return;

    sSelect.addEventListener('change', () => {
        const sketchId = sSelect.value;
        if (sketchId !== "") {
            const selectedSketch = _publicSketches.find(sk => sk.id === parseInt(sketchId));
            if (selectedSketch && selectedSketch.master) {
                mSelect.value = selectedSketch.master.id; // Фіксуємо автора
                mSelect.disabled = true; // Блокуємо від змін
                toast(`Ескіз авторський. Майстер: ${selectedSketch.master.name} 🎨`);
            }
        } else {
            mSelect.disabled = false; // Для кастомних ідей розблоковуємо
            mSelect.value = "";
        }
    });
}

// ─── СТВОРЕННЯ ЗАПИСУ НА СЕАНС (БІЗНЕС-ЛОГІКА) ───
async function submitBooking() {
    const name = document.getElementById('bName').value.trim();
    const phone = document.getElementById('bPhone').value.trim();

    // Тимчасово розблоковуємо, щоб JS зчитав значення примусово зафіксованого майстра
    const mSelect = document.getElementById('bMaster');
    const wasDisabled = mSelect.disabled;
    mSelect.disabled = false;
    const masterId = mSelect.value;
    if (wasDisabled) mSelect.disabled = true;

    const sketchId = document.getElementById('bSketch').value;
    const note = document.getElementById('bNote').value.trim();
    const dateTimeInput = document.getElementById('bDateTime').value;

    if (!name || !phone) { toast('Вкажіть ваше ім\'я та контактний телефон!', true); return; }
    if (!dateTimeInput) { toast('Оберіть бажану дату та час сеансу! 🗓️', true); return; }
    if (!masterId) { toast('Будь ласка, оберіть майстра для сеансу!', true); return; }

    const btn = document.getElementById('btnSubmit');
    btn.disabled = true;
    btn.innerText = 'Організовуємо простір...';

    try {
        const clientResult = await api('POST', '/api/Clients', {
            name: name,
            phone: phone,
            email: `temporary.${Date.now()}@strich.zone`
        });

        // ВИПРАВЛЕНО БАГ ЧАСУ: прибираємо літеру 'Z', залишаючи суто чистий локальний ISO рядок
        const localDate = new Date(dateTimeInput);
        const tzOffset = localDate.getTimezoneOffset() * 60000;
        const scheduledDate = new Date(localDate.getTime() - tzOffset).toISOString().slice(0, -1);

        const sessionPayload = {
            title: note ? `Запис: ${note.substring(0, 30)}...` : `Новий запис від ${name}`,
            scheduledAt: scheduledDate,
            clientId: clientResult.id,
            masterId: parseInt(masterId),
            sketchId: sketchId ? parseInt(sketchId) : null
        };

        await api('POST', '/api/Sessions', sessionPayload);

        document.getElementById('formWrap').style.display = 'none';
        document.getElementById('formSuccess').classList.add('show');
        toast('Yeehaw! Успішно записано 🌾');

    } catch (err) {
        console.error("Помилка при спробі запису:", err);
    } finally {
        btn.disabled = false;
        btn.innerText = 'Yeehaw, записуюсь! ✦';
    }
}

function getYearWord(years) {
    if (years % 10 === 1 && years % 100 !== 11) return 'рік';
    if ([2, 3, 4].includes(years % 10) && ![12, 13, 14].includes(years % 100)) return 'роки';
    return 'років';
}

document.addEventListener('DOMContentLoaded', () => {
    checkApi(); loadPublicContent(); initCursor();
});