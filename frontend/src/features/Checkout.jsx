// Show the cart total, apply coupons and start checkout.
import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { api } from '../api';
// Prices and discounts shown here are returned by the server.
export function CheckoutBox({ items, user, clear }) {
    // Keep coupon, set coupon in React state.
    const [coupon, setCoupon] = useState('');
    // Keep quote, set quote in React state.
    const [quote, setQuote] = useState(null);
    // Keep error, set error in React state.
    const [error, setError] = useState('');
    // Keep busy, set busy in React state.
    const [busy, setBusy] = useState(false);
    // Get the navigation helper for changing pages.
    const nav = useNavigate();
    // Prepare ids.
    const ids = items.map(x => x.id);
    // Prepare payload.
    const payload = () => ({ courseIds: ids, coupon: coupon.trim() || null });
    // Prepare formatted.
    const formatted = amount => `${(amount / 100).toLocaleString('ar-EG')} ج.م`;
    // Prepare current.
    const current = quote?.key === JSON.stringify(payload()) ? quote.lines : null;
    // Define run and handle its main operations.
    async function run(pay) {
        // Update the component state.
        setBusy(true);
        // Update the component state.
        setError('');
        // Handle errors from the operations in this block.
        try {
            // Load data from the backend API.
            const data = await api(pay ? '/payments/checkout' : '/payments/quote', 'POST', payload());
            // Check the condition before continuing.
            if (!pay)
                setQuote({ key: JSON.stringify(payload()), lines: data });
            else if (data.free) {
                clear();
                nav('/learning');
            }
            else
                window.location.assign(data.url);
        }
        catch (e) {
            // Update the component state.
            setError(e.message);
        }
        finally {
            // Update the component state.
            setBusy(false);
        }
    }
    // Render the interface for this component.
    return <aside className="panel">
        <h2>ملخص الطلب</h2>
        <p>{items.length} كورس</p>
        <h3>
            {formatted(current ? current.reduce((n, x) => n + x.amountCents, 0) : items.reduce((n, x) => n + Math.round(x.price * 100), 0))}
        </h3>
        {current && <p className="muted">الخصم: {formatted(current.reduce((n, x) => n + x.originalCents - x.amountCents, 0))}</p>}
        {!user?.authenticated ? <Link className="btn primary wide" to="/login" state={{ from: '/cart' }}>سجل الدخول لإتمام الطلب</Link> : user.roles.includes('Student') && items.length > 0 ? <>
            <label>كود الخصم<input value={coupon} maxLength={40} onChange={e => setCoupon(e.target.value)} /></label>
            <button type="button" className="btn secondary wide" disabled={busy} onClick={() => run(false)}>حساب السعر</button>
            <button type="button" className="btn primary wide" disabled={busy} onClick={() => run(true)}>إتمام الطلب</button>
        </> : null}
        {error && <p className="alert" role="alert">
            {error}
        </p>}
        <Link to="/courses">تصفح المزيد من الكورسات</Link>
    </aside>;
}
