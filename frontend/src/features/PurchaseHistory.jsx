// Show previous payments and provide receipt and cancellation actions.
import React, { useEffect, useState } from 'react';
import { api } from '../api';
import { Link, useLocation } from 'react-router-dom';
// Prepare money.
const money = x => `${(x / 100).toLocaleString('ar-EG')} ج.م`;
// Define purchase history and handle its main operations.
export function PurchaseHistory() {
    // Keep rows, s in React state.
    const [rows, S] = useState([]), [error, E] = useState(''), [receipt, R] = useState(null), [busy, B] = useState(false);
    // Prepare location.
    const location = useLocation();
    // Prepare pending.
    const pending = location.search.includes('payment=success');
    // Prepare load.
    const load = () => api('/payments/history').then(S).catch(e => E(e.message));
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        load()
    }, []);
    // Define cancel and handle its main operations.
    async function cancel(id) {
        if (!window.confirm('إلغاء عملية الدفع المعلقة؟'))
            return;
        B(true);
        try {
            // Send the request to the backend.
            await api(`/payments/history/${id}/cancel`, 'POST');
            await load()
        }
        catch (e) {
            E(e.message)
        }
        finally {
            B(false)
        }
    }
    // Define show and handle its main operations.
    async function show(id) {
        try {
            R(await api(`/payments/history/${id}/receipt`))
        }
        catch (e) {
            E(e.message)
        }
    }
    // Render the interface for this component.
    return <section className="panel table-wrap"><h2>سجل المشتريات</h2>{pending && <p className="result">تمت العودة من Stripe. الاشتراك يفتح بعد تأكيد الدفع من الخادم.</p>}<button className="btn secondary" onClick={load}>تحديث الحالة</button> <Link to="/learning">كورساتي</Link>
        {error && <p className="alert">
            {error}
        </p>}<table>
            <thead>
                <tr>
                    <th>الكورس</th>
                    <th>المبلغ</th>
                    <th>الحالة</th>
                    <th>التاريخ</th>
                    <th>الإجراء</th>
                </tr>
            </thead>
            <tbody>
                {rows.map(x => <tr key={x.id}>
                    <td>
                        {x.title}
                    </td>
                    <td>
                        {money(x.amountCents)}
                    </td>
                    <td>
                        {({ Paid: 'مدفوع', Pending: 'قيد الانتظار', Expired: 'ملغى' })[x.status] || x.status}
                    </td>
                    <td>
                        {new Date(x.createdAt).toLocaleDateString('ar-EG')}
                    </td>
                    <td>
                        {x.status === 'Pending' && <button className="btn secondary" disabled={busy} onClick={() => cancel(x.id)}>إلغاء</button>}
                        {x.status === 'Paid' && <button className="btn secondary" onClick={() => show(x.id)}>الإيصال</button>}
                    </td>
                </tr>)}
            </tbody>
        </table>{!rows.length && <p>لا توجد مشتريات.</p>}
        {receipt && <div className="receipt panel">
            <h2>EduHub — إيصال دفع تجريبي #{receipt.reference}</h2>
            {receipt.items.map(x => <p key={x.id}>{x.title} — {money(x.amountCents)}</p>)}
            <strong>الإجمالي: {money(receipt.total)}</strong>
            <div className="actions no-print">
                <button
                    className="btn primary"
                    onClick={() => {
                        document.body.classList.add('printing-receipt');
                        window.print();
                        document.body.classList.remove('printing-receipt')
                    }}>طباعة الإيصال</button>
                <button className="btn ghost" onClick={() => R(null)}>إغلاق</button>
            </div>
        </div>}</section>;
}
