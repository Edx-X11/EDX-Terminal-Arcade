// The website's rules against the Python package's: node --test test/*.test.js
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const A = require('../site/static/arcade.js');
const rows = (f) => fs.readFileSync(path.join(__dirname, '..', 'spec', f), 'utf8').split('\n').filter((l) => l && !l.startsWith('#')).map((l) => l.split('\t'));

test('codebreaker scores match Python', () => {
  const v = rows('code-vectors.tsv');
  assert.ok(v.length > 150);
  for (const [s, g, b, c] of v) assert.deepEqual(A.scoreCode(s, g), [Number(b), Number(c)], s + ' ' + g);
});

test('higher or lower matches Python', () => {
  for (const [a, b, call, want] of rows('hilo-vectors.tsv')) assert.equal(A.hiloCall(Number(a), Number(b), call), want);
  assert.throws(() => A.hiloCall(1, 2, 'sideways'));
});

test('codes and guesses', () => {
  for (let i = 0; i < 500; i++) assert.ok(A.validCode(A.makeCode()));
  for (const bad of ['1123', '123', '12345', '12a4', '١٢٣٤', '']) assert.ok(!A.validCode(bad), bad);
  assert.deepEqual([0, 1, 3, 6, 7].map((n) => A.guessHint(3, n)), ['outside', 'low', 'win', 'high', 'outside']);
  for (let i = 0; i < 1000; i++) { const n = A.randomInt(1, 6); assert.ok(n >= 1 && n <= 6); }
});
