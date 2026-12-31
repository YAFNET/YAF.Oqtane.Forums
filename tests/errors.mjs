// Lists the errors in the log of Oqtane: node tests/errors.mjs
// Oqtane answers an unhandled exception with an empty 200 response, the error is only in this table.
import { DatabaseSync } from 'node:sqlite';
import { fileURLToPath } from 'node:url';

const db = new DatabaseSync(fileURLToPath(new URL('../samples/YAF.Oqtane.TestSite/Data/Oqtane.db', import.meta.url)), { readOnly: true });
const rows = db.prepare("select Url, Message, Exception from Log where Level in ('Error', 'Critical')").all();
const groups = new Map();

for (const row of rows) {
    const key = row.Message.slice(0, 400);
    const group = groups.get(key) ?? { count: 0, url: row.Url, trace: row.Exception ?? '' };
    group.count++;
    groups.set(key, group);
}

for (const [message, { count, url, trace }] of groups) {
    console.log(`${count}x ${url}\n   ${message}`);
    console.log(trace.split('\n').filter(l => l.includes(' at ')).slice(0, 5).map(l => '   ' + l.trim().slice(0, 200)).join('\n'));
}

console.log(`${rows.length} errors`);
process.exit(rows.length ? 1 : 0);
