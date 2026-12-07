// Edit questions, correct answers and quiz settings.
import React, { useEffect, useState } from 'react';
import { api } from '../api';
// Prepare blank.
const blank = () => ({ kind: 'Choice', text: '', optionA: '', optionB: '', optionC: '', optionD: '', correctOption: 0, correctText: '', explanation: '' });
// Define quiz editor and handle its main operations.
export function QuizEditor({ id, editable }) {
    // Keep form, s in React state.
    const [form, S] = useState({ passPercent: 60, questions: [] }), [msg, M] = useState(''), [busy, B] = useState(false);
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        api(`/instructor/courses/${id}/quiz`).then(S).catch(e => M(e.message))
    }, [id]);
    // Prepare update.
    const update = (i, fields) => S(f => ({ ...f, questions: f.questions.map((x, j) => i === j ? { ...x, ...fields } : x) }));
    // Define save and handle its main operations.
    async function save(e) {
        e.preventDefault();
        B(true);
        try {
            // Send the request to the backend.
            await api(`/instructor/courses/${id}/quiz`, 'PUT', form);
            M('تم حفظ الاختبار.')
        }
        catch (e) {
            M(e.message)
        }
        finally {
            B(false)
        }
    }
    // Render the interface for this component.
    return <section className="panel">
        <h2>إنشاء الاختبار</h2>
        <form onSubmit={save}>
            <fieldset disabled={!editable || busy}>
                <label>نسبة النجاح<input
                    type="number"
                    min="1"
                    max="100"
                    required
                    value={form.passPercent}
                    onChange={e => S({ ...form, passPercent: +e.target.value })} /></label>
                {form.questions.map((q, i) => <div key={i} className="section">
                    <h3>السؤال {i + 1}</h3>
                    <label>النوع<select
                        value={q.kind || 'Choice'}
                        onChange={e => update(i, { kind: e.target.value, correctOption: 0 })}>
                        <option value="Choice">اختيار من متعدد</option>
                        <option value="Boolean">صح أو خطأ</option>
                        <option value="Text">أكمل الفراغ</option>
                    </select></label>
                    <label>السؤال<input required maxLength={500} value={q.text} onChange={e => update(i, { text: e.target.value })} /></label>
                    {(q.kind || 'Choice') === 'Choice' && ['optionA', 'optionB', 'optionC', 'optionD'].map((k, j) => <label key={k}>الاختيار {j + 1}<input required maxLength={300} value={q[k]} onChange={e => update(i, { [k]: e.target.value })} /></label>)}
                    {q.kind === 'Text' ? <label>الإجابة الصحيحة<input
                        required
                        maxLength={300}
                        value={q.correctText || ''}
                        onChange={e => update(i, { correctText: e.target.value })} /></label> : <label>الإجابة الصحيحة<select value={q.correctOption} onChange={e => update(i, { correctOption: +e.target.value })}>
                            {(q.kind === 'Boolean' ? ['صح', 'خطأ'] : ['A', 'B', 'C', 'D']).map((v, j) => <option key={j} value={j}>
                                {v}
                            </option>)}
                        </select></label>}
                    <label>شرح الإجابة (اختياري)<textarea
                        maxLength={1000}
                        value={q.explanation || ''}
                        onChange={e => update(i, { explanation: e.target.value })} /></label>
                    <button
                        type="button"
                        className="btn danger"
                        onClick={() => S({ ...form, questions: form.questions.filter((_, j) => i !== j) })}>حذف</button>
                </div>)}
                <button
                    type="button"
                    className="btn secondary"
                    disabled={form.questions.length >= 50}
                    onClick={() => S({ ...form, questions: [...form.questions, blank()] })}>إضافة سؤال</button>
                <button className="btn primary" disabled={!form.questions.length}>حفظ الاختبار</button>
            </fieldset>
        </form>
        {msg && <p role="status">
            {msg}
        </p>}
    </section>;
}
