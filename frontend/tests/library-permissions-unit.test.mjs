import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const api = readFileSync(join(root, 'backend/src/CyberLabs.Api/LibraryEndpoints.cs'), 'utf8');
const ui = readFileSync(join(root, 'frontend/src/Library.tsx'), 'utf8');

test('library publishing is hierarchical, with direct publication explicitly granted', () => {
  assert.match(api, /CanGrant\(User actor,User target\).*Rank\(actor\.Role\)>Rank\(target\.Role\)/);
  assert.match(api, /CanContribute\(User user,bool explicitlyEnabled\)=>user\.Role=="SuperAdmin"\|\|Rank\(user\.Role\)>0&&explicitlyEnabled/);
  assert.match(api, /CanCreateCategories\(User user,bool explicitlyEnabled\)=>user\.Role=="SuperAdmin"\|\|Rank\(user\.Role\)>0&&explicitlyEnabled/);
  assert.match(api, /Security\.Admin\(u\).*LibraryRevision/);
  assert.match(api, /await Author\(u,db\);Rules\.Require\(x\.Title/);
  assert.doesNotMatch(api, /if\(u\.Role=="SuperAdmin"\)await ApproveRevision/);
});

test('direct category creation is owner-granted, otherwise categories go through review', () => {
  assert.match(api, /var direct=await HasCategoryCreation\(u,db\)/);
  assert.match(api, /CreatedWithoutApproval=direct/);
  assert.match(api, /if\(direct\)await ApplyCategory\(p,db\)/);
  assert.match(api, /Security\.Admin\(u\).*LibraryCategory/);
});

test('publisher and reviewer identities are visible in staff requests, not student catalog responses', () => {
  assert.match(api, /authorName=author\.FullName/);
  assert.match(api, /reviewerName=reviewer==null\?null:reviewer\.FullName/);
  assert.match(api, /OwnerId=includeOwner\?\(Guid\?\)i\.OwnerId:null/);
  assert.match(ui, /نشرها: \{v\.authorName\}/);
  assert.match(ui, /اعتمدها: '\+v\.reviewerName/);
  assert.match(ui, /تظهر هوية الناشر للمراجعين فقط/);
});

test('library management interface exposes hierarchical permission controls and pending status', () => {
  assert.match(ui, /صلاحيات المكتبة/);
  assert.match(ui, /منح صلاحية الرفع/);
  assert.match(ui, /منح الإنشاء المباشر/);
  assert.match(ui, /إرسال للمراجعة/);
  assert.match(ui, /اعتماد المشرف أو المالك/);
});

 test('direct publication requires its own permission and does not invent a reviewer', () => {
  assert.match(api, /CanPublishWithoutReview\(User user,bool explicitlyEnabled\)/);
  assert.match(api, /request.CanPublishWithoutReview&&permission\?\.CanPublishWithoutReview!=true/);
  assert.match(api, /await HasDirectPublication\(actor,db\)/);
  assert.match(api, /LibraryRevisionPublishedWithoutReview/);
  assert.match(api, /needsIndependentReview=!direct/);
  assert.match(ui, /منح النشر دون مراجعة/);
 });

test('permission update uses the server-confirmed values immediately without blocking on reloads', () => {
  const start = ui.indexOf('function LibraryPermissionsPanel(');
  const panel = ui.slice(start);
  assert.match(panel, /const saved=await api\('\/library\/permissions\/'\+row\.id,'PUT'/);
  assert.match(panel, /item\.id===row\.id\?\{\.\.\.item,\.\.\.saved,changedBy:null\}/);
  assert.match(panel, /finally\{updating\.current=false;setBusy\(false\)\}/);
  assert.match(panel, /if\(version===loadVersion\.current\)setData\(result\)/);
  assert.doesNotMatch(panel, /await onChanged\(\)/);
  assert.doesNotMatch(panel, /await load\(\);await/);
});
