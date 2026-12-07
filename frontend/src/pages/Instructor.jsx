// Instructor dashboard and course authoring.
import { useAuth, money, ar, useLoad, Load, Notice, Progress, Action, Heading } from "../common.jsx";
import React, { useState, useEffect } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { api } from "../api.js";
import { CourseDiscussion } from "../features/Study.jsx";
import { ThumbnailUpload } from "../features/Management.jsx";
import { QuizEditor } from "../features/QuizEditor.jsx";
import { Reorder } from "../features/Reorder.jsx";
import { BulkUpload } from "../features/BulkUpload.jsx";
// Define instructor and handle its main operations.
export function Instructor() {
    // Keep s in React state.
    const s = useLoad('/instructor/courses'), [error, E] = useState(''), [filter, F] = useState('all'), [search, Q] = useState('');
    // Load data from the backend API.
    const update = async (path, method = 'POST') => {
        // Handle errors from the operations in this block.
        try {
            // Send the request to the backend.
            await api(path, method);
            s.reload();
        }
        catch (e) {
            E(e.message);
        }
    };
    // Render the interface for this component.
    return <>
        <Heading title="كورساتي" subtitle="إدارة كل كورساتك في مكان واحد">
            <Link className="btn primary" to="/instructor/new">+ إضافة كورس جديد</Link>
        </Heading>
        <Notice message={error} />
        <div className="list-heading">
            <div className="actions tabs">
                {[['all', 'الكل'], ['Published', 'منشور'], ['Draft', 'مسودة'], ['Pending', 'قيد المراجعة']].map(([v, t]) => <button key={v} className={`btn ${filter === v ? 'primary' : 'secondary'}`} onClick={() => F(v)}>
                    {t}
                </button>)}
            </div>
            <input
                style={{ maxWidth: 230 }}
                placeholder="ابحث في كورساتك..."
                value={search}
                onChange={e => Q(e.target.value)} />
        </div>
        <Load state={s}>
            {rows => <div className="cards">
                {rows.filter(c => (filter === 'all' || filter === c.status) && c.title.toLowerCase().includes(search.toLowerCase())).map(c => <article className="course-card" key={c.id}>
                    <div className={`thumb theme${c.id % 6}`}>
                        {c.thumbnailUrl && <img src={c.thumbnailUrl} alt="" />}
                    </div>
                    <div className="card-body">
                        <h3>
                            {c.title}
                        </h3>
                        <span className="pill">
                            {ar(c.status)}
                        </span>
                        <div className="card-meta">
                            <span>{c.lessonCount} درس</span>
                            <strong>
                                {money(c.price)}
                            </strong>
                        </div>
                        <div className="actions card-bottom">
                            <Link className="btn secondary" to={`/instructor/edit/${c.id}`}>تعديل</Link>
                            {c.status === 'Draft' ? <>
                                <Action onClick={() => update(`/instructor/courses/${c.id}/status/Pending`)}>إرسال للمراجعة</Action>
                                <Action
                                    kind="danger"
                                    onClick={() => window.confirm('حذف المسودة؟') ? update(`/instructor/courses/${c.id}`, 'DELETE') : Promise.resolve()}>حذف</Action>
                            </> : <Action kind="secondary" onClick={() => update(`/instructor/courses/${c.id}/status/Draft`)}>العودة للمسودة</Action>}
                        </div>
                    </div>
                </article>)}
            </div>}
        </Load>
    </>;
}
// Prepare empty course.
const emptyCourse = { title: '', description: '', categoryId: 0, level: 'Beginner', price: 0, thumbnailUrl: '' };
// Define course editor and handle its main operations.
export function CourseEditor() {
    // Get the navigation helper for changing pages.
    const { id } = useParams(), nav = useNavigate(), cats = useLoad('/categories');
    // Keep course, s in React state.
    const [course, S] = useState(emptyCourse), [details, D] = useState(null), [error, E] = useState(''), [message, M] = useState('');
    // Define refresh and handle its main operations.
    async function refresh() {
        // Check the condition before continuing.
        if (id) {
            // Handle errors from the operations in this block.
            try {
                // Load data from the backend API.
                const x = await api(`/courses/${id}`);
                D(x);
                S({ title: x.title, description: x.description, categoryId: x.categoryId, level: x.level, price: x.price, thumbnailUrl: x.thumbnailUrl });
            }
            catch (e) {
                E(e.message);
            }
        }
    }
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        D(null);
        S(emptyCourse);
        E('');
        refresh();
    }, [id]);
    // Prepare field.
    const field = (name, label, type = 'text') => <label>
        {label}
        <input
            type={type}
            value={course[name]}
            required={name === 'title' || name === 'price'}
            min={type === 'number' ? 0 : undefined}
            step={type === 'number' ? '0.01' : undefined}
            onChange={e => S({ ...course, [name]: type === 'number' ? +e.target.value : e.target.value })} />
    </label>;
    // Define save and handle its main operations.
    async function save(e) {
        // Prevent the browser default action for this event.
        e.preventDefault();
        E('');
        M('');
        // Handle errors from the operations in this block.
        try {
            // Load data from the backend API.
            const x = await api(id ? `/instructor/courses/${id}` : '/instructor/courses', id ? 'PUT' : 'POST', course);
            // Check the condition before continuing.
            if (!id)
                nav(`/instructor/edit/${x.id}`);
            else {
                await refresh();
                M('تم حفظ الكورس.');
            }
        }
        catch (e) {
            E(e.message);
        }
    }
    // Prepare editable.
    const editable = !id || details?.status === 'Draft';
    // Render the interface for this component.
    return <>
        <Heading kicker="إدارة المحتوى" title={id ? 'تعديل الكورس' : 'إضافة كورس جديد'}>
            <Link to="/instructor">← لوحة التحكم</Link>
        </Heading>
        <Notice message={error} />
        {message && <div className="result">
            {message}
        </div>}
        <div className="panel builder-panel">
            <form onSubmit={save}>
                {!editable && <p className="muted">أعد الكورس إلى مسودة من لوحة المعلم قبل التعديل.</p>}
                <fieldset disabled={!editable}>
                    {field('title', 'عنوان الكورس')}
                    <label>وصف الكورس<textarea
                        required
                        minLength={10}
                        value={course.description}
                        onChange={e => S({ ...course, description: e.target.value })} /></label>
                    <div className="form-grid">
                        <label>التصنيف<select
                            required
                            value={course.categoryId}
                            onChange={e => S({ ...course, categoryId: +e.target.value })}>
                            <option value="0">اختر التصنيف</option>
                            {cats.data?.map(c => <option key={c.id} value={c.id}>
                                {ar(c.name)}
                            </option>)}
                        </select></label>
                        <label>المستوى<select value={course.level} onChange={e => S({ ...course, level: e.target.value })}>
                            {['Beginner', 'Intermediate', 'Advanced'].map(x => <option key={x} value={x}>
                                {ar(x)}
                            </option>)}
                        </select></label>
                        {field('price', 'السعر (ج.م)', 'number')}
                        {field('thumbnailUrl', 'رابط صورة الكورس HTTPS')}
                    </div>
                    <button className="btn primary">
                        {id ? 'حفظ التغييرات' : 'حفظ كمسودة'}
                    </button>
                </fieldset>
            </form>
        </div>
        {id && details && <>
            <>
                {editable && <ThumbnailUpload id={id} refresh={refresh} />}
                <CourseDiscussion courseId={id} instructor />
            </>
            <Curriculum details={details} refresh={refresh} editable={editable} />
            <QuizEditor id={id} editable={editable} />
        </>}
    </>;
}
// Define curriculum and handle its main operations.
export function Curriculum({ details, refresh, editable }) {
    // Keep title, t in React state.
    const [title, T] = useState(''), [order, O] = useState(1), [error, E] = useState('');
    // Define run and handle its main operations.
    async function run(path, method, body) {
        E('');
        // Handle errors from the operations in this block.
        try {
            // Send the request to the backend.
            await api(path, method, body);
            await refresh();
            // Return the result of this operation.
            return true;
        }
        catch (e) {
            E(e.message);
            // Return the result of this operation.
            return false;
        }
    }
    // Render the interface for this component.
    return <div className="panel">
        <h2>محتوى الكورس</h2>
        <Link className="btn outline" to={`/course/${details.id}`}>معاينة صفحة الكورس</Link>
        <Notice message={error} />
        {editable && <Reorder
            items={details.sections}
            path={`/curriculum/courses/${details.id}/sections`}
            refresh={refresh}
            label="ترتيب الأقسام" />}
        {details.sections.map(s => <SectionEditor key={s.id} s={s} id={details.id} editable={editable} run={run} refresh={refresh} />)}
        {editable && <form
            className="inline-form"
            onSubmit={async (e) => {
                // Prevent the browser default action for this event.
                e.preventDefault();
                // Check the condition before continuing.
                if (await run(`/instructor/courses/${details.id}/sections`, 'POST', { title, sortOrder: order })) {
                    T('');
                    O(order + 1);
                }
            }}>
            <label>عنوان القسم الجديد<input required value={title} onChange={e => T(e.target.value)} /></label>
            <label>الترتيب<input type="number" min="0" value={order} onChange={e => O(+e.target.value)} /></label>
            <button className="btn primary">إضافة قسم</button>
        </form>}
    </div>;
}
// Define section editor and handle its main operations.
export function SectionEditor({ s, id, editable, run, refresh }) {
    // Keep title, t in React state.
    const [title, T] = useState(s.title), [order, O] = useState(s.sortOrder), [l, L] = useState({ title: '', videoUrl: '', durationSeconds: 0, sortOrder: 1 });
    // Render the interface for this component.
    return <div className="section"><h3>
        {s.title}
    </h3>{editable && <Reorder
        items={s.lessons}
        path={`/curriculum/sections/${s.id}/lessons`}
        refresh={refresh}
        label="ترتيب الدروس" />}{editable && <form
            className="inline-form"
            onSubmit={e => {
                e.preventDefault();
                run(`/instructor/courses/${id}/sections/${s.id}`, 'PUT', { title, sortOrder: order });
            }}>
            <label>عنوان القسم<input required value={title} onChange={e => T(e.target.value)} /></label>
            <label>الترتيب<input type="number" min="0" value={order} onChange={e => O(+e.target.value)} /></label>
            <button className="btn secondary">حفظ</button>
            <Action
                kind="danger"
                onClick={() => window.confirm('حذف القسم والدروس؟') ? run(`/instructor/sections/${s.id}`, 'DELETE') : Promise.resolve()}>حذف القسم</Action>
        </form>}{editable && <BulkUpload section={s} refresh={refresh} />} {s.lessons.map(x => <LessonEditor key={x.id} s={s} x={x} editable={editable} run={run} />)}{editable && <form
            className="subform"
            onSubmit={async (e) => {
                // Prevent the browser default action for this event.
                e.preventDefault();
                // Check the condition before continuing.
                if (await run(`/instructor/sections/${s.id}/lessons`, 'POST', l))
                    L({ title: '', videoUrl: '', durationSeconds: 0, sortOrder: l.sortOrder + 1 });
            }}>
            <h4>إضافة درس</h4>
            <LessonFields data={l} change={L} />
            <button className="btn primary">إضافة درس</button>
        </form>}</div>;
}
// Define lesson fields and handle its main operations.
export function LessonFields({ data, change }) {
    return <div className="form-grid">
        <label>عنوان الدرس<input required value={data.title} onChange={e => change({ ...data, title: e.target.value })} /></label>
        <label>رابط الفيديو HTTPS (أو ارفعه بعد الحفظ)<input
            type="url"
            value={data.videoUrl || ''}
            onChange={e => change({ ...data, videoUrl: e.target.value })} /></label>
        <label>المدة بالثواني<input
            type="number"
            min="0"
            value={data.durationSeconds}
            onChange={e => change({ ...data, durationSeconds: +e.target.value })} /></label>
        <label>الترتيب<input
            type="number"
            min="0"
            value={data.sortOrder}
            onChange={e => change({ ...data, sortOrder: +e.target.value })} /></label>
    </div>;
}
// Define lesson editor and handle its main operations.
export function LessonEditor({ s, x, editable, run }) {
    // Keep data, s in React state.
    const [data, S] = useState({ title: x.title, videoUrl: x.videoUrl || '', durationSeconds: x.durationSeconds, sortOrder: x.sortOrder }), [file, F] = useState(null);
    // Render the interface for this component.
    return <details className="lesson-edit">
        <summary>▷ {x.title} {x.hasUpload ? '(uploaded)' : ''}</summary>
        {editable && <>
            <form onSubmit={e => {
                e.preventDefault();
                run(`/instructor/sections/${s.id}/lessons/${x.id}`, 'PUT', data);
            }}>
                <LessonFields data={data} change={S} />
                <button className="btn secondary">حفظ الدرس</button>
            </form>
            <form
                className="inline-form"
                onSubmit={async (e) => {
                    // Prevent the browser default action for this event.
                    e.preventDefault();
                    // Check the condition before continuing.
                    if (!file)
                        return;
                    // Prepare f.
                    let f = new FormData();
                    f.append('file', file);
                    await run(`/media/${x.id}`, 'POST', f);
                }}>
                <label>فيديو MP4/WebM خاص (حتى 100 MB)<input type="file" accept="video/mp4,video/webm" onChange={e => F(e.target.files[0])} required /></label>
                <button className="btn secondary">رفع الفيديو</button>
                <Action
                    kind="danger"
                    onClick={() => window.confirm('حذف هذا الدرس؟') ? run(`/instructor/lessons/${x.id}`, 'DELETE') : Promise.resolve()}>حذف</Action>
            </form>
        </>}
    </details>;
}
// Define instructor dashboard and handle its main operations.
export function InstructorDashboard() {
    const c = useLoad('/instructor/courses'), s = useLoad('/instructor/students'), p = useLoad('/instructor/revenue');
    const { user } = useAuth();
    return <>
        <Heading title={`أهلاً بك يا ${user?.fullName || ''}`} subtitle="ملخص أداء كورساتك">
            <Link className="btn primary" to="/instructor/new">إضافة كورس جديد</Link>
        </Heading>
        <div className="stats four">
            {[['إجمالي المبيعات', p.data ? money(p.data.reduce((n, x) => n + x.amountCents / 100, 0)) : '—'], ['الاشتراكات', s.data?.length ?? '—'], ['الكورسات المنشورة', c.data?.filter(x => x.status === 'Published').length ?? '—'], ['متوسط التقييم', c.data?.length ? (c.data.reduce((n, x) => n + x.rating, 0) / c.data.length).toFixed(1) : '—']].map(([k, v]) => <div className="stat" key={k}>
                <span className="feature-icon">◇</span>
                <strong>
                    {v}
                </strong>
                <small>
                    {k}
                </small>
            </div>)}
        </div>
        <div className="split">
            <section className="panel">
                <h2>المبيعات المسجلة</h2>
                <RevenueBars rows={p.data || []} />
                <Notice message={p.error} />
            </section>
            <section className="panel">
                <h2>آخر المشتركين</h2>
                <Load state={s}>
                    {rows => rows.length ? rows.slice(-5).reverse().map(x => <p key={x.id}>{x.student} <small>
                        {x.course}
                    </small></p>) : <p>لا توجد اشتراكات بعد.</p>}
                </Load>
            </section>
        </div>
        <section className="panel">
            <h2>كورساتي</h2>
            <Load state={c}>
                {rows => <table>
                    <thead>
                        <tr>
                            <th>الكورس</th>
                            <th>الحالة</th>
                            <th>السعر</th>
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map(x => <tr key={x.id}>
                            <td>
                                <Link to={`/instructor/edit/${x.id}`}>
                                    {x.title}
                                </Link>
                            </td>
                            <td>
                                {ar(x.status)}
                            </td>
                            <td>
                                {money(x.price)}
                            </td>
                        </tr>)}
                    </tbody>
                </table>}
            </Load>
        </section>
    </>;
}
// Define revenue bars and handle its main operations.
export function RevenueBars({ rows }) {
    // Prepare months.
    const months = Array.from({ length: 6 }, (_, i) => {
        const d = new Date();
        d.setMonth(d.getMonth() - 5 + i, 1);
        return { label: d.toLocaleString('ar-EG', { month: 'short' }), key: `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`, value: 0 };
    });
    rows.forEach(x => {
        // Prepare m.
        const m = months.find(m => String(x.createdAt).slice(0, 7) === m.key);
        // Check the condition before continuing.
        if (m)
            m.value += x.amountCents / 100;
    });
    // Prepare max.
    const max = Math.max(1, ...months.map(m => m.value));
    // Render the interface for this component.
    return <div className="chart-bars">
        {months.map(m => <div key={m.key}>
            <span title={money(m.value)} style={{ height: `${m.value / max * 100}%` }} />
            <small>
                {m.label}
            </small>
        </div>)}
    </div>;
}
// Define instructor students and handle its main operations.
export function InstructorStudents() {
    const s = useLoad('/instructor/students'), [search, S] = useState('');
    return <>
        <Heading title="الطلاب" subtitle="تابع تقدم الطلاب في كورساتك" />
        <input placeholder="ابحث باسم الطالب" value={search} onChange={e => S(e.target.value)} />
        <div className="panel table-wrap">
            <Load state={s}>
                {rows => <table>
                    <thead>
                        <tr>
                            <th>الطالب</th>
                            <th>الكورس</th>
                            <th>تاريخ الاشتراك</th>
                            <th>التقدم</th>
                        </tr>
                    </thead>
                    <tbody>
                        {rows.filter(x => x.student.toLowerCase().includes(search.toLowerCase())).map(x => <tr key={x.id}>
                            <td>
                                {x.student}
                            </td>
                            <td>
                                {x.course}
                            </td>
                            <td>
                                {new Date(x.enrolledAt).toLocaleDateString('ar-EG')}
                            </td>
                            <td>
                                <Progress value={x.progress} />
                            </td>
                        </tr>)}
                    </tbody>
                </table>}
            </Load>
        </div>
    </>;
}
// Define revenue and handle its main operations.
export function Revenue() {
    const s = useLoad('/instructor/revenue');
    return <>
        <Heading title="الأرباح" subtitle="تابع المبيعات المسجلة لكورساتك" />
        <Load state={s}>
            {rows => <>
                <div className="stat">
                    <span>إجمالي المبيعات المسجلة</span>
                    <strong>
                        {money(rows.reduce((n, x) => n + x.amountCents / 100, 0))}
                    </strong>
                </div>
                <div className="panel">
                    <h2>المبيعات الشهرية</h2>
                    <RevenueBars rows={rows} />
                </div>
                <div className="panel">
                    <h2>آخر العمليات</h2>
                    <table>
                        <thead>
                            <tr>
                                <th>الكورس</th>
                                <th>المبلغ</th>
                                <th>التاريخ</th>
                            </tr>
                        </thead>
                        <tbody>
                            {rows.map(x => <tr key={x.id}>
                                <td>
                                    {x.course}
                                </td>
                                <td>
                                    {money(x.amountCents / 100)}
                                </td>
                                <td>
                                    {new Date(x.createdAt).toLocaleDateString('ar-EG')}
                                </td>
                            </tr>)}
                        </tbody>
                    </table>
                </div>
            </>}
        </Load>
    </>;
}
