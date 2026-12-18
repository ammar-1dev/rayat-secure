import {RouteReadyBoundary} from "./RouteReady";
const ManagedOperations=lazy(()=>import("./EnvironmentCenter"));
import {StudentGuideProvider} from './StudentGuide';
const StudentGroups=lazy(()=>import('./StudentGroups'));
import {RetryCountdown} from "./RetryCountdown";
import {BrandingProvider,useBranding} from './Branding';
import {UnsavedProvider,InterfaceBoundary,RouteBoundary} from './InterfaceSafety';
import {Warmup} from './Warmup';
const MonitoringPage=lazy(()=>import("./Monitoring"));
const ResourceControl=lazy(()=>import("./ResourceControl"));
const LabTransfer=lazy(()=>import("./LabTransfer"));
import {SingleWindow,PageSession} from "./SinglePage";
import {BackupReminderNotice} from "./BackupReminder";
const CourseworkPage = lazy(() => import("./Coursework").then(m => ({ default: m.CourseworkPage })));
const CourseworkNew = lazy(() => import("./Coursework").then(m => ({ default: m.CourseworkNew })));
const CourseworkDetail = lazy(() => import("./Coursework").then(m => ({ default: m.CourseworkDetail })));
const CourseworkSettingsPage = lazy(() => import("./Coursework").then(m => ({ default: m.CourseworkSettingsPage })));
const LibraryPage = lazy(() => import("./Library").then(m => ({ default: m.LibraryPage })));
const LibraryManager = lazy(() => import("./Library").then(m => ({ default: m.LibraryManager })));
const StudioHome = lazy(() => import("./Studio").then(m => ({ default: m.StudioHome })));
const StudioSettingsPage = lazy(() => import("./Studio").then(m => ({ default: m.StudioSettingsPage })));
const MaintenancePage = lazy(() => import("./Studio").then(m => ({ default: m.MaintenancePage })));
const LabQualityPage = lazy(() => import("./Studio").then(m => ({ default: m.LabQualityPage })));
const LabVersionsPage = lazy(() => import("./Studio").then(m => ({ default: m.LabVersionsPage })));
const StudioJsonEditor = lazy(() => import("./Studio").then(m => ({ default: m.StudioJsonEditor })));
const SkillMatrixPage = lazy(() => import("./Skills").then(m => ({ default: m.SkillMatrixPage })));
const ErrorReviewPage = lazy(() => import("./Skills").then(m => ({ default: m.ErrorReviewPage })));
const LearningPathsPage = lazy(() => import("./Skills").then(m => ({ default: m.LearningPathsPage })));
const CertificatesPage = lazy(() => import("./Skills").then(m => ({ default: m.CertificatesPage })));
const CertificateVerifyPage = lazy(() => import("./Skills").then(m => ({ default: m.CertificateVerifyPage })));
const DoctorAnalyticsPage = lazy(() => import("./Analytics").then(m => ({ default: m.DoctorAnalyticsPage })));
const OpsCenterPage = lazy(() => import("./Analytics").then(m => ({ default: m.OpsCenterPage })));
import { NotificationBell, NotificationsPage } from "./Notifications";
const WorkspacePage = lazy(() => import("./Workspace").then(m => ({ default: m.WorkspacePage })));
const RoadmapPage = lazy(() => import("./Roadmap").then(m => ({ default: m.RoadmapPage })));
import { PolicyPage, PolicyManager, PolicyGate } from "./Policy";
import { TaxonomyManager } from "./Taxonomy";
import { LabOverview, RunResults, LessonReview } from "./LearningJourney";
import { useState, useEffect, lazy, Suspense } from "react";
import { api } from "./api";
import "./profile-background.css";
import {
  createBrowserRouter,
  RouterProvider,
  Routes,
  Route,
  NavLink,
  Link,
  useNavigate,
  useLocation,
} from "react-router-dom";
import { Server,
  BookOpen,
  Shield,
  LayoutDashboard,
  FlaskConical,
  Route as RouteIcon,
  Users,
  Trophy,
  DoorOpen,
  UserCircle,
  LogOut,
  Moon,
  Sun,
  Menu,
  X,
  ClipboardList,
  Settings,
  Tags,
  Bell,
  SlidersHorizontal,
  BarChart3,
} from "lucide-react";
import {
  AuthProvider,
  ToastProvider,
  useAuth,
  Guard,
  labels,
  Empty,
  Loading,
  LoadingScreen,
} from "./ui";
import {
  LandingRoute,
  LabCatalog,
  Login,
  Register,
  Profile,
  Password,
  StudentDashboard,
  Paths,
  Achievements,
} from "./PublicPages";
const AdminDashboard = lazy(() => import("./AdminPages").then(m => ({ default: m.AdminDashboard })));
const UsersPage = lazy(() => import("./AdminPages").then(m => ({ default: m.UsersPage })));
const LabsPage = lazy(() => import("./AdminPages").then(m => ({ default: m.LabsPage })));
const CollectionsPage = lazy(() => import("./AdminPages").then(m => ({ default: m.CollectionsPage })));
const AchievementManager = lazy(() => import("./AdminPages").then(m => ({ default: m.AchievementManager })));
const AuditPage = lazy(() => import("./AdminPages").then(m => ({ default: m.AuditPage })));
const BackgroundManager = lazy(() => import("./AdvancedAdmin").then(m => ({ default: m.BackgroundManager })));
const Reports = lazy(() => import("./ReportingCenter"));
const AchievementManagerV2 = lazy(() => import("./AdvancedAdmin").then(m => ({ default: m.AchievementManagerV2 })));
const Builder = lazy(() =>
  import("./Builder").then((m) => ({ default: m.Builder })),
);
const Backups = lazy(() => import("./Backups"));
const AccountSessions = lazy(() => import("./AccountSessions"));
const SecurityCenter = lazy(() => import("./SecurityCenter"));
const SimulationCenter=lazy(()=>import("./SimulationCenter"));
const Player=lazy(()=>import("./Player").then(m=>({default:m.Player})));
const Rooms = lazy(() => import("./Rooms").then(m => ({ default: m.Rooms })));
const RoomDetail = lazy(() => import("./Rooms").then(m => ({ default: m.RoomDetail })));
import { CyberProvider, CyberControls, useCyber } from "./cyber";
import { TopNavigation } from "./Navigation";
import { WelcomePortal } from "./Welcome";
import { AmbientScene, PointerHalo, RouteFocus } from "./Presentation";

function Shell() {
  const { user, logout } = useAuth(),
    navigate = useNavigate(),
    location = useLocation(),
    [mobile, setMobile] = useState(false),
    { theme, t, label } = useCyber();
  const branding = useBranding();
  const [wallpaper, setWallpaper] = useState<{id:string;assetId:string}|null>(null);
  useEffect(() => {
    let active = true;
    setWallpaper(null);
    if (!user?.id || !user.backgroundId) return () => { active = false; };
    api<Array<{id:string;assetId:string;active:boolean}>>("/backgrounds")
      .then(rows => { if (!active) return; const row = rows.find(x => x.active && x.id === user.backgroundId); if (row && /^[a-f0-9-]{36}$/i.test(row.assetId)) setWallpaper({id:row.id,assetId:row.assetId}); })
      .catch(() => { if (active) setWallpaper(null); });
    return () => { active = false; };
  }, [user?.id, user?.backgroundId]);
  const admin = user && ["Admin", "SuperAdmin"].includes(user.role);
  // §6.4/6.5 — calm zones: player, quizzes, results, builders, dense ops screens.
  const calm = /^\/(play|review|results|reports|builder|assignments|monitoring|ops|studio|admin\/reports)/.test(location.pathname);
  // 0.9c — الخلفية الخطّية كاملة على شاشات الدخول، وأخفّ على الشاشات الكثيفة.
  const landing = /^\/($|login$|register$|verify\/)/.test(location.pathname);
  const links: any[] = [
    ["/", t("مساحة التعلّم", "Learning workspace"), FlaskConical],
    ...(user?.role === "Student"
      ? [
          ["/student", t("نظرة عامة", "Overview"), LayoutDashboard],
          ["/paths", t("مسارات التعلّم", "Learning paths"), RouteIcon],
          ["/achievements", t("إنجازاتي", "My achievements"), Trophy],
          ["/skills/matrix", t("مصفوفة مهاراتي", "My skill matrix"), BarChart3],
          ["/skills/review", t("مراجعة الأخطاء", "Error review"), ClipboardList],
          ["/certificates", t("شهاداتي", "My certificates"), Trophy],
        ]
      : []),
    ...(user
      ? [
          ["/library", t("المكتبة", "Library"), BookOpen],
          ["/rooms", t("الغرف التنافسية", "Competitive rooms"), DoorOpen],
          ["/notifications", t("مركز الإشعارات", "Notification centre"), Bell],
          ["/roadmap", t("خارطة التطوير", "Development roadmap"), RouteIcon],
        ]
      : []),
    ...(["Doctor", "Student"].includes(user?.role || "")
      ? [["/assignments", t("التكاليف الجامعية", "University coursework"), ClipboardList]]
      : []),
    ...(["Doctor","Admin","SuperAdmin"].includes(user?.role||'') ? [["/student-groups","مجموعات الطلاب",Users]] : []),
    ...(user?.role==='Doctor'?[["/reports","مركز التقارير والأرشفة",ClipboardList]]:[]),
    ...(["Doctor","Admin","SuperAdmin"].includes(user?.role||'') ? [["/studio/simulations","مركز المحاكيات",SlidersHorizontal]] : []),
    ...(user?.role === "Doctor" ? [["/analytics", "لوحة تحليل الدكتور", BarChart3], ["/studio", "استوديو المحتوى", SlidersHorizontal]] : []),
    ...(admin
      ? [
          ["/admin", t("لوحة الإدارة", "Admin dashboard"), LayoutDashboard],
          ["/admin/lab-transfer", t("نقل المختبرات المشفّر", "Encrypted lab transfer"), Shield],
          ["/admin/labs", t("إدارة المختبرات", "Lab management"), FlaskConical],
          ["/admin/users", t("الحسابات والموافقات", "Accounts & approvals"), Users],
          ["/admin/paths", t("إدارة المسارات", "Path management"), RouteIcon],
          ["/admin/categories", t("الفئات", "Categories"), Tags],
          ["/admin/taxonomy", t("التخصص والمستوى والصعوبة", "Taxonomy"), Tags],
          ["/admin/achievements", t("تعريف الإنجازات", "Achievement definitions"), Trophy],
          ["/admin/backgrounds", t("الخلفيات المعتمدة", "Approved backgrounds"), Settings],
          ["/admin/environments", t("مركز البيئات والتمارين", "Environment center"), Server],
          ["/admin/monitoring", t("مراقبة الاختبارات", "Exam monitoring"), Shield],
          ["/admin/reports", t("التقارير والتحليلات", "Reports & analytics"), ClipboardList],
          ["/studio", t("استوديو المحتوى", "Content Studio"), SlidersHorizontal],
          ["/studio/quality", t("فحص الجاهزية", "Readiness check"), Shield],
          ["/analytics", t("لوحة تحليل الدكتور", "Doctor analytics"), BarChart3],
        ]
      : []),
    ...(user?.role === "SuperAdmin"
      ? [
          ["/owner/resources", t("التحكم بالموارد", "Resource control"), Settings],
          ["/owner/backups", t("النسخ الاحتياطي والاستعادة", "Backup & restore"), Shield],
          ["/owner/security", t("أمان الدخول والكابتشا", "Login security & CAPTCHA"), Shield],
          ["/owner/assignments", t("إدارة نظام التكاليف", "Coursework administration"), Settings],
          ["/owner/audit", t("سجل التدقيق", "Audit log"), ClipboardList],
          ["/owner/policy", t("الجهة والسياسات", "Organisation & policies"), Settings],
          ["/ops", t("مركز العمليات", "Ops centre"), Shield],
          ["/studio/settings", t("إعدادات الاستوديو", "Studio settings"), SlidersHorizontal],
        ]
      : []),
  ];
  const access = /^\/(login|register)$/.test(location.pathname);
  /* الرئيسية = شاشة واحدة بلا تمرير: صنف على الجذر كله (ترويسة + محتوى + تذييل) */
  const home = location.pathname === "/";
  return (
    <div className={"app " + theme + (calm ? " cyber-calm" : "") + (access ? " vg-access" : "") + (home ? " home-view" : "")}>
      <AmbientScene access={access} calm={calm}/><PointerHalo calm={calm}/><RouteFocus/>
      {wallpaper && wallpaper.id === user?.backgroundId && <div className="user-wallpaper" aria-hidden="true"><img key={wallpaper.assetId} src={"/api/assets/"+wallpaper.assetId+"/content"} alt="" onError={()=>setWallpaper(null)}/></div>}
      <div className="workspace">
        <TopNavigation links={links}/>
        <main id="main-content" tabIndex={-1}><RetryCountdown/>{user?.role === "SuperAdmin" && !user.mustChangePassword && <BackupReminderNotice/>}
          <PolicyGate>
            <RouteReadyBoundary key={location.pathname}><RouteBoundary><Suspense fallback={<LoadingScreen />}>
              <Warmup />
              <Routes>
                <Route
                  path="/account/sessions"
                  element={
                    <Guard>
                      <AccountSessions />
                    </Guard>
                  }
                />
                <Route path="/owner/resources" element={<Guard roles={["SuperAdmin"]}><ResourceControl/></Guard>}/><Route path="/admin/lab-transfer" element={<Guard roles={["Admin","SuperAdmin"]}><LabTransfer/></Guard>}/>
                <Route path="/admin/environments" element={<Guard roles={["Admin","SuperAdmin"]}><ManagedOperations/></Guard>}/>
                <Route path="/admin/monitoring" element={<Guard roles={["Admin","SuperAdmin"]}><MonitoringPage/></Guard>}/>
                <Route path="/owner/backups" element={<Guard roles={["SuperAdmin"]}><Backups /></Guard>} />
                <Route
                  path="/owner/security"
                  element={
                    <Guard roles={["SuperAdmin"]}>
                      <SecurityCenter />
                    </Guard>
                  }
                />
                <Route
                  path="/assignments"
                  element={
                    <Guard roles={["Doctor", "Student"]}>
                      <CourseworkPage />
                    </Guard>
                  }
                />
                <Route
                  path="/assignments/new"
                  element={
                    <Guard roles={["Doctor"]}>
                      <CourseworkNew />
                    </Guard>
                  }
                />
                <Route
                  path="/assignments/:id"
                  element={
                    <Guard roles={["Doctor", "Student"]}>
                      <CourseworkDetail />
                    </Guard>
                  }
                />
                <Route
                  path="/owner/assignments"
                  element={
                    <Guard roles={["SuperAdmin"]}>
                      <CourseworkSettingsPage />
                    </Guard>
                  }
                />

                <Route
                  path="/library/manage"
                  element={
                    <Guard roles={["SuperAdmin", "Admin", "Doctor"]}>
                      <LibraryManager />
                    </Guard>
                  }
                />
                <Route
                  path="/library"
                  element={
                    <Guard roles={["SuperAdmin", "Admin", "Doctor", "Student"]}>
                      <LibraryPage />
                    </Guard>
                  }
                />
                <Route
                  path="/library/:id"
                  element={
                    <Guard roles={["SuperAdmin", "Admin", "Doctor", "Student"]}>
                      <LibraryPage />
                    </Guard>
                  }
                />
                <Route path="/policy" element={<PolicyPage />} />
                <Route
                  path="/owner/policy"
                  element={
                    <Guard roles={["SuperAdmin"]}>
                      <PolicyManager />
                    </Guard>
                  }
                />
                <Route
                  path="/admin/taxonomy"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <TaxonomyManager />
                    </Guard>
                  }
                />
                <Route path="/" element={<LandingRoute />} />
                <Route path="/labs" element={<LabCatalog />} />
                <Route path="/labs/:id" element={<LabOverview />} />
                <Route
                  path="/results/:id"
                  element={
                    <Guard roles={["Student"]}>
                      <RunResults />
                    </Guard>
                  }
                />
                <Route
                  path="/review/:id"
                  element={
                    <Guard roles={["Student"]}>
                      <LessonReview />
                    </Guard>
                  }
                />
                <Route path="/login" element={<Login />} />
                <Route path="/register" element={<Register />} />
                <Route path="/account/change-password" element={<Password />} />
                <Route
                  path="/profile"
                  element={
                    <Guard>
                      <Profile />
                    </Guard>
                  }
                />
                <Route
                  path="/student"
                  element={
                    <Guard roles={["Student"]}>
                      <StudentDashboard />
                    </Guard>
                  }
                />
                <Route
                  path="/paths"
                  element={
                    <Guard roles={["Student"]}>
                      <Paths />
                    </Guard>
                  }
                />
                <Route
                  path="/achievements"
                  element={
                    <Guard roles={["Student"]}>
                      <Achievements />
                    </Guard>
                  }
                />
                <Route
                  path="/rooms"
                  element={
                    <Guard>
                      <Rooms />
                    </Guard>
                  }
                />
                <Route
                  path="/rooms/:id"
                  element={
                    <Guard>
                      <RoomDetail />
                    </Guard>
                  }
                />
                <Route
                  path="/play/:id"
                  element={
                    <Guard roles={["Student"]}>
                      <Player />
                    </Guard>
                  }
                />
                <Route
                  path="/admin"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <AdminDashboard />
                    </Guard>
                  }
                />
                <Route
                  path="/admin/users"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <UsersPage />
                    </Guard>
                  }
                />
                <Route
                  path="/admin/labs"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <LabsPage />
                    </Guard>
                  }
                />
                <Route
                  path="/builder/:id"
                  element={
                    <Guard roles={["Doctor", "Admin", "SuperAdmin"]}>
                      <Builder />
                    </Guard>
                  }
                />
                <Route
                  path="/admin/paths"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <CollectionsPage kind="Path" key="Path" />
                    </Guard>
                  }
                />
                <Route
                  path="/admin/categories"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <CollectionsPage kind="Category" key="Category" />
                    </Guard>
                  }
                />
                <Route
                  path="/admin/achievements"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <AchievementManagerV2 />
                    </Guard>
                  }
                />
                <Route
                  path="/admin/backgrounds"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <BackgroundManager />
                    </Guard>
                  }
                />
                <Route path="/reports" element={<Guard roles={["Doctor","Admin","SuperAdmin"]}><Reports/></Guard>}/>
                <Route
                  path="/admin/reports"
                  element={
                    <Guard roles={["Admin", "SuperAdmin"]}>
                      <Reports />
                    </Guard>
                  }
                />
                <Route
                  path="/owner/audit"
                  element={
                    <Guard roles={["SuperAdmin"]}>
                      <AuditPage />
                    </Guard>
                  }
                />
                <Route path="/student-groups" element={<Guard roles={["Doctor","Admin","SuperAdmin"]}><StudentGroups/></Guard>}/>
                {/* ---- RayatSecure Content Studio ---- */}
                <Route path="/verify/:number" element={<CertificateVerifyPage />} />
                <Route path="/roadmap" element={<RoadmapPage />} />
                <Route path="/studio/simulations" element={<Guard roles={["Admin","SuperAdmin","Doctor"]}><SimulationCenter /></Guard>} />
                <Route path="/studio" element={<Guard roles={["Admin","SuperAdmin","Doctor"]}><StudioHome /></Guard>} />
                <Route path="/studio/quality" element={<Guard roles={["Admin","SuperAdmin"]}><LabQualityPage /></Guard>} />
                <Route path="/studio/versions" element={<Guard roles={["Admin","SuperAdmin"]}><LabVersionsPage /></Guard>} />
                <Route path="/studio/editor" element={<Guard roles={["Admin","SuperAdmin"]}><StudioJsonEditor /></Guard>} />
                <Route path="/studio/settings" element={<Guard roles={["SuperAdmin"]}><StudioSettingsPage /></Guard>} />
                <Route path="/studio/maintenance" element={<Guard roles={["SuperAdmin"]}><MaintenancePage /></Guard>} />
                <Route path="/analytics" element={<Guard roles={["Admin","SuperAdmin","Doctor"]}><DoctorAnalyticsPage /></Guard>} />
                <Route path="/ops" element={<Guard roles={["SuperAdmin"]}><OpsCenterPage /></Guard>} />
                <Route path="/notifications" element={<Guard><NotificationsPage /></Guard>} />
                <Route path="/skills/matrix" element={<Guard roles={["Student"]}><SkillMatrixPage /></Guard>} />
                <Route path="/skills/review" element={<Guard roles={["Student"]}><ErrorReviewPage /></Guard>} />
                <Route path="/skills/recommend" element={<Guard roles={["Student"]}><LearningPathsPage /></Guard>} />
                <Route path="/certificates" element={<Guard roles={["Student"]}><CertificatesPage /></Guard>} />
                <Route path="/workspace/:labId" element={<Guard roles={["Student"]}><WorkspacePage /></Guard>} />
                <Route
                  path="*"
                  element={
                    <Empty title="الصفحة غير موجودة">
                      <Link to="/">العودة للرئيسية</Link>
                    </Empty>
                  }
                />
              </Routes>
            </Suspense></RouteBoundary></RouteReadyBoundary>
          </PolicyGate>
        </main>
        <footer>
          <Link to="/policy">{t("الحقوق والخصوصية والمساعدة", "Rights, privacy & help")}</Link>
          <span>{branding.platformName}</span> {branding.tagline}{" "}
          <span>{branding.footer}</span>
        </footer>
      </div>
    </div>
  );
}
const router = createBrowserRouter([{path:'*',element:<ToastProvider><AuthProvider><BrandingProvider><UnsavedProvider><PageSession><StudentGuideProvider><Shell/></StudentGuideProvider></PageSession><WelcomePortal/></UnsavedProvider></BrandingProvider></AuthProvider></ToastProvider>}]);
export default function App() {
 return <InterfaceBoundary><CyberProvider><SingleWindow><RouterProvider router={router}/></SingleWindow></CyberProvider></InterfaceBoundary>;
}
