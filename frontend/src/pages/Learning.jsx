// Student classroom, quizzes, payments and certificates.
import { useLoad, Load, Notice, Progress, Action, Brand, useStored, Heading } from "../common.jsx";
import React, { useState, useEffect } from "react";
import { Link, useNavigate, useParams, useLocation } from "react-router-dom";
import { api } from "../api.js";
import { LessonNotes, CourseDiscussion, Bookmarks } from "../features/Study.jsx";
import { PurchaseHistory } from "../features/PurchaseHistory.jsx";
import { VideoPlayer } from "../features/VideoPlayer.jsx";
// Define my learning and handle its main operations.
export function MyLearning() {
    const s = useLoad('/student/courses'), [filter, F] = useState('all');
    return <>
        <Heading title="كورساتي" subtitle="واصل تعلمك من حيث توقفت" />
        <Load state={s}>
            {rows => <>
                <div className="stats">
                    <div className="stat">
                        <span>الكورسات المسجلة</span>
                        <strong>
                            {rows.length}
                        </strong>
                    </div>
                    <div className="stat">
                        <span>الكورسات المكتملة</span>
                        <strong>
                            {rows.filter(c => c.progress === 100).length}
                        </strong>
                    </div>
                    <div className="stat">
                        <span>قيد التعلم</span>
                        <strong>
                            {rows.filter(c => c.progress < 100).length}
                        </strong>
                    </div>
                </div>
                {rows.length > 0 && <div className="continue-banner">
                    <div>
                        <small>تابع من حيث توقفت</small>
                        <h2>
                            {rows.find(c => c.progress < 100)?.title || rows[0].title}
                        </h2>
                        <Progress value={(rows.find(c => c.progress < 100) || rows[0]).progress} />
                    </div>
                    <Link className="btn white" to={`/learn/${(rows.find(c => c.progress < 100) || rows[0]).courseId}`}>متابعة الدرس</Link>
                </div>}
                <div className="actions tabs">
                    {[['all', 'الكل'], ['active', 'قيد التعلم'], ['done', 'المكتملة']].map(([v, t]) => <button key={v} className={`btn ${filter === v ? 'primary' : 'secondary'}`} onClick={() => F(v)}>
                        {t}
                    </button>)}
                    <Link to="/favorites">المفضلة</Link>
                </div>
                <div className="cards">
                    {rows.filter(c => filter === 'all' || (filter === 'done' ? c.progress === 100 : c.progress < 100)).map(c => <div className="course-card" key={c.courseId}>
                        <div className={`thumb theme${c.courseId % 6}`}>
                            {c.thumbnailUrl && <img src={c.thumbnailUrl} alt="" />}
                        </div>
                        <div className="card-body">
                            <h3>
                                {c.title}
                            </h3>
                            <p>
                                {c.instructor}
                            </p>
                            <Progress value={c.progress} />
                            <Link className="btn secondary wide" to={`/learn/${c.courseId}`}>متابعة التعلم</Link>
                        </div>
                    </div>)}
                </div>
                {!rows.length && <div className="empty">
                    <h2>لم تشترك في كورسات بعد</h2>
                    <Link className="btn primary" to="/courses">تصفح الكورسات</Link>
                </div>}
            </>}
        </Load>
        <Bookmarks />
    </>;
}
// Define learn and handle its main operations.
export function Learn() {
    // Keep { id } in React state.
    const { id } = useParams(), s = useLoad(`/student/courses/${id}/learn`), [selected, S] = useState(null), [error, E] = useState(''), nav = useNavigate();
    // Prepare loc.
    const loc = useLocation();
    // Run this effect after rendering when its dependencies change.
    useEffect(() => S(Number(new URLSearchParams(loc.search).get('lesson')) || null), [id, loc.search]);
    // Render the interface for this component.
    return <Load state={s}>
        {c => {
            // Prepare all.
            const all = c.sections.flatMap(s => s.lessons), l = all.find(x => x.id === selected) || all.find(x => !x.completed) || all[0];
            // Render the interface for this component.
            return <>
                <Heading kicker="غرفة التعلم" title={c.title}>
                    <Link to="/learning">← كورساتي</Link>
                </Heading>
                <Progress value={c.progress} />
                <div className="learn-grid">
                    <section className="panel video-panel">
                        {l ? <>
                            <VideoPlayer
                                key={l.id}
                                src={l.videoUrl}
                                type={l.videoType}
                                onEnded={async () => {
                                    // Check the condition before continuing.
                                    if (!l.completed)
                                        try {
                                            // Send the request to the backend.
                                            await api(`/student/lessons/${l.id}/complete`, 'POST');
                                            s.reload();
                                        }
                                        catch (e) {
                                            E(e.message);
                                        }
                                }} />
                            <h2>
                                {l.title}
                            </h2>
                            <Action
                                disabled={l.completed}
                                onClick={async () => {
                                    // Handle errors from the operations in this block.
                                    try {
                                        // Send the request to the backend.
                                        await api(`/student/lessons/${l.id}/complete`, 'POST');
                                        s.reload();
                                    }
                                    catch (e) {
                                        E(e.message);
                                    }
                                }}>
                                {l.completed ? '✓ مكتمل' : 'تحديد كمكتمل'}
                            </Action>
                            {all.indexOf(l) < all.length - 1 && <button className="btn secondary" onClick={() => S(all[all.indexOf(l) + 1].id)}>الدرس التالي</button>}
                            <LessonNotes key={l.id} lessonId={l.id} />
                        </> : <p>لا توجد دروس بعد.</p>}
                        <Notice message={error} />
                    </section>
                    <aside className="panel">
                        <h3>محتوى الكورس</h3>
                        {c.sections.map(section => <div key={section.id}>
                            <p className="category">
                                {section.title}
                            </p>
                            {section.lessons.map(x => <button
                                key={x.id}
                                className={`lesson-select ${l?.id === x.id ? 'selected' : ''}`}
                                onClick={() => S(x.id)}>{x.completed ? '✓' : '▷'} {x.title}</button>)}
                        </div>)}
                        {c.hasQuiz && <Link className="btn secondary wide" to={`/quiz/${id}`}>
                            {c.passed ? 'إعادة الاختبار' : 'حل الاختبار'}
                        </Link>}
                        {c.certificateCode ? <Link className="btn primary wide" to={`/certificate/${c.certificateCode}`}>عرض الشهادة</Link> : <Action
                            disabled={c.progress !== 100 || (c.hasQuiz && !c.passed)}
                            onClick={async () => {
                                // Handle errors from the operations in this block.
                                try {
                                    // Load data from the backend API.
                                    const x = await api(`/student/courses/${id}/certificate`, 'POST');
                                    nav(`/certificate/${x.code}`);
                                }
                                catch (e) {
                                    E(e.message);
                                }
                            }}>إصدار الشهادة</Action>}
                        <small className="muted">أكمل الدروس واجتز الاختبار المطلوب.</small>
                    </aside>
                </div>
                <CourseDiscussion courseId={id} />
            </>;
        }}
    </Load>;
}
// Define quiz and handle its main operations.
export function Quiz() {
    // Keep { id } in React state.
    const { id } = useParams(), s = useLoad(`/student/courses/${id}/quiz`), [answers, A] = useState({}), [result, R] = useState(null), [error, E] = useState('');
    // Render the interface for this component.
    return <>
        <Heading kicker="KNOWLEDGE CHECK" title="اختبار الكورس">
            <Link to={`/learn/${id}`}>← العودة للكورس</Link>
        </Heading>
        <Load state={s}>
            {q => <form
                className="panel"
                onSubmit={async (e) => {
                    // Prevent the browser default action for this event.
                    e.preventDefault();
                    // Handle errors from the operations in this block.
                    try {
                        R(await api(`/student/courses/${id}/quiz`, 'POST', { answers }));
                        E('');
                    }
                    catch (e) {
                        E(e.message);
                    }
                }}>
                <p>Passing score: {q.passPercent}%</p>
                {q.questions.map((x, i) => <fieldset key={x.id}>
                    <legend>{i + 1}. {x.text}</legend>
                    {x.kind === 'Text' ? <input
                        required
                        maxLength={300}
                        value={answers[x.id] || ''}
                        onChange={e => A({ ...answers, [x.id]: e.target.value })} /> : x.options.map((opt, j) => <label className="radio" key={j}>
                            <input
                                required
                                type="radio"
                                name={`q${x.id}`}
                                checked={answers[x.id] === j}
                                onChange={() => A({ ...answers, [x.id]: j })} />
                            {opt}
                        </label>)}
                </fieldset>)}
                <Notice message={error} />
                {result && <div className="result">{result.passed ? '✓ ناجح' : 'حاول مرة أخرى'} — {result.score}%{result.feedback?.map((x, i) => <p key={x.id}>{i + 1}. {x.correct ? '✓' : '✗'} {x.explanation}</p>)}</div>}
                <button className="btn primary">إرسال الإجابات</button>
            </form>}
        </Load>
    </>;
}
// Define certificate and handle its main operations.
export function Certificate() {
    // Keep { code } in React state.
    const { code } = useParams(), s = useLoad(`/certificates/${code}`), [copied, C] = useState(false);
    // Render the interface for this component.
    return <Load state={s}>
        {c => <>
            <div className="certificate">
                <Brand />
                <span className="eyebrow">شهادة إتمام</span>
                <h1>
                    {c.student}
                </h1>
                <p>أتم بنجاح</p>
                <h2>
                    {c.course}
                </h2>
                <p>تاريخ الإصدار {new Date(c.issuedAt).toLocaleDateString()}</p>
                <small>كود التحقق: {c.verificationCode}</small>
            </div>
            <div className="actions center">
                <a className="btn primary" href={`/api/certificates/${encodeURIComponent(code)}/pdf`} download>تحميل PDF</a>
                <button className="btn secondary" onClick={() => window.print()}>طباعة</button>
                <a
                    className="btn outline"
                    href={`https://www.linkedin.com/sharing/share-offsite/?url=${encodeURIComponent(window.location.href)}`}
                    target="_blank"
                    rel="noopener noreferrer">مشاركة على LinkedIn</a>
                <button
                    className="btn outline"
                    onClick={async () => {
                        // Handle errors from the operations in this block.
                        try {
                            await navigator.clipboard.writeText(window.location.href);
                            C(true);
                        }
                        catch {
                            C(false);
                        }
                    }}>
                    {copied ? 'تم نسخ الرابط' : 'نسخ رابط الشهادة'}
                </button>
                <Link className="btn secondary" to="/verify">تحقق من شهادة أخرى</Link>
            </div>
        </>}
    </Load>;
}
// Define verify and handle its main operations.
export function Verify() {
    const [code, C] = useState(''), nav = useNavigate();
    return <div className="panel narrow">
        <Heading
            kicker="TRUSTED CREDENTIALS"
            title="التحقق من الشهادة"
            subtitle="Enter a certificate's verification code." />
        <form onSubmit={e => {
            e.preventDefault();
            nav(`/certificate/${encodeURIComponent(code.trim())}`);
        }}>
            <label>كود التحقق<input value={code} onChange={e => C(e.target.value)} required pattern="[a-fA-F0-9]{32}" /></label>
            <button className="btn primary wide">التحقق من الشهادة</button>
        </form>
    </div>;
}
// Define payments and handle its main operations.
export function Payments() {
    const [, T] = useStored('eduhub-cart');
    useEffect(() => {
        api('/payments/history').then(rows => rows.filter(x => x.status === 'Paid').forEach(x => T(x.courseId, false))).catch(() => { });
    }, []);
    return <PurchaseHistory />;
}
