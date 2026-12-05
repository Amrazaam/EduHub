import React, {useState} from 'react';
import {Link, useNavigate} from 'react-router-dom';
import {api} from '../api';

// Prices and discounts shown here are returned by the server.
export function CheckoutBox({items, user, clear}) {
  const [coupon, setCoupon] = useState('');
  const [quote, setQuote] = useState(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const nav = useNavigate();
  const ids = items.map(x => x.id);
  const payload = () => ({courseIds: ids, coupon: coupon.trim() || null});
  const formatted = amount => `${(amount / 100).toLocaleString('ar-EG')} ج.م`;
  const current = quote?.key === JSON.stringify(payload()) ? quote.lines : null;
  async function run(pay) {
    setBusy(true); setError('');
    try {
      const data = await api(pay ? '/payments/checkout' : '/payments/quote', 'POST', payload());
      if (!pay) setQuote({key: JSON.stringify(payload()), lines: data});
      else if (data.free) { clear(); nav('/learning'); }
      else window.location.assign(data.url);
    } catch (e) { setError(e.message); } finally { setBusy(false); }
  }
  return <aside className="panel"><h2>ملخص الطلب</h2><p>{items.length} كورس</p>
    <h3>{formatted(current ? current.reduce((n,x)=>n+x.amountCents,0) : items.reduce((n,x)=>n+Math.round(x.price*100),0))}</h3>
    {current && <p className="muted">الخصم: {formatted(current.reduce((n,x)=>n+x.originalCents-x.amountCents,0))}</p>}
    {!user?.authenticated ? <Link className="btn primary wide" to="/login" state={{from:'/cart'}}>سجل الدخول لإتمام الطلب</Link> : user.roles.includes('Student') && items.length > 0 ? <>
      <label>كود الخصم<input value={coupon} maxLength={40} onChange={e=>setCoupon(e.target.value)} /></label>
      <button type="button" className="btn secondary wide" disabled={busy} onClick={()=>run(false)}>حساب السعر</button>
      <button type="button" className="btn primary wide" disabled={busy} onClick={()=>run(true)}>إتمام الطلب</button>
    </> : null}
    {error && <p className="alert" role="alert">{error}</p>}
    <Link to="/courses">تصفح المزيد من الكورسات</Link>
  </aside>;
}
