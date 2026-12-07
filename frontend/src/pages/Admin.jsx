// Administration and account management.
import { useAuth, ar, useLoad, Load, Notice, Action, Heading } from "../common.jsx";
import React, { useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api.js";
import { CouponManager, AccountManager, AdminAnalytics } from "../features/Management.jsx";
// Define admin and handle its main operations.
export function Admin() {
    // Keep s in React state.
    const s = useLoad('/admin/stats'), users = useLoad('/admin/users'), cats = useLoad('/categories'), [name, N] = useState(''), [error, E] = useState('');
    // Define run and handle its main operations.
    async function run(path, body) {
        // Handle errors from the operations in this block.
        try {
            // Send the request to the backend.
            await api(path, 'POST', body);
            s.reload();
            cats.reload();
            E('');
            N('');
        }
        catch (e) {
            E(e.message);
        }
    }
    // Render the interface for this component.
    return <>
        <Heading
            kicker="لوحة الإدارة"
            title="نظرة عامة على المنصة"
            subtitle="إدارة المستخدمين والكورسات والنشر" />
        <Notice message={error} />
        <Load state={s}>
            {d => <>
                <div className="stats">
                    {[['المستخدمون', d.users], ['الكورسات', d.courses], ['الكورسات المنشورة', d.published], ['الاشتراكات', d.enrollments], ['الشهادات', d.certificates], ['الطلبات المدفوعة', d.payments]].map(([k, v]) => <div className="stat" key={k}>
                        <span>
                            {k}
                        </span>
                        <strong>
                            {v}
                        </strong>
                    </div>)}
                </div>
                <div className="panel table-wrap">
                    <h2>مراجعة الكورسات</h2>
                    <table>
                        <thead>
                            <tr>
                                <th>الكورس</th>
                                <th>المعلم</th>
                                <th>الحالة</th>
                                <th>الإجراءات</th>
                            </tr>
                        </thead>
                        <tbody>
                            {d.courseList.map(c => <tr key={c.id}>
                                <td>
                                    {c.title}
                                </td>
                                <td>
                                    {c.instructor}
                                </td>
                                <td>
                                    <span className="pill">
                                        {ar(c.status)}
                                    </span>
                                </td>
                                <td className="actions">
                                    <Link className="btn secondary" to={`/course/${c.id}`}>معاينة</Link>
                                    {c.status !== 'Published' ? <Action onClick={() => run(`/admin/courses/${c.id}/status/Published`)}>نشر</Action> : <Action kind="secondary" onClick={() => run(`/admin/courses/${c.id}/status/Draft`)}>إلغاء النشر</Action>}
                                </td>
                            </tr>)}
                        </tbody>
                    </table>
                </div>
            </>}
        </Load>
        <div className="split">
            <section className="panel">
                <h2>التصنيفات</h2>
                <Load state={cats}>
                    {rows => <div className="actions">
                        {rows.map(c => <span className="pill" key={c.id}>
                            {c.name}
                        </span>)}
                    </div>}
                </Load>
                <form
                    className="inline-form"
                    onSubmit={e => {
                        e.preventDefault();
                        run('/admin/categories', { name });
                    }}>
                    <label>تصنيف جديد<input required value={name} onChange={e => N(e.target.value)} /></label>
                    <button className="btn primary">إضافة</button>
                </form>
            </section>
            <section className="panel table-wrap">
                <h2>المستخدمون</h2>
                <Load state={users}>
                    {rows => <table>
                        <thead>
                            <tr>
                                <th>الاسم</th>
                                <th>البريد الإلكتروني</th>
                                <th>كلمة المرور</th>
                            </tr>
                        </thead>
                        <tbody>
                            {rows.map(x => <tr key={x.id}>
                                <td>
                                    {x.fullName}
                                </td>
                                <td>
                                    {x.email}
                                </td>
                                <td>
                                    <AdminPasswordReset account={x} />
                                </td>
                            </tr>)}
                        </tbody>
                    </table>}
                </Load>
            </section>
        </div>
        <CouponManager />
        <AccountManager />
        <AdminAnalytics />
    </>;
}
// Define admin password reset and handle its main operations.
export function AdminPasswordReset({ account }) {
    // Prepare { user }.
    const { user } = useAuth();
    // Keep open, o in React state.
    const [open, O] = useState(false), [current, S] = useState(''), [password, P] = useState(''), [busy, B] = useState(false), [error, E] = useState('');
    // Define close and handle its main operations.
    function close() {
        O(false);
        S('');
        P('');
        E('');
    }
    // Define submit and handle its main operations.
    async function submit(e) {
        // Prevent the browser default action for this event.
        e.preventDefault();
        E('');
        B(true);
        // Handle errors from the operations in this block.
        try {
            // Load data from the backend API.
            const result = await api('/admin/users/' + encodeURIComponent(account.id) + '/reset-password', 'POST', { currentPassword: current });
            S('');
            P(result.password);
        }
        catch (err) {
            E(err.message);
        }
        finally {
            B(false);
        }
    }
    // Check the condition before continuing.
    if (account.id === user?.id)
        return <Link to="/profile">تغيير كلمة مروري</Link>;
    // Render the interface for this component.
    return <>
        <button type="button" className="btn secondary" onClick={() => O(true)}>إعادة تعيين</button>
        {open && <div className="panel" style={{ minWidth: 220 }}>
            <h4>إعادة تعيين: {account.fullName}</h4>
            {password ? <>
                <p role="status">تم تعيين كلمة مرور جديدة. شاركها مع صاحب الحساب بطريقة آمنة.</p>
                <input readOnly dir="ltr" aria-label="كلمة المرور الجديدة" value={password} />
                <p>لن تظهر مجدداً بعد إغلاق هذه النافذة.</p>
            </> : <form onSubmit={submit}>
                <p>ستصبح كلمة المرور السابقة غير صالحة.</p>
                <label>كلمة مرور المدير<input
                    required
                    type="password"
                    autoComplete="current-password"
                    value={current}
                    onChange={e => S(e.target.value)} /></label>
                <Notice message={error} />
                <button className="btn primary" disabled={busy}>
                    {busy ? 'جار التنفيذ…' : 'تأكيد إعادة التعيين'}
                </button>
            </form>}
            <button type="button" className="btn ghost" disabled={busy} onClick={close}>إغلاق</button>
        </div>}
    </>;
}
