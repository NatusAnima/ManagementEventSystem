const API_BASE_URL = "http://localhost:5234/api";

async function handleResponse(response) {
    if (!response.ok) {
        throw new Error(await response.text());
    }
    const contentType = response.headers.get("Content-Type") || "";
    if (contentType.includes("application/json")) {
        return await response.json();
    }
    return await response.text();
}

async function apiGet(path) {
    const response = await fetch(API_BASE_URL + path);
    return await handleResponse(response);
}

async function apiPost(path, body) {
    const response = await fetch(API_BASE_URL + path, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });
    return await handleResponse(response);
}

async function apiPut(path, body) {
    const response = await fetch(API_BASE_URL + path, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });
    return await handleResponse(response);
}

async function apiDelete(path) {
    const response = await fetch(API_BASE_URL + path, { method: "DELETE" });
    return await handleResponse(response);
}

function escapeHtml(text) {
    return String(text ?? "")
        .replaceAll("&", "&amp;")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll('"', "&quot;")
        .replaceAll("'", "&#39;");
}

function formatDateTime(isoString) {
    const date = new Date(isoString);
    return date.toLocaleString("en-GB", {
        day: "2-digit", month: "short", year: "numeric",
        hour: "2-digit", minute: "2-digit"
    });
}
