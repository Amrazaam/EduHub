import React, {useState} from 'react';
import {api} from '../api';

// Upload one file at a time; failures stay visible and retry uses the same lesson ID.
export function BulkUpload({section, refresh}) {
  const [rows, setRows] = useState([]);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  function select(files) {
    setNotice('');
    const chosen = Array.from(files);
    if (chosen.length > 10 || chosen.some(x => x.size === 0 || x.size > 100000000 || !/\.(mp4|webm)$/i.test(x.name))) {
      setRows([]); setNotice('اختر حتى 10 فيديوهات MP4/WebM، كل ملف حتى 100 MB.'); return;
    }
    setRows(chosen.map(file => ({file, title:file.name.replace(/\.[^.]+$/, '').slice(0,150), id:null, status:'جاهز'})));
  }
  async function upload() {
    setBusy(true); setNotice('');
    let order = Math.max(0, ...section.lessons.map(x => x.sortOrder)) + 1;
    const work = rows.map(x => ({...x}));
    try {
      for (const row of work) {
        if (row.status === 'تم الرفع') continue;
        try {
          row.status = 'جار الرفع'; setRows(work.map(x=>({...x})));
          if (!row.id) {
            const created = await api(`/instructor/sections/${section.id}/lessons`, 'POST', {title:row.title,videoUrl:'',durationSeconds:0,sortOrder:order++});
            row.id = created.id;
          }
          const form = new FormData(); form.append('file',row.file);
          await api(`/media/${row.id}`, 'POST', form);
          row.status = 'تم الرفع';
        } catch(e) { row.status = `تعذر الرفع: ${e.message}`; }
        setRows(work.map(x=>({...x})));
      }
      await refresh();
    } catch(e) { setNotice(e.message); }
    finally { setBusy(false); }
  }
  return <div className="subform"><h4>رفع عدة فيديوهات</h4>
    <input type="file" multiple accept=".mp4,.webm" disabled={busy} onChange={e=>select(e.target.files)}/>
    {rows.map((row,i)=><p key={i}>{row.title} — {row.status}</p>)}
    {notice && <p role="alert">{notice}</p>}
    <button type="button" className="btn secondary" disabled={busy || !rows.some(x=>x.status!=='تم الرفع')} onClick={upload}>{busy?'جار الرفع…':'رفع / إعادة المحاولة'}</button>
    <small>الملفات التي فشل رفعها قد تترك درساً بدون فيديو؛ يمكنك إعادة المحاولة أو حذفه.</small>
  </div>;
}
