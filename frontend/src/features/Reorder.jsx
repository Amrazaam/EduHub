// Handle drag-and-drop ordering of course content.
import React, { useState } from 'react';
import { api } from '../api';
// Drag and drop plus keyboard-friendly arrows; the server validates ownership and IDs.
export function Reorder({ items, path, refresh, label }) {
    // Keep drag, d in React state.
    const [drag, D] = useState(null), [error, E] = useState(''), [busy, B] = useState(false);
    // Define move and handle its main operations.
    async function move(from, to) {
        if (busy || from === to || from == null || to < 0 || to >= items.length)
            return;
        const ids = items.map(x => x.id);
        const [id] = ids.splice(from, 1);
        ids.splice(to, 0, id);
        B(true);
        E('');
        try {
            // Send the request to the backend.
            await api(path, 'PUT', { ids });
            await refresh()
        }
        catch (e) {
            E(e.message)
        }
        finally {
            B(false);
            D(null)
        }
    }
    // Check the condition before continuing.
    if (items.length < 2)
        return null;
    // Render the interface for this component.
    return <details className="section">
        <summary>
            {label}
        </summary>
        {items.map((x, i) => <div
            key={x.id}
            className="lesson-row"
            draggable={!busy}
            onDragStart={e => {
                D(i);
                e.dataTransfer.setData('text/plain', String(i))
            }}
            onDragOver={e => e.preventDefault()}
            onDrop={e => {
                e.preventDefault();
                move(drag, i)
            }}>
            <span>☰ {x.title}</span>
            <span>
                <button
                    type="button"
                    className="btn ghost"
                    disabled={busy || i === 0}
                    onClick={() => move(i, i - 1)}
                    aria-label="تحريك لأعلى">↑</button>
                <button
                    type="button"
                    className="btn ghost"
                    disabled={busy || i === items.length - 1}
                    onClick={() => move(i, i + 1)}
                    aria-label="تحريك لأسفل">↓</button>
            </span>
        </div>)}
        {error && <p className="alert">
            {error}
        </p>}
    </details>;
}
