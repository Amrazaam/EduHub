import React, {useEffect, useState} from 'react';
import {api} from '../api';
import {Link} from 'react-router-dom';

export function LessonNotes({lessonId}) {
  const [note, setNote] = useState(null), [message, setMessage] = useState(''), [busy, setBusy] = useState(false);
  useEffect(()=>{let active=true;setNote(null);setMessage('');api(`/study/notes/${lessonId}`).then(x=>active&&setNote(x)).catch(e=>active&&setMessage(e.message));return()=>{active=false}},[lessonId]);
  async function save(e){e.preventDefault();setBusy(true);try{await api(`/study/notes/${lessonId}`,'PUT',note);setMessage('تم حفظ الملاحظات.')}catch(e){setMessage(e.message)}finally{setBusy(false)}}
  return <section className="panel"><h3>ملاحظاتي</h3>{note&&<form onSubmit={save}><textarea maxLength={4000} value={note.text} onChange={e=>setNote({...note,text:e.target.value})} placeholder="اكتب ملاحظاتك أثناء الدرس"/><label className="radio"><input type="checkbox" checked={note.bookmarked} onChange={e=>setNote({...note,bookmarked:e.target.checked})}/> حفظ الدرس للرجوع إليه</label><button className="btn secondary" disabled={busy}>حفظ</button></form>}{message&&<p role="status">{message}</p>}</section>;
}

export function CourseDiscussion({courseId,instructor=false}) {
  const [posts, setPosts]=useState([]),[text,T]=useState(''),[parent,P]=useState(null),[error,E]=useState(''),[busy,B]=useState(false);
  const path=`/study/courses/${courseId}/posts`;
  const load=()=>api(path).then(setPosts).catch(e=>E(e.message));
  useEffect(()=>{setPosts([]);T('');P(null);E('');load()},[courseId]);
  async function send(e){e.preventDefault();B(true);E('');try{await api(path,'POST',{kind:instructor?(parent?'Answer':'Announcement'):'Question',parentId:parent,text});T('');P(null);await load()}catch(e){E(e.message)}finally{B(false)}}
  return <section className="panel"><h2>الأسئلة والإعلانات</h2>{posts.filter(x=>x.kind!=='Answer').map(x=><article className="review" key={x.id}><strong>{x.author} · {x.kind==='Announcement'?'إعلان':'سؤال'}</strong><p>{x.text}</p>{posts.filter(y=>y.parentId===x.id).map(y=><p key={y.id}><b>{y.author}: </b>{y.text}</p>)}{instructor&&x.kind==='Question'&&<button type="button" className="btn secondary" onClick={()=>P(x.id)}>رد</button>}</article>)}
  <form onSubmit={send}><label>{instructor?(parent?'الرد على السؤال':'إعلان جديد'):'اسأل المعلم'}<textarea required maxLength={2000} value={text} onChange={e=>T(e.target.value)}/></label>{parent&&<button type="button" className="btn ghost" onClick={()=>P(null)}>إلغاء الرد</button>}<button className="btn primary" disabled={busy}>إرسال</button></form>{error&&<p className="alert">{error}</p>}</section>;
}

export function Notifications() {
  const [items,S]=useState([]),[error,E]=useState('');const load=()=>api('/study/notifications').then(S).catch(e=>E(e.message));
  useEffect(()=>{load()},[]);
  return <div className="panel"><h2>الإشعارات ({items.filter(x=>!x.read).length})</h2><button className="btn secondary" onClick={async()=>{try{await api('/study/notifications/read','POST');await load()}catch(e){E(e.message)}}}>تحديد الكل كمقروء</button>{items.map(x=><p key={x.id}>{x.read?'':'● '}{x.text} <small>{new Date(x.createdAt).toLocaleString('ar-EG')}</small></p>)}{!items.length&&<p>لا توجد إشعارات.</p>}{error&&<p className="alert">{error}</p>}</div>;
}

export function Bookmarks(){const [items,S]=useState([]),[error,E]=useState('');useEffect(()=>{api('/study/bookmarks').then(S).catch(e=>E(e.message))},[]);return <section className="panel"><h2>الدروس المحفوظة</h2>{items.map(x=><p key={x.id}><Link to={`/learn/${x.courseId}?lesson=${x.id}`}>{x.title} — {x.course}</Link></p>)}{!items.length&&<p>لا توجد دروس محفوظة.</p>}{error&&<p className="alert">{error}</p>}</section>}
