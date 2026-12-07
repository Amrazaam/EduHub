// Send HTTP requests to the backend and return the JSON response.
export async function api(path, method = 'GET', body) {
    // Prepare request headers and an optional body.
    const headers = {};
    let payload;
    // Requests that change data need a CSRF token.
    if (method !== 'GET' && method !== 'HEAD') {
        // Request a CSRF token from the backend.
        const csrf = await fetch('/api/auth/csrf', { credentials: 'same-origin' });
        // Stop if the token request fails.
        if (!csrf.ok)
            throw Error('The service is unavailable. Try again or check the backend connection.');
        // Send the token in the header expected by ASP.NET Core.
        headers['X-CSRF-TOKEN'] = (await csrf.json()).token;
        // Keep file uploads as FormData so the browser sets the boundary.
        if (body instanceof FormData)
            payload = body;
        // Convert other request bodies to JSON.
        else if (body !== undefined) {
            headers['Content-Type'] = 'application/json';
            payload = JSON.stringify(body);
        }
    }
    // Send the request with the session cookie.
    const r = await fetch('/api' + path, { method, headers, body: payload, credentials: 'same-origin' });
    // Read the response as text before parsing it.
    const raw = await r.text();
    let data;
    // Parse JSON if the response contains a body.
    try {
        data = raw ? JSON.parse(raw) : null;
    }
    catch {
        data = null;
    }
    // Use a server error message or a fallback for the HTTP status.
    if (!r.ok)
        throw Error(data?.message || Object.values(data?.errors || {}).flat().join(' ') || ({ 401: 'Please sign in.', 403: 'You do not have permission.', 404: 'Not found.', 409: 'Conflicting update. Refresh and retry.', 503: 'This integration is not configured.' }[r.status]) || `Request failed (${r.status}).`);
    // Detect unexpected HTML or other non-JSON responses.
    if (raw && data === null)
        throw Error('Expected JSON from the backend. Check that the API is running.');
    // Return the parsed response to the calling component.
    return data;
}
