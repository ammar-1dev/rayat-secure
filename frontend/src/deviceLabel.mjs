const rules = [
  [/iPhone/i, 'هاتف iPhone'],
  [/iPad/i, 'جهاز iPad'],
  [/Android/i, 'هاتف Android'],
  [/CrOS/i, 'Chromebook'],
  [/Windows NT/i, 'حاسوب Windows'],
  [/(Macintosh|Mac OS X)/i, 'حاسوب Mac'],
  [/Linux/i, 'حاسوب Linux'],
];

export function friendlyDeviceName(userAgent = '') {
  const ua = String(userAgent || '');
  const device = rules.find(([pattern]) => pattern.test(ua))?.[1] || 'جهاز غير معروف';
  let browser = 'متصفح غير معروف';
  if (/SamsungBrowser\//i.test(ua)) browser = 'Samsung Internet';
  else if (/Edg(A|iOS)?\//i.test(ua)) browser = 'Microsoft Edge';
  else if (/OPR\//i.test(ua)) browser = 'Opera';
  else if (/CriOS\//i.test(ua)) browser = 'Chrome على iPhone/iPad';
  else if (/FxiOS\//i.test(ua)) browser = 'Firefox على iPhone/iPad';
  else if (/Firefox\//i.test(ua)) browser = 'Firefox';
  else if (/Chrome\//i.test(ua)) browser = 'Chrome';
  else if (/Safari\//i.test(ua)) browser = 'Safari';
  return `${device} · ${browser}`;
}
