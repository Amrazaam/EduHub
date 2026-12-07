// Render administration and course management tools.
import React, { useEffect, useState } from 'react';
import { api } from '../api';
// Define coupon manager and handle its main operations.
export function CouponManager() {
    // Keep rows, s in React state.
    const [rows, S] = useState([]), [form, F] = useState({ code: '', percent: 10, active: true }), [message, M] = useState('');
    // Prepare load.
    const load = () => api('/manage/coupons').then(S).catch(e => M(e.message));
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        load()
    }, []);
    // Define save and handle its main operations.
    async function save(e) {
        e.preventDefault();
        try {
            // Send the request to the backend.
            await api('/manage/coupons', 'POST', form);
            await load();
            M('تم حفظ الكوبون.')
        }
        catch (e) {
            M(e.message)
        }
    }
    // Render the interface for this component.
    return <section className="panel">
        <h2>إدارة الكوبونات</h2>
        {rows.map(x => <button className="btn secondary" key={x.code} onClick={() => F(x)}>{x.code} · {x.percent}% {x.active ? '✓' : 'متوقف'}</button>)}
        <form onSubmit={save}>
            <label>الكود<input
                required
                pattern="[A-Za-z0-9_-]{2,40}"
                value={form.code}
                onChange={e => F({ ...form, code: e.target.value })} /></label>
            <label>نسبة الخصم<input
                type="number"
                required
                min="1"
                max="90"
                value={form.percent}
                onChange={e => F({ ...form, percent: +e.target.value })} /></label>
            <label className="radio"><input
                type="checkbox"
                checked={form.active}
                onChange={e => F({ ...form, active: e.target.checked })} /> فعال</label>
            <button className="btn primary">حفظ</button>
        </form>
        {message && <p role="status">
            {message}
        </p>}
    </section>;
}
// Define account manager and handle its main operations.
export function AccountManager() {
    // Keep rows, s in React state.
    const [rows, S] = useState([]), [selected, A] = useState(null), [password, P] = useState(''), [message, M] = useState(''), [busy, B] = useState(false);
    // Prepare load.
    const load = () => api('/manage/accounts').then(S).catch(e => M(e.message));
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        load()
    }, []);
    // Define save and handle its main operations.
    async function save(e) {
        e.preventDefault();
        B(true);
        try {
            // Send the request to the backend.
            await api(`/manage/accounts/${encodeURIComponent(selected.id)}`, 'PUT', { role: selected.role, disabled: selected.disabled, currentPassword: password });
            A(null);
            M('تم تحديث الحساب.');
            await load()
        }
        catch (e) {
            M(e.message)
        }
        finally {
            P('');
            B(false)
        }
    }
    // Render the interface for this component.
    return <section className="panel table-wrap">
        <h2>الصلاحيات وحالة الحسابات</h2>
        <table>
            <thead>
                <tr>
                    <th>المستخدم</th>
                    <th>الصلاحية</th>
                    <th>الحالة</th>
                    <th>الإجراء</th>
                </tr>
            </thead>
            <tbody>
                {rows.map(x => <tr key={x.id}>
                    <td>
                        {x.fullName}
                    </td>
                    <td>
                        {x.roles.join(', ')}
                    </td>
                    <td>
                        {x.disabled ? 'معطل' : 'فعال'}
                    </td>
                    <td>
                        {!x.roles.includes('Admin') && <button
                            className="btn secondary"
                            onClick={() => {
                                A({ ...x, role: x.roles.includes('Instructor') ? 'Instructor' : 'Student' });
                                P('');
                                M('')
                            }}>إدارة</button>}
                    </td>
                </tr>)}
            </tbody>
        </table>
        {selected && <form onSubmit={save}>
            <h3>
                {selected.fullName}
            </h3>
            <label>الصلاحية<select value={selected.role} onChange={e => A({ ...selected, role: e.target.value })}>
                <option>Student</option>
                <option>Instructor</option>
            </select></label>
            <label className="radio"><input
                type="checkbox"
                checked={selected.disabled}
                onChange={e => A({ ...selected, disabled: e.target.checked })} /> تعطيل الحساب</label>
            <label>كلمة مرور المدير<input
                type="password"
                required
                autoComplete="current-password"
                value={password}
                onChange={e => P(e.target.value)} /></label>
            <button className="btn primary" disabled={busy}>حفظ</button>
            <button type="button" className="btn ghost" onClick={() => {
                A(null);
                P('')
            }}>إلغاء</button>
        </form>}
        {message && <p role="status">
            {message}
        </p>}
    </section>;
}
// Define thumbnail upload and handle its main operations.
export function ThumbnailUpload({ id, refresh }) {
    // Keep message, m in React state.
    const [message, M] = useState(''), [busy, B] = useState(false);
    // Define upload and handle its main operations.
    async function upload(file) {
        if (!file)
            return;
        B(true);
        try {
            // Prepare data.
            const data = new FormData();
            data.append('file', file);
            // Send the request to the backend.
            await api(`/media/thumbnail/${id}`, 'POST', data);
            await refresh();
            M('تم رفع صورة الكورس.')
        }
        catch (e) {
            M(e.message)
        }
        finally {
            B(false)
        }
    }
    // Render the interface for this component.
    return <div className="panel">
        <label>رفع غلاف الكورس (PNG أو JPEG)<input
            type="file"
            accept="image/png,image/jpeg"
            disabled={busy}
            onChange={e => upload(e.target.files[0])} /></label>
        {message && <p role="status">
            {message}
        </p>}
    </div>;
}
// Download only aggregate statistics already authorized by the API.
function downloadSalesCsv(data) {
    // Prepare cell.
    const cell = value => '"' + String(value).replace(/"/g, '""').replace(/^[=+@-]/, "'$&") + '"';
    // Prepare rows.
    const rows = [['Month', 'Sales EGP'], ...data.monthly.map(x => [x.month, x.cents / 100]), [], ['Course', 'Enrollments'], ...data.popular.map(x => [x.title, x.enrollments])];
    // Prepare url.
    const url = URL.createObjectURL(new Blob(['\uFEFF' + rows.map(row => row.map(cell).join(',')).join('\r\n')], { type: 'text/csv;charset=utf-8' }));
    // Prepare link.
    const link = document.createElement('a');
    link.href = url;
    link.download = 'EduHub-report.csv';
    link.click();
    // Update the component state.
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}
// Define admin analytics and handle its main operations.
export function AdminAnalytics() {
    const [data, S] = useState(null), [error, E] = useState('');
    useEffect(() => {
        api('/manage/analytics').then(S).catch(e => E(e.message))
    }, []);
    if (error)
        return <p className="alert">
            {error}
        </p>;
    if (!data)
        return <p>جار تحميل الإحصائيات…</p>;
    return <section className="panel">
        <h2>إحصائيات المبيعات والتسجيل</h2>
        <button type="button" className="btn secondary" onClick={() => downloadSalesCsv(data)}>تحميل تقرير CSV</button>
        <p>إجمالي المدفوعات المؤكدة (تجريبية): {(data.totalCents / 100).toLocaleString('ar-EG')} ج.م</p>
        <h3>أكثر الكورسات اشتراكاً</h3>
        {data.popular.map((x, i) => <div key={i} className="lesson-row">
            <span>
                {x.title}
            </span>
            <span>{x.enrollments} طالب</span>
        </div>)}
        <h3>المبيعات الشهرية</h3>
        {data.monthly.map(x => <div key={x.month} className="lesson-row">
            <span>
                {x.month}
            </span>
            <meter min="0" max={Math.max(1, ...data.monthly.map(y => y.cents))} value={x.cents} />
            <span>{(x.cents / 100).toLocaleString('ar-EG')} ج.م</span>
        </div>)}
    </section>
}
