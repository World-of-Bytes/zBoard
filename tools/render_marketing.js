// Rendert das Marketing-Material für alle Stores (Playwright mit Chromium):
//   node tools/render_marketing.js
// Ausgabe:
//   fastlane/metadata/android/<locale>/images/            zBoard: icon.png, featureGraphic.png, phoneScreenshots/*.png
//   plugin-apps/<Plugin>/fastlane/metadata/android/<locale>/images/   icon.png, featureGraphic.png
//   docs/store/assets/                                      Icons in Store-Größen (512, 216, 114), Social-Banner 1200 × 630
// Quellen: docs/logo/*.svg, docs/store/icon-512.svg, docs/store/screenshots/*.png (Deutsch) und
//          docs/store/screenshots/en/*.png (Englisch, von tools/store_screenshots.py; fehlt eine Datei, gilt die deutsche)
// Google Play: keine Preis- oder Werbewörter („free“, „best“ …) in Titel, Symbol und Grafiken.
// Markenregel: Das „z“ von zBoard ist immer schwarz oder weiß; nur „Board“ bzw. der Plugin-Name trägt den Verlauf.
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const root = path.join(__dirname, '..');
const read = p => fs.readFileSync(path.join(root, p));
const svgUri = p => 'data:image/svg+xml;base64,' + read(p).toString('base64');
const pngUri = p => 'data:image/png;base64,' + read(p).toString('base64');
const mkdir = p => fs.mkdirSync(p, { recursive: true });

const LOCALES = ['de-DE', 'en-US'];
const GRADIENT = 'linear-gradient(95deg, #B1C740 0%, #6BA942 35%, #3FA9D9 70%, #387ABE 100%)';
const FONT = '"Barlow", "Fira Sans", "Segoe UI", "Roboto", "DejaVu Sans", sans-serif';
const BG = `radial-gradient(70% 120% at 100% 0%, rgba(63,169,217,.22), transparent 60%),
            radial-gradient(60% 100% at 0% 100%, rgba(107,169,66,.16), transparent 60%), #07090D`;

const APPS = [
  { dir: '.', name: 'Board', icon: 'docs/store/icon-512.svg', logo: 'docs/logo/zboard-logo.svg', key: 'zboard',
    tag: { 'de-DE': 'Die freie Tastatur.<br>Schnell. Offline. Open Source.',
           'en-US': 'The open source keyboard.<br>Fast. Offline. No cloud.' },
    by: { 'de-DE': 'WORLD OF BYTES', 'en-US': 'WORLD OF BYTES' } },
  { dir: 'plugin-apps/DeepL', name: 'DeepL', icon: 'docs/logo/plugin-deepl.svg', key: 'deepl',
    tag: { 'de-DE': 'Übersetzen, ohne die App<br>zu wechseln.', 'en-US': 'Translate without<br>switching apps.' },
    by: { 'de-DE': 'PLUGIN FÜR zBOARD', 'en-US': 'PLUGIN FOR zBOARD' } },
  { dir: 'plugin-apps/Pen', name: 'Pen', icon: 'docs/logo/plugin-pen.svg', key: 'pen',
    tag: { 'de-DE': 'Mit Finger oder Stift<br>schreiben.', 'en-US': 'Write with your<br>finger or stylus.' },
    by: { 'de-DE': 'PLUGIN FÜR zBOARD', 'en-US': 'PLUGIN FOR zBOARD' } },
  { dir: 'plugin-apps/Reader', name: 'Reader', icon: 'docs/logo/plugin-reader.svg', key: 'reader',
    tag: { 'de-DE': 'Diktieren und die<br>Antwort anhören.', 'en-US': 'Dictate, then listen<br>to the answer.' },
    by: { 'de-DE': 'PLUGIN FÜR zBOARD', 'en-US': 'PLUGIN FOR zBOARD' } },
  { dir: 'plugin-apps/Voice', name: 'Voice', icon: 'docs/logo/plugin-voice.svg', key: 'voice',
    tag: { 'de-DE': 'Sprechen statt tippen.<br>Auf dem Gerät.', 'en-US': 'Speak instead of typing.<br>On the device.' },
    by: { 'de-DE': 'PLUGIN FÜR zBOARD', 'en-US': 'PLUGIN FOR zBOARD' } },
  { dir: 'plugin-apps/Sync', name: 'Sync', icon: 'docs/logo/plugin-sync.svg', key: 'sync',
    tag: { 'de-DE': 'Deine Tastatur auf<br>allen Geräten.', 'en-US': 'Your keyboard on<br>every device.' },
    by: { 'de-DE': 'PLUGIN FÜR zBOARD', 'en-US': 'PLUGIN FOR zBOARD' } },
];

// Wortmarke: „z“ weiß, Rest im Markenverlauf; Plugins: „zBoard“ weiß + Plugin-Name im Verlauf
const wordmark = app => app.key === 'zboard'
  ? `z<span class="grad">Board</span>`
  : `zBoard <span class="grad">${app.name}</span>`;

const page = (w, h, css, body) => `<!doctype html><html><head><meta charset="utf-8"><style>
  html, body { margin: 0; width: ${w}px; height: ${h}px; overflow: hidden; }
  body { background: ${BG}; font-family: ${FONT}; color: #E8ECF3; box-sizing: border-box; }
  .grad { background: ${GRADIENT}; -webkit-background-clip: text; background-clip: text; color: transparent; }
  ${css}</style></head><body>${body}</body></html>`;

const feature = (app, loc) => page(1024, 500, `
  body { display: flex; align-items: center; gap: 56px; padding: 0 76px; }
  img { width: 250px; height: 250px; flex: none; }
  h1 { margin: 0; font-size: ${app.key === 'zboard' ? 104 : 76}px; line-height: 1; letter-spacing: -2px; font-weight: 700; color: #FFF; white-space: nowrap; }
  p { margin: 18px 0 0; font-size: 34px; line-height: 1.3; color: #C9D0DB; }
  .by { margin-top: 26px; font-size: 22px; color: #98A2B3; letter-spacing: 1px; }`,
  `<img src="${svgUri(app.logo || app.icon)}"><div><h1>${wordmark(app)}</h1><p>${app.tag[loc]}</p><div class="by">${app.by[loc]}</div></div>`);

// Screenshots: Ausschnitt des Emulator-Bilds (1080 × 2160) in einem Geräterahmen mit Überschrift
const SHOTS = [
  { file: '1-tippen.png', crop: 860,
    h: { 'de-DE': 'Tippt wie gewohnt.', 'en-US': 'Type as usual.' },
    s: { 'de-DE': 'Vorschläge und Autokorrektur in 18 Sprachen', 'en-US': 'Suggestions and auto-correction in 18 languages' } },
  { file: '2-vorschlaege.png', crop: 860,
    h: { 'de-DE': 'Ein Tipp aufs Wort.', 'en-US': 'Tap any word.' },
    s: { 'de-DE': 'Neue Vorschläge für jedes Wort im Text', 'en-US': 'Fresh suggestions for every word in your text' } },
  { file: '3-emoji.png', crop: 860,
    h: { 'de-DE': 'Über 1.800 Emoji.', 'en-US': 'Over 1,800 emoji.' },
    s: { 'de-DE': 'Mit Hauttönen und Suche in allen 18 Sprachen', 'en-US': 'With skin tones and search in all 18 languages' } },
  { file: '4-einstellungen.png', crop: 0,
    h: { 'de-DE': 'Deine Daten bleiben bei dir.', 'en-US': 'Your data stays with you.' },
    s: { 'de-DE': 'Kein Internetzugriff, kein Konto, keine Werbung', 'en-US': 'No internet permission, no account, no ads' } },
];
const rawShot = (file, loc) => {
  const en = 'docs/store/screenshots/en/' + file;
  return loc !== 'de-DE' && fs.existsSync(path.join(root, en)) ? en : 'docs/store/screenshots/' + file;
};
const screenshot = (shot, loc) => page(1080, 1920, `
  body { display: flex; flex-direction: column; align-items: center; padding-top: 120px; }
  h1 { margin: 0; font-size: 76px; line-height: 1.1; font-weight: 700; color: #FFF; text-align: center; padding: 0 60px; }
  p { margin: 26px 0 0; font-size: 40px; line-height: 1.3; color: #C9D0DB; text-align: center; padding: 0 90px; }
  .bar { width: 160px; height: 8px; border-radius: 4px; background: ${GRADIENT}; margin: 44px 0 70px; }
  .device { width: 860px; height: 1028px; border-radius: 56px; background: #1A212B; padding: 18px; box-sizing: border-box;
            box-shadow: 0 30px 80px rgba(0,0,0,.6), inset 0 0 0 2px #2A3442; }
  .screen { width: 100%; height: 100%; border-radius: 40px; overflow: hidden; background: #FFF;
            background-image: url(${pngUri(rawShot(shot.file, loc))});
            background-size: 824px auto; background-position: 0 ${-shot.crop * 824 / 1080}px; background-repeat: no-repeat; }`,
  `<h1>${shot.h[loc]}</h1><p>${shot.s[loc]}</p><div class="bar"></div><div class="device"><div class="screen"></div></div>`);

// Social-Banner (Website, Mastodon, LinkedIn, Open Graph)
const social = loc => page(1200, 630, `
  body { display: flex; flex-direction: column; justify-content: center; padding: 0 80px; }
  .row { display: flex; align-items: center; gap: 44px; }
  .main { width: 210px; height: 210px; }
  h1 { margin: 0; font-size: 110px; line-height: 1; letter-spacing: -2px; font-weight: 700; color: #FFF; }
  p { margin: 14px 0 0; font-size: 32px; color: #C9D0DB; white-space: nowrap; }
  .plugins { display: flex; gap: 28px; margin-top: 54px; align-items: center; }
  .plugins img { width: 84px; height: 84px; }
  .plugins span { font-size: 28px; color: #C9D0DB; margin-right: 18px; }
  .plugins .lbl { font-size: 22px; color: #98A2B3; letter-spacing: 1px; margin-right: 8px; }`,
  `<div class="row"><img class="main" src="${svgUri('docs/logo/zboard-logo.svg')}">
     <div><h1>z<span class="grad">Board</span></h1>
     <p>${loc === 'de-DE' ? 'Die freie Android-Tastatur – offline &amp; Open Source.' : 'The open source Android keyboard – offline, no cloud.'}</p></div></div>
   <div class="plugins"><span class="lbl">PLUGINS</span>
     <img src="${svgUri('docs/logo/plugin-deepl.svg')}"><span>DeepL</span>
     <img src="${svgUri('docs/logo/plugin-pen.svg')}"><span>Pen</span>
     <img src="${svgUri('docs/logo/plugin-sync.svg')}"><span>Sync</span></div>`);

const iconPage = (svgPath, size) => `<!doctype html><html><body style="margin:0;background:transparent">
  <img src="${svgUri(svgPath)}" style="width:${size}px;height:${size}px;display:block"></body></html>`;

(async () => {
  const browser = await chromium.launch();
  const tab = await browser.newPage();
  const shoot = async (html, w, h, out, transparent = false) => {
    mkdir(path.dirname(out));
    await tab.setViewportSize({ width: w, height: h });
    await tab.setContent(html, { waitUntil: 'load' });
    await tab.screenshot({ path: out, clip: { x: 0, y: 0, width: w, height: h }, omitBackground: transparent });
    console.log(path.relative(root, out));
  };
  const assets = path.join(root, 'docs', 'store', 'assets');

  for (const app of APPS) {
    for (const loc of LOCALES) {
      const img = path.join(root, app.dir, 'fastlane', 'metadata', 'android', loc, 'images');
      await shoot(iconPage(app.icon, 512), 512, 512, path.join(img, 'icon.png'), true);
      await shoot(feature(app, loc), 1024, 500, path.join(img, 'featureGraphic.png'));
    }
    // Icons in Store-Größen: 512 (Play, Samsung, Amazon groß), 216 (Huawei), 114 (Amazon klein)
    for (const size of [512, 216, 114])
      await shoot(iconPage(app.icon, size), size, size, path.join(assets, `${app.key}-icon-${size}.png`), true);
  }
  for (const loc of LOCALES) {
    const dir = path.join(root, 'fastlane', 'metadata', 'android', loc, 'images', 'phoneScreenshots');
    for (const [i, shot] of SHOTS.entries())
      await shoot(screenshot(shot, loc), 1080, 1920, path.join(dir, `${i + 1}.png`));
    await shoot(social(loc), 1200, 630, path.join(assets, `social-${loc.slice(0, 2)}.png`));
  }
  await browser.close();
})();
