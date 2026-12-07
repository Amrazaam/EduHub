// Navigation and layouts shared by all routes.
import { useAuth, Notice, Brand, useStored } from "./common.jsx";
import React, { useState } from "react";
import { Link, NavLink, useNavigate, useLocation } from "react-router-dom";
import { api } from "./api.js";
// Define header and handle its main operations.
export function Header() {
    // Get the navigation helper for changing pages.
    const { user, refresh } = useAuth(), nav = useNavigate();
    // Keep error, e in React state.
    const [error, E] = useState(''), [favorites] = useStored('eduhub-favorites'), [cart] = useStored('eduhub-cart');
    // Render the interface for this component.
    return <header>
        <nav>
            <Brand />
            <div className="navlinks">
                <NavLink to="/">الرئيسية</NavLink>
                <NavLink to="/courses">الكورسات</NavLink>
                <NavLink to="/instructors">المعلمون</NavLink>
                <NavLink to="/about">عن المنصة</NavLink>
                {user?.roles?.includes('Student') && <NavLink to="/learning">كورساتي</NavLink>}
                {user?.roles?.includes('Instructor') && <NavLink to="/instructor/dashboard">لوحة التحكم</NavLink>}
                {user?.roles?.includes('Admin') && <NavLink to="/admin">الإدارة</NavLink>}
            </div>
            <div className="account">
                <Link className="icon-btn" aria-label="بحث" to="/courses">⌕</Link>
                <Link className="icon-btn" aria-label="المفضلة" to="/favorites">♡{favorites.length > 0 && <span className="nav-count">
                    {favorites.length}
                </span>}</Link>
                <Link className="icon-btn" aria-label="السلة" to="/cart">🛒{cart.length > 0 && <span className="nav-count">
                    {cart.length}
                </span>}</Link>
                {user?.authenticated ? <>
                    <Link className="avatar" to="/profile" title={user.fullName}>
                        {user.fullName?.[0] || 'U'}
                    </Link>
                    <button
                        className="btn ghost"
                        onClick={async () => {
                            // Handle errors from the operations in this block.
                            try {
                                // Send the request to the backend.
                                await api('/auth/logout', 'POST');
                                await refresh();
                                nav('/');
                            }
                            catch (e) {
                                E(e.message);
                            }
                        }}>خروج</button>
                </> : <Link className="btn primary" to="/login">تسجيل الدخول</Link>}
            </div>
        </nav>
        <Notice message={error} />
    </header>;
}
// Define footer and handle its main operations.
export function Footer() {
    return <footer>
        <div className="footer-inner">
            <div>
                <Brand />
                <p>منصة تعليمية بسيطة تجمع الكورسات والمعلمين في مكان واحد.</p>
            </div>
            <div>
                <b>المنصة</b>
                <Link to="/courses">الكورسات</Link>
                <Link to="/instructors">المعلمون</Link>
                <Link to="/about">عن المنصة</Link>
            </div>
            <div>
                <b>الدعم</b>
                <Link to="/faq">الأسئلة الشائعة</Link>
                <Link to="/verify">التحقق من الشهادة</Link>
            </div>
            <div>
                <b>حسابي</b>
                <Link to="/profile">الملف الشخصي</Link>
                <Link to="/favorites">المفضلة</Link>
            </div>
            <small>© 2026 EduHub. جميع الحقوق محفوظة.</small>
        </div>
    </footer>;
}
// Define shell and handle its main operations.
export function Shell({ children }) {
    const { pathname } = useLocation(), auth = ['/login', '/register', '/forgot-password', '/reset-password'].includes(pathname), studio = pathname.startsWith('/instructor') && pathname != '/instructors', classroom = pathname.startsWith('/learn/');
    const admin = pathname === '/admin';
    return auth ? <main className="auth-shell">
        {children}
    </main> : studio || admin ? <div className="dashboard-shell">
        <aside className="dashboard-nav">
            <Brand />
            {(admin ? [['/admin', 'لوحة الإدارة']] : [['/instructor/dashboard', 'لوحة التحكم'], ['/instructor/courses', 'كورساتي'], ['/instructor/new', 'إضافة كورس'], ['/instructor/students', 'الطلاب'], ['/instructor/revenue', 'الأرباح']]).map(([to, t]) => <NavLink key={to} to={to}>◇ {t}</NavLink>)}
            <Link to="/profile">⚙ الإعدادات</Link>
            <Link to="/">← الرئيسية</Link>
        </aside>
        <main className="dashboard-main">
            {children}
        </main>
    </div> : classroom ? <main className="classroom-shell">
        {children}
    </main> : <>
        <Header />
        <main className="container">
            {children}
        </main>
        <Footer />
        <nav className="mobile-nav">
            <NavLink to="/">⌂<small>الرئيسية</small></NavLink>
            <NavLink to="/courses">⌕<small>الكورسات</small></NavLink>
            <NavLink to="/favorites">♡<small>المفضلة</small></NavLink>
            <NavLink to="/learning">▣<small>كورساتي</small></NavLink>
            <NavLink to="/profile">♙<small>حسابي</small></NavLink>
        </nav>
    </>;
}
