// Shared auth state, API loading, formatting and reusable UI.
import React, { useState, useEffect, useContext, createContext } from "react";
import { Link, Navigate, useLocation } from "react-router-dom";
import { api } from "./api.js";
// Prepare auth.
export const Auth = createContext(null);
// Read shared application context.
export const useAuth = () => useContext(Auth);
// Prepare money.
export const money = x => Number(x) === 0 ? 'مجاني' : `${Number(x).toLocaleString('ar-EG', { maximumFractionDigits: 2 })} ج.م`;
// Prepare translate.
const translate = { Development: 'برمجة', Design: 'تصميم', Business: 'أعمال', Languages: 'لغات', 'Data Science': 'علم البيانات', Media: 'تصوير ومونتاج', Beginner: 'مبتدئ', Intermediate: 'متوسط', Advanced: 'متقدم', Draft: 'مسودة', Pending: 'قيد المراجعة', Published: 'منشور', Paid: 'مدفوع', Student: 'طالب', Instructor: 'معلم', Admin: 'مدير' };
// Prepare ar.
export const ar = x => translate[x] || x;
// Define use load and handle its main operations.
export function useLoad(path) {
    const [data, setData] = useState(null), [error, setError] = useState(''), [tick, setTick] = useState(0);
    useEffect(() => {
        let alive = true;
        setError('');
        setData(null);
        api(path).then(x => alive && setData(x)).catch(e => alive && setError(e.message));
        return () => {
            alive = false;
        };
    }, [path, tick]);
    return { data, error, reload: () => setTick(t => t + 1) };
}
// Define load and handle its main operations.
export function Load({ state, children }) {
    return state.error ? <div className="alert" role="alert">
        {state.error}
    </div> : state.data === null ? <p className="muted">جار التحميل…</p> : children(state.data);
}
// Define notice and handle its main operations.
export function Notice({ message }) {
    const success = typeof message === 'string' && /^تم (حفظ|رفع|إضافة|إنشاء|تحديث|إرسال|حذف)/.test(message);
    const friendly = { 'Stripe test checkout is not configured.': 'الدفع الإلكتروني غير متاح حالياً. يمكنك الاشتراك في كورس مجاني.', 'Stripe test checkout is not configured': 'الدفع الإلكتروني غير متاح حالياً. يمكنك الاشتراك في كورس مجاني.' };
    return message ? <p role={success ? 'status' : 'alert'} className={success ? 'result' : 'alert'}>
        {friendly[message] || message}
    </p> : null;
}
// Define progress and handle its main operations.
export function Progress({ value }) {
    return <div className="progresswrap">
        <div className="progress">
            <span style={{ width: `${value}%` }} />
        </div>
        <small>{value}% مكتمل</small>
    </div>;
}
// Define action and handle its main operations.
export function Action({ children, onClick, kind = 'primary', ...rest }) {
    // Keep busy, s in React state.
    const [busy, S] = useState(false);
    // Render the interface for this component.
    return <button
        type="button"
        className={`btn ${kind}`}
        {...rest}
        disabled={busy || rest.disabled}
        onClick={async () => {
            S(true);
            // Handle errors from the operations in this block.
            try {
                await onClick();
            }
            finally {
                S(false);
            }
        }}>
        {busy ? 'جار التنفيذ…' : children}
    </button>;
}
// Define brand and handle its main operations.
export function Brand() {
    return <Link className="brand" to="/" aria-label="EduHub – الرئيسية">
        <img className="brand-image" src="/eduhub-logo.webp" alt="EduHub" width="156" height="46" />
    </Link>;
}
// Define stored and handle its main operations.
function stored(key) {
    // Handle errors from the operations in this block.
    try {
        // Return the result of this operation.
        return JSON.parse(localStorage.getItem(key) || '[]');
    }
    catch {
        // Return the result of this operation.
        return [];
    }
}
// Define use stored and handle its main operations.
export function useStored(key) {
    const [ids, S] = useState(() => stored(key));
    useEffect(() => {
        const fn = () => S(stored(key));
        window.addEventListener('eduhub-list', fn);
        return () => window.removeEventListener('eduhub-list', fn);
    }, [key]);
    function toggle(id, force) {
        const current = stored(key);
        const next = (force === true || !current.includes(id) && force !== false) ? [...new Set([...current, id])] : current.filter(x => x !== id);
        localStorage.setItem(key, JSON.stringify(next));
        S(next);
        window.dispatchEvent(new Event('eduhub-list'));
    }
    return [ids, toggle];
}
// Define guard and handle its main operations.
export function Guard({ role, children }) {
    // Prepare { user }.
    const { user } = useAuth();
    // Prepare l.
    const l = useLocation();
    // Check the condition before continuing.
    if (user === null)
        return <p>جار التحقق من الجلسة…</p>;
    // Check the condition before continuing.
    if (!user.authenticated)
        return <Navigate to="/login" state={{ from: l.pathname }} replace />;
    // Return the result of this operation.
    return user.roles.includes(role) ? children : <div className="empty">
        <h2>غير مصرح بالدخول</h2>
        <p>هذه الصفحة مخصصة لحساب {ar(role)}.</p>
        <Link to="/">العودة للرئيسية</Link>
    </div>;
}
// Define heading and handle its main operations.
export function Heading({ kicker, title, subtitle, children }) {
    return <div className="heading">
        <div>
            <span className="eyebrow">
                {kicker}
            </span>
            <h1>
                {title}
            </h1>
            {subtitle && <p>
                {subtitle}
            </p>}
        </div>
        {children}
    </div>;
}
