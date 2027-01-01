// EDX Terminal Arcade rules for the browser (and Node, for tests): the same as the Python package (edx_arcade/rules.py),
// checked against spec/code-vectors.tsv and spec/hilo-vectors.tsv.
(function (root) {
  'use strict';
  var GUESS = { low: 1, high: 6, tries: 3 }, CODE = { length: 4, tries: 10 };
  function randomInt(lo, hi) {
    var span = hi - lo + 1, c = typeof crypto !== 'undefined' ? crypto : (root.msCrypto || null);
    if (!c || !c.getRandomValues || typeof Uint32Array === 'undefined') return lo + Math.floor(Math.random() * span);   // very old browsers
    var limit = Math.floor(0x100000000 / span) * span, a = new Uint32Array(1);
    do { c.getRandomValues(a); } while (a[0] >= limit);
    return lo + (a[0] % span);
  }
  function guessHint(secret, n) {
    if (!(n >= GUESS.low && n <= GUESS.high)) return 'outside';
    return n === secret ? 'win' : n < secret ? 'low' : 'high';
  }
  function hiloCall(current, next, call) {
    if (call !== 'higher' && call !== 'lower') throw new Error("call is 'higher' or 'lower'");
    if (next === current) return 'tie';
    return (next > current) === (call === 'higher') ? 'right' : 'wrong';
  }
  function makeCode(rand) {
    rand = rand || randomInt;
    var digits = '0123456789'.split(''), out = '';
    for (var i = 0; i < CODE.length; i++) out += digits.splice(rand(0, digits.length - 1), 1)[0];
    return out;
  }
  function validCode(t) { return /^[0-9]{4}$/.test(t) && new Set(t).size === 4; }
  function scoreCode(secret, guess) {
    var bulls = 0, common = 0;
    for (var i = 0; i < secret.length; i++) if (secret[i] === guess[i]) bulls++;
    new Set(secret).forEach(function (d) { if (guess.indexOf(d) >= 0) common++; });
    return [bulls, common - bulls];
  }
  var api = { GUESS: GUESS, CODE: CODE, randomInt: randomInt, guessHint: guessHint, hiloCall: hiloCall, makeCode: makeCode, validCode: validCode, scoreCode: scoreCode };
  if (typeof module === 'object' && module.exports) module.exports = api; else root.Arcade = api;
})(this);
