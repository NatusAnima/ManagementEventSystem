async function loadEvents() {
    const messageDiv = document.getElementById("message");
    const eventsDiv = document.getElementById("events");
    try {
        const events = await apiGet("/event/schedule");
        if (events.length === 0) {
            eventsDiv.innerHTML = "<p>No events scheduled.</p>";
            return;
        }
        eventsDiv.innerHTML = events.map(ev => `
            <div class="card">
                <h3><a href="event.html?id=${ev.id}">${escapeHtml(ev.title)}</a></h3>
                <p><span class="badge">${escapeHtml(ev.eventType)}</span></p>
                <p class="meta">${escapeHtml(ev.location)}</p>
                <p class="meta">${formatDateTime(ev.startDate)} &ndash; ${formatDateTime(ev.endDate)}</p>
                <p class="meta">${ev.sessions.length} session(s)</p>
            </div>
        `).join("");
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

loadEvents();
