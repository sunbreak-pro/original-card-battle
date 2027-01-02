// node export.cjs <svg の置き場> <png の出力先>。192×192 の透明な PNG にする。暦だけは、止まっているときの灰色も書く。
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
(async () => {
  const [from, to] = process.argv.slice(2);
  fs.mkdirSync(to, { recursive: true });
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 192, height: 192 } });
  for (const f of fs.readdirSync(from).filter(f => f.endsWith('.svg'))) {
    const id = f.slice(0, -4), svg = fs.readFileSync(path.join(from, f), 'utf8');
    for (const grey of id === 'calendar' ? ['', '-grey'] : ['']) {
      await p.setContent(`<body style="margin:0"><div style="width:192px;height:192px;${grey ? 'filter:grayscale(1) contrast(.8) brightness(.95)' : ''}">${svg}</div>`);
      await p.screenshot({ path: path.join(to, id + grey + '.png'), omitBackground: true });
    }
  }
  await b.close();
})();
