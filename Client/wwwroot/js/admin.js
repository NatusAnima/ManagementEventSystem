// ===== Events admin =====

const eventForm = document.getElementById("event-form");
const eventFormMessage = document.getElementById("event-form-message");
const eventSelect = document.getElementById("session-event-select");

async function loadEvents() {
    const listDiv = document.getElementById("events-list");
    const messageDiv = document.getElementById("events-message");
    try {
        const events = await apiGet("/event/schedule");

        if (events.length === 0) {
            listDiv.innerHTML = "<p>No events yet.</p>";
        } else {
            listDiv.innerHTML = events.map(ev => `
                <div class="admin-item">
                    <div>
                        <strong>${escapeHtml(ev.title)}</strong>
                        <span class="meta"> &mdash; ${escapeHtml(ev.location)}, ${formatDateTime(ev.startDate)}</span>
                    </div>
                    <div class="actions">
                        <button class="secondary" onclick="editEvent(${ev.id})">Edit</button>
                        <button class="danger" onclick="deleteEvent(${ev.id})">Delete</button>
                    </div>
                </div>
            `).join("");
        }

        // Rebuild the sessions-admin event dropdown, keeping the current selection.
        const selected = eventSelect.value;
        eventSelect.innerHTML = '<option value="">-- Select an event --</option>' +
            events.map(ev => `<option value="${ev.id}">${escapeHtml(ev.title)}</option>`).join("");
        if (events.some(ev => String(ev.id) === selected)) {
            eventSelect.value = selected;
        } else {
            eventSelect.value = "";
            document.getElementById("session-area").hidden = true;
        }
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

eventForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    const id = document.getElementById("event-id").value;
    const body = {
        title: document.getElementById("event-title").value,
        description: document.getElementById("event-description").value,
        startDate: document.getElementById("event-start").value,
        endDate: document.getElementById("event-end").value,
        location: document.getElementById("event-location").value,
        eventType: document.getElementById("event-type").value
    };
    try {
        if (id) {
            await apiPut(`/event/${id}`, body);
            eventFormMessage.innerHTML = '<div class="msg-success">Event updated.</div>';
        } else {
            await apiPost("/event", body);
            eventFormMessage.innerHTML = '<div class="msg-success">Event created.</div>';
        }
        resetEventForm();
        await loadEvents();
    } catch (err) {
        eventFormMessage.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
});

async function editEvent(id) {
    try {
        const ev = await apiGet(`/event/${id}`);
        document.getElementById("event-id").value = ev.id;
        document.getElementById("event-title").value = ev.title;
        document.getElementById("event-description").value = ev.description;
        document.getElementById("event-start").value = ev.startDate.slice(0, 16);
        document.getElementById("event-end").value = ev.endDate.slice(0, 16);
        document.getElementById("event-location").value = ev.location;
        document.getElementById("event-type").value = ev.eventType;
        document.getElementById("event-form-title").textContent = "Edit Event";
        document.getElementById("event-submit").textContent = "Update Event";
        document.getElementById("event-cancel").hidden = false;
        eventFormMessage.innerHTML = "";
        eventForm.scrollIntoView({ behavior: "smooth" });
    } catch (err) {
        eventFormMessage.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

function resetEventForm() {
    eventForm.reset();
    document.getElementById("event-id").value = "";
    document.getElementById("event-form-title").textContent = "Create Event";
    document.getElementById("event-submit").textContent = "Create Event";
    document.getElementById("event-cancel").hidden = true;
}

document.getElementById("event-cancel").addEventListener("click", () => {
    resetEventForm();
    eventFormMessage.innerHTML = "";
});

async function deleteEvent(id) {
    if (!confirm("Delete this event? All of its sessions will be deleted too.")) {
        return;
    }
    const messageDiv = document.getElementById("events-message");
    try {
        const result = await apiDelete(`/event/${id}`);
        messageDiv.innerHTML = `<div class="msg-success">${escapeHtml(result)}</div>`;
        await loadEvents();
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

// ===== Sessions admin =====

const sessionForm = document.getElementById("session-form");
const sessionFormMessage = document.getElementById("session-form-message");

eventSelect.addEventListener("change", async () => {
    const eventId = eventSelect.value;
    document.getElementById("session-area").hidden = !eventId;
    resetSessionForm();
    sessionFormMessage.innerHTML = "";
    if (eventId) {
        await loadSessions();
    }
});

async function loadSessions() {
    const listDiv = document.getElementById("sessions-list");
    const messageDiv = document.getElementById("sessions-message");
    try {
        const ev = await apiGet(`/event/${eventSelect.value}`);
        if (ev.sessions.length === 0) {
            listDiv.innerHTML = "<p>No sessions for this event.</p>";
            return;
        }
        listDiv.innerHTML = ev.sessions.map(s => `
            <div class="admin-item">
                <div>
                    <strong>${escapeHtml(s.title)}</strong>
                    <span class="meta"> &mdash; ${escapeHtml(s.speakerName)}, ${escapeHtml(s.roomName)}, ${formatDateTime(s.startTime)}</span>
                </div>
                <div class="actions">
                    <button class="secondary" onclick="editSession(${s.id})">Edit</button>
                    <button class="danger" onclick="deleteSession(${s.id})">Delete</button>
                </div>
            </div>
        `).join("");
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

sessionForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    const id = document.getElementById("session-id").value;
    const body = {
        title: document.getElementById("session-title").value,
        description: document.getElementById("session-description").value,
        speakerName: document.getElementById("session-speaker").value,
        startTime: document.getElementById("session-start").value,
        endTime: document.getElementById("session-end").value,
        roomName: document.getElementById("session-room").value
    };
    try {
        if (id) {
            await apiPut(`/session/${id}`, body);
            sessionFormMessage.innerHTML = '<div class="msg-success">Session updated.</div>';
        } else {
            await apiPost(`/event/${eventSelect.value}/session`, body);
            sessionFormMessage.innerHTML = '<div class="msg-success">Session added.</div>';
        }
        resetSessionForm();
        await loadSessions();
    } catch (err) {
        sessionFormMessage.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
});

async function editSession(id) {
    try {
        const ev = await apiGet(`/event/${eventSelect.value}`);
        const s = ev.sessions.find(x => x.id === id);
        document.getElementById("session-id").value = s.id;
        document.getElementById("session-title").value = s.title;
        document.getElementById("session-description").value = s.description;
        document.getElementById("session-speaker").value = s.speakerName;
        document.getElementById("session-start").value = s.startTime.slice(0, 16);
        document.getElementById("session-end").value = s.endTime.slice(0, 16);
        document.getElementById("session-room").value = s.roomName;
        document.getElementById("session-form-title").textContent = "Edit Session";
        document.getElementById("session-submit").textContent = "Update Session";
        document.getElementById("session-cancel").hidden = false;
        sessionFormMessage.innerHTML = "";
        sessionForm.scrollIntoView({ behavior: "smooth" });
    } catch (err) {
        sessionFormMessage.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

function resetSessionForm() {
    sessionForm.reset();
    document.getElementById("session-id").value = "";
    document.getElementById("session-form-title").textContent = "Add Session";
    document.getElementById("session-submit").textContent = "Add Session";
    document.getElementById("session-cancel").hidden = true;
}

document.getElementById("session-cancel").addEventListener("click", () => {
    resetSessionForm();
    sessionFormMessage.innerHTML = "";
});

async function deleteSession(id) {
    if (!confirm("Delete this session?")) {
        return;
    }
    const messageDiv = document.getElementById("sessions-message");
    try {
        const result = await apiDelete(`/session/${id}`);
        messageDiv.innerHTML = `<div class="msg-success">${escapeHtml(result)}</div>`;
        await loadSessions();
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

loadEvents();
