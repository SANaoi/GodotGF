// Small offline-fetch helper.
// .NET/PowerShell TLS is broken on this machine (schannel credential error),
// but Node's OpenSSL stack works, so downloads go through Node.
//
// usage: node tools/fetch.mjs <url> <outputPath>
import { mkdir, writeFile, stat } from 'node:fs/promises';
import { dirname } from 'node:path';

const [, , url, out] = process.argv;
if (!url || !out) {
  console.error('usage: node tools/fetch.mjs <url> <outputPath>');
  process.exit(2);
}
try {
  const s = await stat(out);
  if (s.size > 0) {
    console.log(`skip ${out} (${s.size} bytes)`);
    process.exit(0);
  }
} catch { /* not present */ }

const res = await fetch(url, { redirect: 'follow' });
if (!res.ok) {
  console.error(`FAIL ${res.status} ${url}`);
  process.exit(1);
}
const buf = Buffer.from(await res.arrayBuffer());
await mkdir(dirname(out), { recursive: true });
await writeFile(out, buf);
console.log(`ok ${out} (${buf.length} bytes)`);
