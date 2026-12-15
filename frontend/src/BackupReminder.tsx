import {useEffect,useState} from 'react';
import {Link} from 'react-router-dom';
import {api} from './api';
export const backupGroupNames:Record<string,string>={Library:'ملفات المكتبة',Coursework:'ملفات التكاليف وتسليمات الطلاب',Labs:'ملفات المختبرات',Core:'الملفات الأساسية'};
export function BackupReminderNotice(){
 const [data,setData]=useState<any>(null);
 useEffect(()=>{let live=true;const load=()=>api('/owner/backups/reminders').then(x=>{if(live)setData(x)}).catch(()=>{if(live)setData(null)});load();const t=setInterval(load,60000);return()=>{live=false;clearInterval(t)}},[]);
 const due=data?.enabled?data.groups.filter((g:any)=>g.due):[];if(!due.length)return null;
 return <div className="notice" role="status"><strong>تذكير بنسخ الملفات: </strong>{due.map((g:any)=>backupGroupNames[g.group]).join('، ')}. لم تُسجل نسخة ناجحة متاحة محليًا خلال {data.days} يومًا، أو لم تُنشأ نسخة بعد. <Link to="/owner/backups">مراجعة النسخ وإنشاء نسخة ملفات</Link></div>;
}
