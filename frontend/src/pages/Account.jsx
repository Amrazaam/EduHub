// Login, profile and password recovery.
import { useAuth, Notice, Brand } from "../common.jsx";
import React, { useState, useEffect } from "react";
import { Link, Navigate, useNavigate, useLocation } from "react-router-dom";
import { api } from "../api.js";
import { Notifications } from "../features/Study.jsx";

export function AuthPage({ register = false }) { const [form, S] = useState({ fullName: '', email: '', password: '' }), [error, E] = useState(''), [busy, B] = useState(false), [showPassword, V] = useState(false); const { refresh } = useAuth(), nav = useNavigate(), loc = useLocation(); useEffect(() => { E(''); S({ fullName: '', email: '', password: '' }); }, [register]); const field = (name, type, label) => <label>{label}<span className={name === 'password' ? 'password-field' : ''}><input required type={name === 'password' && showPassword ? 'text' : type} minLength={name === 'password' && register ? 8 : undefined} value={form[name]} onChange={e => S({ ...form, [name]: e.target.value })}/>{name === 'password' && <button type="button" className="password-toggle" onClick={() => V(!showPassword)}>{showPassword ? 'إخفاء' : 'إظهار'}</button>}</span></label>; return <div className="auth-wrap"><div className="auth-panel"><Brand /><h1>{register ? 'أنشئ حسابك مجاناً' : 'أهلاً بعودتك'}</h1><p className="muted">{register ? 'ابدأ رحلتك التعليمية اليوم' : 'سجل دخولك لمتابعة رحلتك التعليمية'}</p><form onSubmit={async (e) => { e.preventDefault(); B(true); E(''); try {
    await api(register ? '/auth/register' : '/auth/login', 'POST', form);
    await refresh();
    const me = await api('/auth/me');
    nav(loc.state?.from || (me.roles.includes('Admin') ? '/admin' : me.roles.includes('Instructor') ? '/instructor/dashboard' : '/learning'));
}
catch (e) {
    E(e.message);
}
finally {
    B(false);
} }}>{register && field('fullName', 'text', 'الاسم الكامل')}{field('email', 'email', 'البريد الإلكتروني')}{field('password', 'password', 'كلمة المرور')}<Notice message={error}/><button disabled={busy} className="btn primary wide">{busy ? 'انتظر قليلاً…' : register ? 'إنشاء حساب طالب' : 'تسجيل الدخول'}</button></form>{!register && <p><Link to="/forgot-password">نسيت كلمة المرور؟</Link></p>}<p>{register ? 'لديك حساب بالفعل؟' : 'ليس لديك حساب؟'} <Link to={register ? '/login' : '/register'}>{register ? 'تسجيل الدخول' : 'أنشئ حساباً'}</Link></p></div><div className="auth-art"><h2>{register ? "ابدأ رحلتك التعليمية اليوم" : "تعلّم بسهولة وبخطوات بسيطة"}</h2><p>▣ كورسات في مجالات متنوعة</p><p>☆ معلمون وتقييمات من الطلاب</p><p>✓ شهادات إتمام للكورسات</p><div className="auth-quote">تعلم مهارة جديدة خطوة بخطوة — EduHub</div></div></div>; }

export function Profile() { const { user, refresh } = useAuth(), [form, S] = useState({ fullName: '', phoneNumber: '' }), [msg, M] = useState(''), [err, E] = useState(''); useEffect(() => { if (user?.authenticated)
    S({ fullName: user.fullName || '', phoneNumber: user.phoneNumber || '' }); }, [user]); if (user === null)
    return <p>جار التحميل...</p>; if (!user.authenticated)
    return <Navigate to="/login" replace/>; return <div className="catalog-layout"><aside className="panel filter-side"><b>الملف الشخصي</b>{user.roles.includes('Student') && <p><Link to="/payments">سجل المشتريات</Link></p>}<p><Link to="/faq">المساعدة</Link></p></aside><section className="panel"><h1>الملف الشخصي</h1><p className="avatar">{user.fullName?.[0]}</p><form onSubmit={async (e) => { e.preventDefault(); M(''); E(''); try {
    await api('/auth/profile', 'PUT', form);
    await refresh();
    M('تم حفظ التغييرات');
}
catch (e) {
    E(e.message);
} }}><label>الاسم الكامل<input required value={form.fullName} onChange={e => S({ ...form, fullName: e.target.value })}/></label><label>البريد الإلكتروني<input readOnly value={user.email}/></label><label>رقم الهاتف<input value={form.phoneNumber} onChange={e => S({ ...form, phoneNumber: e.target.value })}/></label><Notice message={err}/>{msg && <div className="result">{msg}</div>}<button className="btn primary">حفظ التغييرات</button></form><hr /><ChangePassword />{user.roles.includes('Student') && <Notifications />}</section></div>; }

export function RecoveryPage({ reset = false }) {
    const loc = useLocation(), nav = useNavigate(), { refresh } = useAuth();
    const query = new URLSearchParams(loc.search);
    const [email, S] = useState(query.get('email') || ''), [password, P] = useState(''), [confirm, C] = useState(''), [busy, B] = useState(false), [error, E] = useState(''), [message, M] = useState(''), [complete, D] = useState(false);
    useEffect(() => { S(new URLSearchParams(loc.search).get('email') || ''); P(''); C(''); E(''); M(''); D(false); }, [reset, loc.search]);
    async function submit(e) {
        e.preventDefault();
        E('');
        M('');
        if (reset && password !== confirm) {
            E('كلمتا المرور غير متطابقتين.');
            return;
        }
        if (reset && !query.get('token')) {
            E('رابط الاستعادة غير صالح.');
            return;
        }
        B(true);
        try {
            const result = await api(reset ? '/auth/reset-password' : '/auth/forgot-password', 'POST', reset ? { email, token: query.get('token'), newPassword: password } : { email });
            P('');
            C('');
            M(result.message);
            D(true);
            if (reset) {
                await refresh();
                nav('/login', { replace: true });
            }
        }
        catch (err) {
            E(err.message);
        }
        finally {
            B(false);
        }
    }
    return <div className="auth-wrap"><div className="auth-panel"><Brand /><h1>{reset ? 'تعيين كلمة مرور جديدة' : 'استعادة كلمة المرور'}</h1>
    <p className="muted">{reset ? 'اكتب كلمة مرور جديدة لحسابك.' : 'أدخل البريد الإلكتروني لإرسال رابط الاستعادة.'}</p>
    <form onSubmit={submit}><label>البريد الإلكتروني<input type="email" required autoComplete="email" value={email} readOnly={reset} onChange={e => S(e.target.value)}/></label>
      {reset && <><label>كلمة المرور الجديدة<input type="password" minLength={8} maxLength={100} required autoComplete="new-password" value={password} onChange={e => P(e.target.value)}/></label><label>تأكيد كلمة المرور<input type="password" minLength={8} maxLength={100} required autoComplete="new-password" value={confirm} onChange={e => C(e.target.value)}/></label></>}
      <Notice message={error}/>{message && <p className="result" role="status">{message}</p>}
      <button className="btn primary wide" disabled={busy || complete}>{busy ? 'جار التنفيذ…' : reset ? 'حفظ كلمة المرور' : 'إرسال رابط الاستعادة'}</button>
    </form><p><Link to="/login">العودة لتسجيل الدخول</Link></p></div><div className="auth-art"><h2>حسابك في أمان</h2><p>رابط الاستعادة صالح لمدة 30 دقيقة.</p></div></div>;
}

export function ChangePassword() {
    const [current, S] = useState(''), [password, P] = useState(''), [confirm, C] = useState(''), [busy, B] = useState(false), [error, E] = useState(''), [message, M] = useState('');
    async function submit(e) { e.preventDefault(); E(''); M(''); if (password !== confirm) {
        E('كلمتا المرور غير متطابقتين.');
        return;
    } B(true); try {
        const r = await api('/auth/change-password', 'POST', { currentPassword: current, newPassword: password });
        S('');
        P('');
        C('');
        M(r.message);
    }
    catch (err) {
        E(err.message);
    }
    finally {
        B(false);
    } }
    return <div><h2>تغيير كلمة المرور</h2><form onSubmit={submit}><label>كلمة المرور الحالية<input required type="password" autoComplete="current-password" value={current} onChange={e => S(e.target.value)}/></label><label>كلمة المرور الجديدة<input required type="password" autoComplete="new-password" minLength={8} maxLength={100} value={password} onChange={e => P(e.target.value)}/></label><label>تأكيد كلمة المرور<input required type="password" autoComplete="new-password" minLength={8} maxLength={100} value={confirm} onChange={e => C(e.target.value)}/></label><Notice message={error}/>{message && <p className="result" role="status">{message}</p>}<button className="btn primary" disabled={busy}>{busy ? 'جار الحفظ…' : 'تغيير كلمة المرور'}</button></form></div>;
}
