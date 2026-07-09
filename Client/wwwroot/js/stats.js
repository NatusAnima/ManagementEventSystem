const MONTH_NAMES = ["", "January", "February", "March", "April", "May", "June",
    "July", "August", "September", "October", "November", "December"];

async function loadStats() {
    const messageDiv = document.getElementById("message");
    const tilesDiv = document.getElementById("stat-tiles");
    const monthDiv = document.getElementById("events-per-month");
    try {
        const stats = await apiGet("/stats");

        const tiles = [
            { label: "Total Events", value: stats.totalEvents },
            { label: "Total Sessions", value: stats.totalSessions },
            { label: "Total Users", value: stats.totalUsers },
            { label: "Total Registrations", value: stats.totalRegistrations },
            { label: "Avg Participants / Session", value: stats.avgParticipantsPerSession }
        ];
        tilesDiv.innerHTML = tiles.map(t => `
            <div class="stat-tile">
                <div class="stat-value">${escapeHtml(t.value)}</div>
                <div class="stat-label">${escapeHtml(t.label)}</div>
            </div>
        `).join("");

        if (stats.eventsPerMonth.length === 0) {
            monthDiv.innerHTML = "<p>No events yet.</p>";
        } else {
            monthDiv.innerHTML = `
                <div class="card-grid">
                    ${stats.eventsPerMonth.map(m => `
                        <div class="card">
                            <h3>${escapeHtml(MONTH_NAMES[m.month])} ${escapeHtml(m.year)}</h3>
                            <p class="meta">${escapeHtml(m.eventCount)} event(s)</p>
                        </div>
                    `).join("")}
                </div>
            `;
        }
    } catch (err) {
        messageDiv.innerHTML = `<div class="msg-error">${escapeHtml(err.message)}</div>`;
    }
}

loadStats();
