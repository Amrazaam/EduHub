// Public course catalog, search, cart and instructor browsing.
import { useAuth, money, ar, useLoad, Load, Notice, Action, useStored, Heading } from "../common.jsx";
import React, { useState, useEffect } from "react";
import { Link, useNavigate, useParams, useLocation } from "react-router-dom";
import { api } from "../api.js";
import { CheckoutBox } from "../features/Checkout.jsx";
// Define home and handle its main operations.
export function Home() {
    const s = useLoad('/courses'), cats = useLoad('/categories'), teachers = useLoad('/instructors'), [category, C] = useState(''), [query, Q] = useState('');
    const { user } = useAuth(), nav = useNavigate();
    const rows = s.data || [];
    const featured = rows.filter(c => !category || c.category === category).slice(0, 8);
    return <>
        <section className="hero new-hero">
            <div>
                <span className="eyebrow">مهارات جديدة، فرص أكبر</span>
                <h1>اتعلم بطريقتك،<br /><span>وابني مستقبلك</span></h1>
                <p>اكتشف كورسات في مجالات مختلفة، اتعلم مع معلمين متخصصين وتابع تقدمك خطوة بخطوة.</p>
                <form
                    className="hero-search"
                    onSubmit={e => {
                        e.preventDefault();
                        nav('/courses?search=' + encodeURIComponent(query.trim()));
                    }}>
                    <input
                        aria-label="ابحث عن كورس"
                        placeholder="نفسك تتعلم إيه النهارده؟"
                        value={query}
                        onChange={e => Q(e.target.value)} />
                    <button className="btn primary">بحث</button>
                </form>
                <div className="actions hero-actions">
                    <Link
                        className="btn primary"
                        to={user?.authenticated ? (user.roles.includes('Student') ? '/learning' : user.roles.includes('Instructor') ? '/instructor/dashboard' : '/admin') : '/register'}>
                        {user?.authenticated ? 'لوحة حسابي' : 'ابدأ التعلم'}
                    </Link>
                    <Link className="btn outline" to="/courses">تصفح الكورسات ←</Link>
                </div>
                <div className="hero-stats">
                    <div>
                        <b>
                            {s.data?.length ?? '—'}
                        </b>
                        <small>كورس متاح</small>
                    </div>
                    <div>
                        <b>
                            {cats.data?.length ?? '—'}
                        </b>
                        <small>مجال للتعلم</small>
                    </div>
                    <div>
                        <b>
                            {teachers.data?.length ?? '—'}
                        </b>
                        <small>معلم مسجل</small>
                    </div>
                </div>
            </div>
            <div className="hero-art new-hero-art">
                <div className="orb" />
                <div className="hero-art-content">
                    <span className="hero-art-label">مكتبة EduHub</span>
                    <svg viewBox="0 0 200 140" width="160" height="112" aria-hidden="true">
                        <rect
                            x="20"
                            y="28"
                            width="160"
                            height="90"
                            rx="14"
                            fill="#ffffff"
                            fillOpacity=".16"
                            stroke="#ffffff"
                            strokeWidth="2" />
                        <rect x="35" y="43" width="130" height="60" rx="7" fill="#ffffff" fillOpacity=".19" />
                        <circle cx="100" cy="72" r="22" fill="white" />
                        <path d="M94 60 L111 72 L94 84 Z" fill="#5143e8" />
                        <path d="M75 127h50" stroke="white" strokeWidth="5" strokeLinecap="round" />
                    </svg>
                    <h2>تعلم من أي مكان</h2>
                    <Link className="btn white" to="/courses">اكتشف المكتبة</Link>
                </div>
                <div className="hero-mini">
                    <b>
                        {rows.filter(c => Number(c.price) === 0).length}
                    </b>
                    <span>كورسات مجانية</span>
                    <Link to="/courses?free=1">تصفحها ←</Link>
                </div>
            </div>
        </section>
        <section className="home-benefits">
            <Heading title="اختار مجال اهتمامك" subtitle="ابدأ من المجال اللي يناسب أهدافك" />
            <Load state={cats}>
                {items => <div className="category-grid">
                    {items.map((c, i) => <Link className="category-tile" key={c.id} to={'/courses?category=' + c.id}>
                        <span className={'category-symbol theme' + i % 6}>
                            {['⌘', '✎', '▥', 'Aa', '◫', '▷'][i % 6]}
                        </span>
                        <b>
                            {ar(c.name)}
                        </b>
                        <small>{rows.filter(x => x.categoryId === c.id).length} كورس</small>
                        <span className="category-arrow">←</span>
                    </Link>)}
                </div>}
            </Load>
        </section>
        <section className="featured">
            <Heading title="اكتشف الكورسات" subtitle="ابدأ بكورس يناسب مستواك">
                <Link className="btn outline" to="/courses">عرض الكل ←</Link>
            </Heading>
            <div className="actions tabs">
                <button className={`btn ${!category ? 'primary' : 'secondary'}`} onClick={() => C('')}>الكل</button>
                {cats.data?.map(c => <button
                    key={c.id}
                    className={`btn ${category === c.name ? 'primary' : 'secondary'}`}
                    onClick={() => C(c.name)}>
                    {ar(c.name)}
                </button>)}
            </div>
            <Load state={s}>
                {() => featured.length ? <div className="cards home-cards">
                    {featured.map(c => <CourseCard key={c.id} c={c} />)}
                </div> : <div className="empty">لا توجد كورسات في هذا المجال بعد.</div>}
            </Load>
        </section>
        <section className="home-benefits">
            <Heading title="تعرف على المعلمين" subtitle="اختر معلمك وابدأ التعلم">
                <Link className="btn outline" to="/instructors">كل المعلمين ←</Link>
            </Heading>
            <Load state={teachers}>
                {items => <div className="cards home-cards">
                    {items.slice(0, 4).map((x, i) => <TeacherCard key={x.id} x={x} i={i} />)}
                </div>}
            </Load>
        </section>
        <section className="cta">
            <h2>جاهز تبدأ رحلتك التعليمية؟</h2>
            <p>اختار كورسك وابدأ أول درس النهارده.</p>
            <Link className="btn white" to="/courses">تصفح الكورسات</Link>
        </section>
    </>;
}
// Define course card and handle its main operations.
export function CourseCard({ c }) {
    const [fav, F] = useStored('eduhub-favorites'), [cart, T] = useStored('eduhub-cart');
    return <article className="course-card">
        <div className={`thumb theme${c.id % 6}`}>
            <Link className="thumb-link" to={`/course/${c.id}`} aria-label={c.title}>
                {c.thumbnailUrl && <img src={c.thumbnailUrl} alt="" onError={e => e.currentTarget.style.display = 'none'} />}
            </Link>
            <span className="chip">
                {ar(c.category || c.level)}
            </span>
            <button
                className="favorite"
                title={fav.includes(c.id) ? 'إزالة من المفضلة' : 'حفظ في المفضلة'}
                aria-label="حفظ في المفضلة"
                aria-pressed={fav.includes(c.id)}
                onClick={() => F(c.id)}>
                {fav.includes(c.id) ? '♥' : '♡'}
            </button>
        </div>
        <div className="card-body">
            <Link to={`/course/${c.id}`}>
                <h3>
                    {c.title}
                </h3>
            </Link>
            <p>
                {c.instructor}
            </p>
            <div className="card-meta">
                <span>★ {c.rating ? c.rating.toFixed(1) : 'جديد'}</span>
                <span>{c.lessonCount} درس</span>
            </div>
            <div className="card-bottom">
                <strong>
                    {money(c.price)}
                </strong>
                <button
                    className="icon-btn"
                    title={cart.includes(c.id) ? 'إزالة من السلة' : 'إضافة إلى السلة'}
                    aria-label="إضافة إلى السلة"
                    aria-pressed={cart.includes(c.id)}
                    onClick={() => T(c.id)}>
                    {cart.includes(c.id) ? '✓' : '🛒'}
                </button>
            </div>
        </div>
    </article>;
}
// Define catalog and handle its main operations.
export function Catalog() {
    // Prepare loc.
    const loc = useLocation(), params = new URLSearchParams(loc.search);
    // Keep search, s in React state.
    const [search, S] = useState(params.get('search') || ''), [cat, C] = useState(params.get('category') || ''), [level, L] = useState(''), [price, P] = useState(params.get('free') === '1' ? 0 : 10000), [sort, O] = useState('new'), [teacher, T] = useState(params.get('teacher') || '');
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        const p = new URLSearchParams(loc.search);
        S(p.get('search') || '');
        C(p.get('category') || '');
        P(p.get('free') === '1' ? 0 : 10000);
        T(p.get('teacher') || '');
    }, [loc.search]);
    // Prepare cats.
    const cats = useLoad('/categories'), s = useLoad(`/courses?${new URLSearchParams({ search, ...(cat ? { category: cat } : {}), ...(level ? { level } : {}) })}`);
    // Render the interface for this component.
    return <>
        <div className="catalog-banner">
            <h1>كل الكورسات</h1>
            <input
                aria-label="بحث"
                placeholder="ابحث عن كورس أو مهارة..."
                value={search}
                onChange={e => S(e.target.value)} />
        </div>
        <div className="catalog-layout">
            <aside className="panel filter-side">
                <h3>التصنيف</h3>
                <label className="radio"><input type="radio" checked={!cat} onChange={() => C('')} />كل التصنيفات</label>
                {cats.data?.map(c => <label key={c.id} className="radio">
                    <input type="radio" checked={cat === String(c.id)} onChange={() => C(String(c.id))} />
                    {ar(c.name)}
                </label>)}
                <h3>المستوى</h3>
                {['', 'Beginner', 'Intermediate', 'Advanced'].map(x => <label key={x} className="radio">
                    <input type="radio" checked={level === x} onChange={() => L(x)} />
                    {x ? ar(x) : 'كل المستويات'}
                </label>)}
                {teacher && <div>
                    <h3>المعلم</h3>
                    <button className="btn secondary" onClick={() => T('')}>{teacher} ×</button>
                </div>}
                <h3>السعر</h3>
                <input type="range" min="0" max="10000" step="50" value={price} onChange={e => P(+e.target.value)} />
                <small>حتى {money(price)}</small>
                <button
                    className="btn outline wide"
                    onClick={() => {
                        S('');
                        C('');
                        L('');
                        P(10000);
                        T('');
                        O('new');
                    }}>مسح الفلاتر</button>
            </aside>
            <div>
                <Load state={s}>
                    {rows => {
                        // Prepare items.
                        let items = rows.filter(c => c.price <= price && (!teacher || c.instructor === teacher));
                        // Check the condition before continuing.
                        if (sort === 'price')
                            items.sort((a, b) => a.price - b.price);
                        // Check the condition before continuing.
                        if (sort === 'rating')
                            items.sort((a, b) => b.rating - a.rating);
                        // Render the interface for this component.
                        return <>
                            <div className="list-heading">
                                <span>عرض {items.length} كورس</span>
                                <select value={sort} onChange={e => O(e.target.value)}>
                                    <option value="new">الأحدث</option>
                                    <option value="rating">الأعلى تقييماً</option>
                                    <option value="price">الأقل سعراً</option>
                                </select>
                            </div>
                            <div className="cards">
                                {items.map(c => <CourseCard c={c} key={c.id} />)}
                            </div>
                            {!items.length && <div className="empty">لا توجد كورسات مطابقة.</div>}
                        </>;
                    }}
                </Load>
            </div>
        </div>
    </>;
}
// Define details and handle its main operations.
export function Details() {
    // Get the navigation helper for changing pages.
    const { id } = useParams(), s = useLoad(`/courses/${id}`), { user } = useAuth(), nav = useNavigate();
    // Keep error, e in React state.
    const [error, E] = useState(''), [rating, R] = useState(5), [comment, C] = useState('');
    // Define act and handle its main operations.
    async function act(path) {
        E('');
        // Handle errors from the operations in this block.
        try {
            // Send the request to the backend.
            await api(path, 'POST');
            s.reload();
        }
        catch (e) {
            E(e.message);
        }
    }
    // Render the interface for this component.
    return <Load state={s}>
        {c => <>
            <div className="detail-hero">
                <div>
                    <Link to="/courses" className="light-link">← كل الكورسات</Link>
                    <p className="eyebrow light">{c.category} / {ar(c.level)}</p>
                    <h1>
                        {c.title}
                    </h1>
                    <p>
                        {c.description}
                    </p>
                    <p>المعلم: <strong>
                        {c.instructor}
                    </strong></p>
                    <span className="pill">
                        {ar(c.status)}
                    </span>
                </div>
                <div className="purchase">
                    <div className="purchase-preview" aria-label="غلاف الكورس">
                        {c.thumbnailUrl ? <img src={c.thumbnailUrl} alt="" style={{ width: '100%', height: '100%', objectFit: 'cover' }} /> : '▣'}
                    </div>
                    <h2>
                        {money(c.price)}
                    </h2>
                    {c.enrolled ? <Link className="btn primary wide" to={`/learn/${id}`}>متابعة التعلم</Link> : !user?.authenticated ? <Link className="btn primary wide" to="/login" state={{ from: `/course/${id}` }}>سجل دخولك للاشتراك</Link> : user.roles.includes('Student') && c.status === 'Published' ? <Action onClick={async () => {
                        // Check the condition before continuing.
                        if (c.price === 0) {
                            await act(`/courses/${id}/enroll`);
                        }
                        else {
                            // Handle errors from the operations in this block.
                            try {
                                // Load data from the backend API.
                                const d = await api(`/payments/checkout/${id}`, 'POST');
                                // Navigate the browser to the requested URL.
                                window.location.assign(d.url);
                            }
                            catch (e) {
                                E(e.message);
                            }
                        }
                    }}>
                        {c.price === 0 ? 'اشترك مجاناً' : 'اشتر الآن'}
                    </Action> : <p>متاح لحسابات الطلاب</p>}
                    <Notice message={error} />
                    <p className="muted">{c.sections.reduce((n, s) => n + s.lessons.length, 0)} درس · تعلم بالسرعة التي تناسبك</p>
                </div>
            </div>
            <div className="split">
                <section className="panel">
                    <h2>محتوى الكورس</h2>
                    {c.sections.map(s => <details className="section" key={s.id} open>
                        <summary>{s.title} <span>{s.lessons.length} درس</span></summary>
                        {s.lessons.map(l => <div key={l.id} className="lesson-row">▷ {l.title}<span>{l.durationSeconds} ث</span></div>)}
                    </details>)}
                </section>
                <section className="panel">
                    <h2>آراء الطلاب</h2>
                    {c.reviews.length === 0 && <p className="muted">لا توجد تقييمات بعد.</p>}
                    {c.reviews.map(r => <article key={r.id} className="review">
                        <strong>
                            {r.student}
                        </strong>
                        <p className="stars">
                            {'★'.repeat(r.rating)}
                        </p>
                        <p>
                            {r.comment}
                        </p>
                        <small>مفيد: {r.helpful || 0}</small>
                        {user?.roles?.includes('Student') && <button
                            className="btn ghost"
                            onClick={async () => {
                                // Handle errors from the operations in this block.
                                try {
                                    // Send the request to the backend.
                                    await api(`/study/reviews/${r.id}/helpful`, 'POST');
                                    s.reload();
                                }
                                catch (e) {
                                    E(e.message);
                                }
                            }}>مفيد</button>}
                    </article>)}
                    {c.enrolled && <form onSubmit={async (e) => {
                        // Prevent the browser default action for this event.
                        e.preventDefault();
                        // Handle errors from the operations in this block.
                        try {
                            // Send the request to the backend.
                            await api(`/courses/${id}/review`, 'POST', { rating, comment });
                            C('');
                            s.reload();
                        }
                        catch (e) {
                            E(e.message);
                        }
                    }}>
                        <label>التقييم<select value={rating} onChange={e => R(+e.target.value)}>
                            {[5, 4, 3, 2, 1].map(n => <option key={n}>
                                {n}
                            </option>)}
                        </select></label>
                        <label>التعليق<textarea required value={comment} onChange={e => C(e.target.value)} maxLength={1000} /></label>
                        <button className="btn primary">حفظ التقييم</button>
                    </form>}
                </section>
            </div>
        </>}
    </Load>;
}
// Define favorites and handle its main operations.
export function Favorites() {
    const s = useLoad('/courses'), [ids] = useStored('eduhub-favorites'), [, cart] = useStored('eduhub-cart');
    return <>
        <Heading title="قائمة المفضلة" subtitle="كورسات محفوظة للشراء لاحقاً">
            <button className="btn primary" onClick={() => ids.forEach(id => cart(id, true))}>نقل الكل إلى السلة</button>
        </Heading>
        <Load state={s}>
            {rows => <div className="cards home-cards">
                {rows.filter(c => ids.includes(c.id)).map(c => <CourseCard key={c.id} c={c} />)}
            </div>}
        </Load>
        {!ids.length && <div className="empty">لا توجد كورسات في المفضلة.</div>}
    </>;
}
// Define cart and handle its main operations.
export function Cart() {
    const s = useLoad('/courses'), [ids, T] = useStored('eduhub-cart'), { user } = useAuth();
    return <>
        <Heading title="سلة المشتريات" subtitle="راجع كورساتك قبل الاشتراك" />
        <Load state={s}>
            {rows => {
                const items = rows.filter(c => ids.includes(c.id));
                return <div className="cart-grid">
                    <div>
                        {items.map(c => <div className="panel cart-row" key={c.id}>
                            <div className={`thumb theme${c.id % 6}`}>
                                {c.thumbnailUrl && <img src={c.thumbnailUrl} alt="" />}
                            </div>
                            <div>
                                <Link to={`/course/${c.id}`}>
                                    <b>
                                        {c.title}
                                    </b>
                                </Link>
                                <p>
                                    {c.instructor}
                                </p>
                            </div>
                            <div>
                                <b>
                                    {money(c.price)}
                                </b>
                                <button className="btn ghost" onClick={() => T(c.id, false)}>إزالة</button>
                            </div>
                        </div>)}
                        {!items.length && <div className="empty">السلة فارغة</div>}
                    </div>
                    <CheckoutBox items={items} user={user} clear={() => items.forEach(x => T(x.id, false))} />
                </div>;
            }}
        </Load>
    </>;
}
// Define teacher card and handle its main operations.
export function TeacherCard({ x, i }) {
    return <div className="panel teacher" key={x.id}>
        <div className={`teacher-avatar theme${i % 6}`}>
            {x.name?.[0] || 'م'}
        </div>
        <h3>
            {x.name}
        </h3>
        <p>{x.courses} كورس منشور</p>
        <Link className="btn outline wide" to={'/courses?teacher=' + encodeURIComponent(x.name)}>عرض كورسات المعلم</Link>
    </div>;
}
// Define teachers and handle its main operations.
export function Teachers() {
    const s = useLoad('/instructors'), [q, Q] = useState('');
    return <>
        <div className="center-title">
            <h1>معلمونا</h1>
            <p className="muted">ابحث عن المعلم المناسب ليك</p>
            <input
                className="teacher-search"
                value={q}
                onChange={e => Q(e.target.value)}
                placeholder="ابحث باسم المعلم"
                aria-label="بحث عن معلم" />
        </div>
        <Load state={s}>
            {rows => {
                const items = rows.filter(x => x.name.toLowerCase().includes(q.toLowerCase()));
                return items.length ? <div className="cards home-cards">
                    {items.map((x, i) => <TeacherCard key={x.id} x={x} i={i} />)}
                </div> : <div className="empty">لا توجد نتائج مطابقة.</div>;
            }}
        </Load>
    </>;
}
// Define about and handle its main operations.
export function About() {
    return <>
        <div className="center-title catalog-banner">
            <h1>نبسّط التعلم للجميع</h1>
            <p>EduHub منصة تعليمية تجمع الكورسات والمعلمين في مكان واحد.</p>
        </div>
        <div className="panel">
            <h2>مهمتنا</h2>
            <p>نوفر تجربة تعلم مرنة من خلال كورسات، وتتبع التقدم، واختبارات وشهادات إتمام.</p>
        </div>
        <div className="benefit-grid three">
            {['الجودة أولاً', 'التعلم للجميع', 'المجتمع'].map(t => <div className="panel" key={t}>
                <span className="feature-icon">✦</span>
                <h3>
                    {t}
                </h3>
            </div>)}
        </div>
    </>;
}
// Define faq and handle its main operations.
export function Faq() {
    return <>
        <Heading title="الأسئلة الشائعة" />
        <div className="panel">
            {[['كيف أشترك في كورس؟', 'افتح تفاصيل الكورس وسجل دخولك كطالب ثم اضغط اشتراك.'], ['كيف أحصل على الشهادة؟', 'أكمل جميع الدروس ونجح في الاختبار إذا كان مطلوباً، ثم اختر إصدار الشهادة.'], ['هل الدفع حقيقي؟', 'هذه نسخة مشروع تعليمية؛ الدفع عبر Stripe Test Mode فقط عند إعداده.'], ['هل توجد استعادة كلمة مرور؟', 'خدمة البريد واستعادة كلمة المرور غير مفعلة في النسخة الحالية.']].map(([q, a]) => <details className="section" key={q}>
                <summary>
                    {q}
                </summary>
                <p>
                    {a}
                </p>
            </details>)}
        </div>
    </>;
}
