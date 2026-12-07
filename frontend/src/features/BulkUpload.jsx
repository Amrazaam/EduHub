// Upload multiple lesson videos and track the upload results.
import React, { useState } from 'react';
import { api } from '../api';
// Upload one file at a time; failures stay visible and retry uses the same lesson ID.
export function BulkUpload({ section, refresh }) {
    // Keep rows, set rows in React state.
    const [rows, setRows] = useState([]);
    // Keep busy, set busy in React state.
    const [busy, setBusy] = useState(false);
    // Keep notice, set notice in React state.
    const [notice, setNotice] = useState('');
    // Define select and handle its main operations.
    function select(files) {
        // Update the component state.
        setNotice('');
        // Prepare chosen.
        const chosen = Array.from(files);
        // Check the condition before continuing.
        if (chosen.length > 10 || chosen.some(x => x.size === 0 || x.size > 100000000 || !/\.(mp4|webm)$/i.test(x.name))) {
            // Update the component state.
            setRows([]);
            // Update the component state.
            setNotice('اختر حتى 10 فيديوهات MP4/WebM، كل ملف حتى 100 MB.');
            // Return the result of this operation.
            return;
        }
        // Update the component state.
        setRows(chosen.map(file => ({ file, title: file.name.replace(/\.[^.]+$/, '').slice(0, 150), id: null, status: 'جاهز' })));
    }
    // Define upload and handle its main operations.
    async function upload() {
        // Update the component state.
        setBusy(true);
        // Update the component state.
        setNotice('');
        // Prepare order.
        let order = Math.max(0, ...section.lessons.map(x => x.sortOrder)) + 1;
        // Prepare work.
        const work = rows.map(x => ({ ...x }));
        // Handle errors from the operations in this block.
        try {
            // Process the items in order.
            for (const row of work) {
                // Check the condition before continuing.
                if (row.status === 'تم الرفع')
                    continue;
                // Handle errors from the operations in this block.
                try {
                    row.status = 'جار الرفع';
                    // Update the component state.
                    setRows(work.map(x => ({ ...x })));
                    // Check the condition before continuing.
                    if (!row.id) {
                        // Load data from the backend API.
                        const created = await api(`/instructor/sections/${section.id}/lessons`, 'POST', { title: row.title, videoUrl: '', durationSeconds: 0, sortOrder: order++ });
                        row.id = created.id;
                    }
                    // Prepare form.
                    const form = new FormData();
                    form.append('file', row.file);
                    // Send the request to the backend.
                    await api(`/media/${row.id}`, 'POST', form);
                    row.status = 'تم الرفع';
                }
                catch (e) {
                    row.status = `تعذر الرفع: ${e.message}`;
                }
                // Update the component state.
                setRows(work.map(x => ({ ...x })));
            }
            await refresh();
        }
        catch (e) {
            // Update the component state.
            setNotice(e.message);
        }
        finally {
            // Update the component state.
            setBusy(false);
        }
    }
    // Render the interface for this component.
    return <div className="subform">
        <h4>رفع عدة فيديوهات</h4>
        <input
            type="file"
            multiple
            accept=".mp4,.webm"
            disabled={busy}
            onChange={e => select(e.target.files)} />
        {rows.map((row, i) => <p key={i}>{row.title} — {row.status}</p>)}
        {notice && <p role="alert">
            {notice}
        </p>}
        <button
            type="button"
            className="btn secondary"
            disabled={busy || !rows.some(x => x.status !== 'تم الرفع')}
            onClick={upload}>
            {busy ? 'جار الرفع…' : 'رفع / إعادة المحاولة'}
        </button>
        <small>الملفات التي فشل رفعها قد تترك درساً بدون فيديو؛ يمكنك إعادة المحاولة أو حذفه.</small>
    </div>;
}
