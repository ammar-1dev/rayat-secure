import {ProfileAvatar} from "./ProfileAvatar";
import {useStudentGuide} from './StudentGuide';
import {useBranding} from './Branding';
import { useEffect, useRef, useState } from 'react';
import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom';
import { Menu, X, ChevronDown, LogOut, Search, ArrowLeft, GraduationCap, LayoutDashboard, BookOpen, UsersRound, type LucideIcon } from 'lucide-react';
import { useAuth, useToast } from './ui';
import { CyberControls, useCyber } from './cyber';
import { NotificationBell } from './Notifications';
import { BrandMark, ShapeBackdrop } from './Brand';
import { PathsDialog } from './PathExplorer';
import { NavigationSearch, type NavigationSearchItem } from './NavigationSearch';
import { homeDestination } from './homeDestination';
export type NavigationLink = [string, string, LucideIcon];
export function TopNavigation({links}:{links:NavigationLink[]}) {
  const branding=useBranding(),guide=useStudentGuide(),toast=useToast();
  const {user,logout}=useAuth(),{label}=useCyber(),location=useLocation(),navigate=useNavigate();
  const [open,setOpen]=useState(false),[paths,setPaths]=useState(false),[searchOpen,setSearchOpen]=useState(false);
  const menu=useRef<HTMLDivElement>(null),mobileMenu=useRef<HTMLDivElement>(null),trigger=useRef<HTMLButtonElement>(null),mobileTrigger=useRef<HTMLButtonElement>(null);
  const workspace=homeDestination(user?.role);
  const extra=links.filter((item,i,arr)=>arr.findIndex(x=>x[0]===item[0])===i);
  const searchItems:NavigationSearchItem[]=[
    {label:'الرئيسية',to:workspace,Icon:LayoutDashboard,group:'التنقل الرئيسي'},
    {label:'المختبرات',to:'/labs',Icon:BookOpen,group:'التنقل الرئيسي'},
    {label:'المسارات',action:'paths' as const,Icon:GraduationCap,group:'التنقل الرئيسي'},
    {label:'المكتبة',to:'/library',Icon:BookOpen,group:'التنقل الرئيسي'},
    ...extra.map(([to,text,Icon])=>({to,label:text,Icon,group:'المزيد'})),
    ...(user?.role==='Student'&&user.approval==='Approved'?[{label:'دليل المنصة',action:'guide' as const,Icon:BookOpen,group:'أدوات'}]:[]),
    ...(user?[{label:'تسجيل الخروج',action:'logout' as const,Icon:LogOut,group:'الحساب'}]:[]),
    ...(user?[{label:'الملف الشخصي',to:'/profile',Icon:UsersRound,group:'الحساب'},{label:'جلسات حسابي',to:'/account/sessions',Icon:LayoutDashboard,group:'الحساب'}]:[{label:'تسجيل الدخول',to:'/login',Icon:LayoutDashboard,group:'الحساب'},{label:'إنشاء حساب',to:'/register',Icon:UsersRound,group:'الحساب'},{label:'الشروط والخصوصية',to:'/policy',Icon:BookOpen,group:'معلومات'}]),
  ].filter((item,index,all)=>all.findIndex(x=>x.label===item.label&&x.to===item.to&&x.action===item.action)===index);
  useEffect(()=>{setOpen(false);setPaths(false)},[location.pathname]);
  useEffect(()=>{
    if(!open)return;
    const key=(e:KeyboardEvent)=>{if(e.key==='Escape'){setOpen(false);(window.matchMedia('(max-width: 800px)').matches?mobileTrigger.current:trigger.current)?.focus()}};
    const outside=(e:PointerEvent)=>{if(!menu.current?.contains(e.target as Node)&&!mobileMenu.current?.contains(e.target as Node)&&!trigger.current?.contains(e.target as Node)&&!mobileTrigger.current?.contains(e.target as Node))setOpen(false)};
    document.addEventListener('keydown',key);document.addEventListener('pointerdown',outside);
    return()=>{document.removeEventListener('keydown',key);document.removeEventListener('pointerdown',outside)};
  },[open]);
  return <><a className="vg-skip-link" href="#main-content">انتقل إلى المحتوى</a>
    <header className={'vg-header'+(open?' mobile-nav-open':'')} data-tour="nav">
      <Link className="vg-wordmark" to="/" aria-label={branding.platformName+" — الرئيسية"}><BrandMark/><span className="vg-wordmark-text"><b className="w-light">Rayat</b><b className="w-bold">Secure</b></span></Link>
      <button ref={mobileTrigger} type="button" className="vg-mobile-nav-trigger icon header-btn" aria-label={open?'إغلاق القائمة':'فتح القائمة'} aria-expanded={open} aria-controls="vg-mobile-menu" onClick={()=>setOpen(!open)}>{open?<X size={20}/>:<Menu size={20}/>}</button>
      <div ref={mobileMenu} id="vg-mobile-menu" className="vg-header-menu">
        <nav className="vg-primary-nav" aria-label="التنقّل الرئيسي" data-tour="nav-links">
          <NavLink className="header-nav-item" to={user?workspace:'/'} end>الرئيسية</NavLink>
          {user&&<NavLink className="header-nav-item" to="/" end>المختبرات</NavLink>}
          <button className={`header-nav-item${paths||location.pathname==='/paths'?' active':''}`} onClick={()=>{setOpen(false);setPaths(true)}} aria-haspopup="dialog" aria-expanded={paths}>المسارات</button>
          <NavLink className="header-nav-item" to="/library">المكتبة</NavLink>
          {user&&<NavLink className="header-nav-item" to="/rooms">الغرف</NavLink>}
          {["Doctor","Admin","SuperAdmin"].includes(user?.role||'')&&<NavLink className="header-nav-item" to="/student-groups"><UsersRound size={15}/>المجموعات</NavLink>}
          {['Doctor','Student'].includes(user?.role||'')&&<NavLink className="header-nav-item" to="/assignments">التعلّم الجامعي</NavLink>}
        </nav>
        <div className="vg-header-actions">
          <button type="button" className="icon header-btn vg-header-search" aria-label="البحث في المنصة" title="البحث في المنصة" onClick={()=>{setOpen(false);setSearchOpen(true)}}><Search size={17}/></button>
          {user?.role==='Student'&&user.approval==='Approved'&&<button type="button" className="icon r10-guide-launcher" aria-label="دليل المنصة" title="دليل المنصة المصوّر" onClick={()=>guide.openHelp().catch(e=>toast(e.message,true))}><BookOpen size={18}/></button>}
          {user&&branding.notificationsEnabled&&<NotificationBell/>}<CyberControls/>
          {user?<Link className="vg-profile" to="/profile" aria-label={'الملف الشخصي — '+user.fullName} title={user.fullName+' · '+label(user.role)}><ProfileAvatar/></Link>:<Link to="/login" className="button primary small header-btn vg-header-login">تسجيل الدخول <ArrowLeft size={14}/></Link>}
          <button ref={trigger} className={'vg-menu-trigger icon header-btn '+(open?'selected':'')} aria-label={open?'إغلاق القائمة':'فتح القائمة'} aria-expanded={open} aria-controls="vg-tools-menu" onClick={()=>setOpen(!open)}>{open?<X size={20}/>:<Menu size={20}/>}<span>المزيد</span><ChevronDown size={12}/></button>
        </div>
        {user&&<Link className="vg-mobile-sessions" to="/account/sessions" onClick={()=>setOpen(false)}><UsersRound size={18}/> جلسات حسابي</Link>}
        {user&&<button type="button" className="vg-mobile-logout" onClick={()=>{setOpen(false);logout().finally(()=>navigate('/'))}}><LogOut size={18}/> تسجيل الخروج</button>}
        <nav aria-label="جميع الخيارات" className="vg-mobile-tools-nav">
          <button type="button" onClick={()=>{setOpen(false);setSearchOpen(true)}}><Search size={17}/><span>البحث في المنصة</span></button>
          {extra.map(([to,text,Icon])=><NavLink key={to} to={to} end onClick={()=>setOpen(false)}><Icon size={17}/><span>{text}</span></NavLink>)}
          <button type="button" onClick={()=>{setOpen(false);setPaths(true)}}><GraduationCap size={17}/><span>استكشاف دوائر المسارات</span></button>
          {!user&&<><Link to="/paths" onClick={()=>setOpen(false)}>كل المسارات</Link><Link to="/library" onClick={()=>setOpen(false)}>مكتبة الموارد</Link><Link to="/policy" onClick={()=>setOpen(false)}>الشروط والخصوصية</Link></>}
        </nav>
      </div>
      {open&&<div ref={menu} id="vg-tools-menu" className="vg-mega-menu"><ShapeBackdrop kind="shell"/><div className="vg-menu-intro"><span className="eyebrow">مساحتك، في مكان واحد</span><h2>{user?label(user.role):'اكتشف RayatSecure'}</h2><p>من المعرفة إلى الممارسة، كل خطوة واضحة.</p>{user?<Link to={workspace} className="button secondary small"><LayoutDashboard size={16}/> لوحة حسابي</Link>:<Link to="/register" className="button primary small"><GraduationCap size={16}/> انضم إلى المنصة</Link>}</div><nav aria-label="جميع الأدوات" className="vg-menu-links">{extra.map(([to,text,Icon])=><NavLink key={to} to={to} end onClick={()=>setOpen(false)}><Icon size={17}/><span>{text}</span><ArrowLeft size={12}/></NavLink>)}<button onClick={()=>{setOpen(false);setPaths(true)}}><GraduationCap size={17}/><span>استكشاف دوائر المسارات</span><ArrowLeft size={12}/></button>{!user&&<><Link to="/paths">كل المسارات</Link><Link to="/library">مكتبة الموارد</Link><Link to="/policy">الشروط والخصوصية</Link></>}</nav>{user&&<div className="vg-menu-account"><span>{user.fullName}<small>{label(user.role)}</small></span><Link to="/account/sessions" className="button secondary small">جلسات حسابي</Link><button className="secondary small" onClick={()=>logout().finally(()=>navigate('/'))}><LogOut size={15}/> تسجيل الخروج</button></div>}</div>}
    </header>
    {searchOpen&&<NavigationSearch items={searchItems} onClose={()=>setSearchOpen(false)} onPaths={()=>{setSearchOpen(false);setTimeout(()=>setPaths(true),0)}} onLogout={()=>{if(window.confirm('هل تريد تسجيل الخروج؟')){setSearchOpen(false);logout().finally(()=>navigate('/'))}}} onGuide={()=>{setSearchOpen(false);guide.openHelp().catch(e=>toast(e.message,true))}}/>}
    {paths&&<PathsDialog onClose={()=>setPaths(false)}/>}
  </>;
}
