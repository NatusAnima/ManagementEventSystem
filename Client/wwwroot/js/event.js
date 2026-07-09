const eventId = new URLSearchParams(window.location.search).get("id");
let userOptionsHtml = "";

async function loadEvent() {
    const messageDiv = document.getElementById("message");
    try {
        const [event, users] = await Promise.all([
            apiGet(`/event/${eventId}`),
            apiGet("/user")
        ]);

        userOptionsHtml = users.map(u =>
            `<option value="${u.id}">${escapeHtml(u.fullName)} (${escapeHtml(u.email)})</option>`
        ).join("");

        document.title = `${event.title} - Event & Session Management`;
        document.getElementById("event-details").innerHTML = `
            <h1>${escapeHtml(event.title)}</h1>
            <p><span class="badge">${escapeHtml(event.eventType)}</span></p>
            <p class="meta">${escapeHtml(event.location)}</p>
            <p class="meta">${formatDateTime(event.startDate)} &ndash; ${formatDateTime(event.endDate)}</p>
            <p>${escapeHtml(event.description)}</p>
        `;

        renderSessions(event.sessions);
        event.sessions.forEach(s => refreshRegisteredUsers(s.id));
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

function renderSessions(sessions) {
    const sessionsDiv = document.getElementById("sessions");
    if (sessions.length === 0) {
        sessionsDiv.innerHTML = "<p>No sessions for this event.</p>";
        return;
    }
    sessionsDiv.innerHTML = sessions.map(s => `
        <div class="card">
            <h3>${escapeHtml(s.title)}</h3>
            <p class="meta">Speaker: ${escapeHtml(s.speakerName)}</p>
            <p class="meta">Room: ${escapeHtml(s.roomName)}</p>
            <p class="meta">${formatDateTime(s.startTime)} &ndash; ${formatDateTime(s.endTime)}</p>
            <p>${escapeHtml(s.description)}</p>
            <p class="meta"><strong>Registered users:</strong></p>
            <ul class="user-list" id="users-${s.id}"></ul>
            <div class="register-row">
                <select id="user-select-${s.id}">${userOptionsHtml}</select>
                <button onclick="registerUser(${s.id})">Register</button>
            </div>
            <div id="register-message-${s.id}"></div>
        </div>
    `).join("");
}

async function refreshRegisteredUsers(sessionId) {
    const list = document.getElementById(`users-${sessionId}`);
    try {
        const users = await apiGet(`/session/${sessionId}/user`);
        if (users.length === 0) {
            list.innerHTML = "<li>No one registered yet.</li>";
            return;
        }
        list.innerHTML = users.map(u =>
            `<li>${escapeHtml(u.fullName)} (${escapeHtml(u.email)})</li>`
        ).join("");
    } catch (err) {
        list.innerHTML = `<li>${escapeHtml(err.message)}</li>`;
    }
}

async function registerUser(sessionId) {
    const userId = Number(document.getElementById(`user-select-${sessionId}`).value);
    const messageDiv = document.getElementById(`register-message-${sessionId}`);
    try {
        const result = await apiPost(`/session/${sessionId}/register`, { userId: userId });
        messageDiv.innerHTML = `<div class="msg-success">${escapeHtml(result)}</div>`;
        await refreshRegisteredUsers(sessionId);
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

async function loadWeather() {
    const weatherDiv = document.getElementById("weather");
    try {
        const weather = await apiGet(`/event/${eventId}/weather`);
        let html = `
            <p>${escapeHtml(weather.summary)}</p>
            <p class="meta">Source: ${escapeHtml(weather.source)}</p>
        `;
        if (weather.clothingTips.length > 0) {
            html += `
                <p><strong>Clothing tips:</strong></p>
                <ul>
                    ${weather.clothingTips.map(t =>
                        `<li><a href="${escapeHtml(t.shopUrl)}" target="_blank" rel="noopener">${escapeHtml(t.tip)}</a></li>`
                    ).join("")}
                </ul>
            `;
        }
        weatherDiv.innerHTML = html;
    } catch (err) {
        weatherDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

if (eventId) {
    loadEvent();
    loadWeather();
} else {
    document.getElementById("message").innerHTML =
        '<div class="msg-error">No event id provided. Go back to the <a href="index.html">Dashboard</a>.</div>';
}
