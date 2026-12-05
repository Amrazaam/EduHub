// Shared auth state, API loading, formatting and reusable UI.
import React, { useState, useEffect, useContext, createContext } from "react";
import { Link, Navigate, useLocation } from "react-router-dom";
import { api } from "./api.js";

export const Auth = createContext(null);

export const useAuth = () => useContext(Auth);

export const money = x => Number(x) === 0 ? 'مجاني' : `${Number(x).toLocaleString('ar-EG', { maximumFractionDigits: 2 })} ج.م`;

const translate = { Development: 'برمجة', Design: 'تصميم', Business: 'أعمال', Languages: 'لغات', 'Data Science': 'علم البيانات', Media: 'تصوير ومونتاج', Beginner: 'مبتدئ', Intermediate: 'متوسط', Advanced: 'متقدم', Draft: 'مسودة', Pending: 'قيد المراجعة', Published: 'منشور', Paid: 'مدفوع', Student: 'طالب', Instructor: 'معلم', Admin: 'مدير' };

export const ar = x => translate[x] || x;

export function useLoad(path) { const [data, setData] = useState(null), [error, setError] = useState(''), [tick, setTick] = useState(0); useEffect(() => { let alive = true; setError(''); setData(null); api(path).then(x => alive && setData(x)).catch(e => alive && setError(e.message)); return () => { alive = false; }; }, [path, tick]); return { data, error, reload: () => setTick(t => t + 1) }; }

export function Load({ state, children }) { return state.error ? <div className="alert" role="alert">{state.error}</div> : state.data === null ? <p className="muted">جار التحميل…</p> : children(state.data); }

export function Notice({ message }) { const success = typeof message === 'string' && /^تم (حفظ|رفع|إضافة|إنشاء|تحديث|إرسال|حذف)/.test(message); const friendly = { 'Stripe test checkout is not configured.': 'الدفع الإلكتروني غير متاح حالياً. يمكنك الاشتراك في كورس مجاني.', 'Stripe test checkout is not configured': 'الدفع الإلكتروني غير متاح حالياً. يمكنك الاشتراك في كورس مجاني.' }; return message ? <p role={success ? 'status' : 'alert'} className={success ? 'result' : 'alert'}>{friendly[message] || message}</p> : null; }

export function Progress({ value }) { return <div className="progresswrap"><div className="progress"><span style={{ width: `${value}%` }}/></div><small>{value}% مكتمل</small></div>; }

export function Action({ children, onClick, kind = 'primary', ...rest }) { const [busy, S] = useState(false); return <button type="button" className={`btn ${kind}`} {...rest} disabled={busy || rest.disabled} onClick={async () => { S(true); try {
    await onClick();
}
finally {
    S(false);
} }}>{busy ? 'جار التنفيذ…' : children}</button>; }

export function Brand() { return <Link className="brand" to="/" aria-label="EduHub – الرئيسية"><img className="brand-image" src="/eduhub-logo.webp" alt="EduHub" width="156" height="46"/></Link>; }

function stored(key) { try {
    return JSON.parse(localStorage.getItem(key) || '[]');
}
catch {
    return [];
} }

export function useStored(key) { const [ids, S] = useState(() => stored(key)); useEffect(() => { const fn = () => S(stored(key)); window.addEventListener('eduhub-list', fn); return () => window.removeEventListener('eduhub-list', fn); }, [key]); function toggle(id, force) { const current = stored(key); const next = (force === true || !current.includes(id) && force !== false) ? [...new Set([...current, id])] : current.filter(x => x !== id); localStorage.setItem(key, JSON.stringify(next)); S(next); window.dispatchEvent(new Event('eduhub-list')); } return [ids, toggle]; }

export function Guard({ role, children }) { const { user } = useAuth(); const l = useLocation(); if (user === null)
    return <p>جار التحقق من الجلسة…</p>; if (!user.authenticated)
    return <Navigate to="/login" state={{ from: l.pathname }} replace/>; return user.roles.includes(role) ? children : <div className="empty"><h2>غير مصرح بالدخول</h2><p>هذه الصفحة مخصصة لحساب {ar(role)}.</p><Link to="/">العودة للرئيسية</Link></div>; }

export function Heading({ kicker, title, subtitle, children }) { return <div className="heading"><div><span className="eyebrow">{kicker}</span><h1>{title}</h1>{subtitle && <p>{subtitle}</p>}</div>{children}</div>; }
