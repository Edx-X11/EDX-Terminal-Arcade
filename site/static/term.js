// EDX Terminal Arcade: a small terminal in the page. A shell that runs commands, and games that take over the
// prompt until they end or Ctrl+C. Rules are in arcade.js; scores are kept in this browser.
(function () {
  'use strict';
  var A = window.Arcade, $ = function (q) { return document.querySelector(q); };
  var out = $('#out'), cmd = $('#cmd'), body = $('#term-body'), promptEl = $('#prompt');
  var SHELL_PROMPT = 'guest@arcade:~$', SCORES = 'edx-arcade-scores', HISTORY = 'edx-arcade-history';
  var game = null, history = load(HISTORY, []), hpos = history.length, started = Date.now();
  var DICE = ['⚀', '⚁', '⚂', '⚃', '⚄', '⚅'];

  function load(k, d) { try { var v = JSON.parse(localStorage.getItem(k)); return v == null ? d : v; } catch (e) { return d; } }
  function save(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); } catch (e) { /* plays, doesn't save */ } }

  // ---------------------------------------------------------------- printing: print('text', 'class') or print([['a','cls'],['b']])
  function print(parts, cls) {
    var line = document.createElement('div');
    if (typeof parts === 'string') parts = [[parts, cls]];
    parts.forEach(function (p) {
      if (p.nodeType) { line.appendChild(p); return; }
      var s = document.createElement('span');
      if (p[1]) s.className = p[1].split(' ').map(function (c) { return 't-' + c; }).join(' ');
      s.textContent = p[0];
      line.appendChild(s);
    });
    out.appendChild(line);
    while (out.childNodes.length > 600) out.removeChild(out.firstChild);
    body.scrollTop = body.scrollHeight;
  }
  function link(text, href) { var a = document.createElement('a'); a.href = href; a.textContent = text; return a; }
  function setPrompt(p) { promptEl.textContent = p; }

  // ---------------------------------------------------------------- scores
  function scores() { return load(SCORES, {}); }
  function best(key, value, lower) {
    var s = scores(), old = s[key];
    if (old == null || (lower ? value < old : value > old)) { s[key] = value; save(SCORES, s); return true; }
    return false;
  }

  // ---------------------------------------------------------------- games: { prompt, line(text) -> true when finished }
  function guessGame() {
    print('*********************************************************', 'rose');
    print([['*', 'rose'], ['              Welcome to EDX\'S                         '], ['*', 'rose']]);
    print([['*', 'rose'], ['                  Terminal Number Game                 '], ['*', 'rose']]);
    print('*********************************************************', 'rose');
    print('You have 3 attempts to guess the correct number between 1 and 6.');
    var secret = A.randomInt(1, 6), attempt = 0;
    return {
      prompt: function () { return 'Attempt ' + (attempt + 1) + ':'; },
      line: function (t) {
        if (!/^\d+$/.test(t)) { print('Invalid input. Please enter a valid number.'); return false; }
        var h = A.guessHint(secret, parseInt(t, 10));
        if (h === 'outside') { print('Please enter a number between 1 and 6.'); return false; }
        attempt++;
        if (h === 'win') { print('Congratulations! You guessed correctly!', 'good'); best('guess_wins', (scores().guess_wins || 0) + 1); return true; }
        if (attempt < 3) { print(h === 'high' ? 'Your guess is too high.' : 'Your guess is too low.'); return false; }
        print('Sorry, you\'ve used all your attempts. The number was ' + secret, 'bad');
        return true;
      }
    };
  }

  function hiloGame() {
    print([['HIGHER OR LOWER', 'rose bold'], [': the die is rolled. Will the next roll be higher or lower? A tie is safe. '], ['q', 'rose'], [' stops.', '']]);
    var current = A.randomInt(1, 6), streak = 0;
    function show() { print([['The die shows ' + DICE[current - 1] + '  ' + current], ['   streak ' + streak, 'dim']]); }
    function end() {
      var record = best('hilo_streak', streak);
      print('Run over: a streak of ' + streak + '.' + (record && streak ? ' A new best!' : ' Best: ' + (scores().hilo_streak || 0) + '.'), record && streak ? 'good' : '');
      return true;
    }
    show();
    return {
      prompt: function () { return '(h)igher or (l)ower?'; },
      line: function (t) {
        t = t.toLowerCase();
        if (t === 'q' || t === 'quit') return end();
        if (['h', 'higher', 'l', 'lower'].indexOf(t) < 0) { print('Type h or l (or q to stop).'); return false; }
        var next = A.randomInt(1, 6), r = A.hiloCall(current, next, t[0] === 'h' ? 'higher' : 'lower');
        print([['Rolled ' + DICE[next - 1] + '  ' + next + ': '], r === 'right' ? ['right!', 'good'] : r === 'tie' ? ['a tie, you\'re safe.', 'dim'] : ['wrong.', 'bad']]);
        if (r === 'right') streak++;
        if (r === 'wrong') return end();
        current = next; show();
        return false;
      },
      cancel: end
    };
  }

  function codeGame() {
    print([['CODEBREAKER', 'rose bold'], [': guess the 4 different digits. '], ['●', 'good'], [' bull: right and in place. '], ['○', 'rose'], [' cow: right but elsewhere. 10 tries.']]);
    var secret = A.makeCode(), tries = 0;
    return {
      prompt: function () { return 'Try ' + (tries + 1) + ':'; },
      line: function (t) {
        if (t === 'q' || t === 'quit') { print('The code was ' + secret + '.', 'bad'); return true; }
        if (!A.validCode(t)) { print('Four different digits, like 4071.'); return false; }
        tries++;
        var s = A.scoreCode(secret, t);
        if (s[0] === 4) { var rec = best('code_tries', tries, true); print('Cracked it in ' + tries + '!' + (rec ? ' A new best!' : ''), 'good'); return true; }
        print([['  ' + t + '  '], ['●'.repeat(s[0]), 'good'], ['○'.repeat(s[1]), 'rose'], ['·'.repeat(4 - s[0] - s[1]), 'dim'],
          ['   ' + s[0] + ' bull' + (s[0] === 1 ? '' : 's') + ', ' + s[1] + ' cow' + (s[1] === 1 ? '' : 's'), 'dim']]);
        if (tries >= A.CODE.tries) { print('Out of tries. The code was ' + secret + '.', 'bad'); return true; }
        return false;
      }
    };
  }

  // ---------------------------------------------------------------- shell commands
  function browserName() {
    var ua = navigator.userAgent;
    var m = /(Firefox|Edg|OPR|Chrome|Safari)\/([\d.]+)/.exec(ua.replace('Edg/', 'Edg/').replace(/Version\/([\d.]+).*Safari/, 'Safari/$1'));
    var names = { Edg: 'Edge', OPR: 'Opera' };
    return m ? (names[m[1]] || m[1]) + ' ' + m[2].split('.')[0] : 'a browser';
  }
  function osName() {
    var p = (navigator.userAgentData && navigator.userAgentData.platform) || navigator.platform || '';
    var ua = navigator.userAgent;
    if (/Android/.test(ua)) return 'Android';
    if (/iPhone|iPad/.test(ua)) return 'iOS';
    if (/Win/.test(p)) return 'Windows';
    if (/Mac/.test(p)) return 'macOS';
    if (/Linux/.test(p)) return /Arch/i.test(ua) ? 'Arch Linux, btw' : 'Linux';
    return p || 'Unknown';
  }
  var MOON = ["      .-''''-.     ", "    .'  .--.  '.   ", "   /   (    )   \\  ", "  ;     '--'     ; ", "  ;   E_DX  ARC  ; ", "   \\            /  ", "    '.        .'   ", "      '-....-'     "];
  function fetchCard() {
    var light = document.documentElement.dataset.theme === 'light' || (!document.documentElement.dataset.theme && matchMedia('(prefers-color-scheme: light)').matches);
    var up = Math.round((Date.now() - started) / 60000);
    var rows = [['guest@arcade', 'rose bold'], ['------------', 'dim'],
      ['OS', osName()], ['Browser', browserName()], ['Screen', screen.width + 'x' + screen.height + (devicePixelRatio > 1 ? ' @' + devicePixelRatio + 'x' : '')],
      ['Language', navigator.language || '?'], ['Time zone', Intl.DateTimeFormat().resolvedOptions().timeZone || '?'],
      ['Theme', light ? 'Rose Dawn' : 'E_DX Rose'], ['Uptime', up < 1 ? 'just arrived' : up + ' min on this page']];
    for (var i = 0; i < Math.max(MOON.length, rows.length + 2); i++) {
      var parts = [[(MOON[i] || ' '.repeat(MOON[0].length)) + '  ', 'rose']], r = rows[i];
      if (r && i < 2) parts.push([r[0], r[1]]);
      else if (r) parts.push([r[0], 'rose'], [': ' + r[1]]);
      else if (i === rows.length + 1) {
        ['#0f080c', '#24131b', '#c46b78', '#e7a3ad', '#f3c1c9', '#8fd6a5', '#78c2c0', '#b9a0f0'].forEach(function (c) {
          var s = document.createElement('span'); s.className = 'swatch'; s.style.background = c; parts.push(s);
        });
      }
      print(parts);
    }
  }
  function progress() {
    var now = new Date(), y = now.getFullYear(), start = new Date(y, 0, 1), days = (new Date(y + 1, 0, 1) - start) / 86400000;
    var day = Math.floor((new Date(y, now.getMonth(), now.getDate()) - start) / 86400000) + 1, pct = Math.round(1000 * day / days) / 10, n = Math.round(30 * day / days);
    print([[y + ': '], ['█'.repeat(n), 'rose'], ['░'.repeat(30 - n), 'dim'], [' ' + pct + '%']]);
    print([['Day ' + day + ' of ' + days + ', ' + (days - day) + ' days left. More at '], link('days.etworks.xyz', 'https://days.etworks.xyz/')]);
  }
  function seed() {
    print('Asking seeds.etworks.xyz for today\'s Minecraft seed…', 'dim');
    fetch('https://seeds.etworks.xyz/api/today.json').then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
      .then(function (j) { print([['Seed of the day (' + j.date + '): '], [j.seed, 'blush bold']]); print([['Make your own at '], link('seeds.etworks.xyz', 'https://seeds.etworks.xyz/')]); })
      .catch(function () { print([['Couldn\'t reach it just now. Try '], link('seeds.etworks.xyz', 'https://seeds.etworks.xyz/'), ['.']], 'bad'); });
  }

  var COMMANDS = {
    help: function () {
      print('EDX Terminal Arcade', 'rose bold');
      [['guess', 'the original: a number from 1 to 6, three attempts'], ['hilo', 'higher or lower with a die, for a streak'],
       ['code', 'codebreaker: four digits, bulls and cows'], ['fetch', 'a card about this computer'], ['scores', 'your bests'],
       ['seed', 'today\'s Minecraft seed from RBI Seedgen'], ['progress', 'how much of the year is done'], ['baa', 'today\'s Daily Baa puzzle'],
       ['theme', 'switch between E_DX Rose and Rose Dawn'], ['clear', 'clear the screen'], ['about', 'what this is']]
        .forEach(function (c) { print([['  ' + c[0].padEnd(9), 'rose'], [c[1]]]); });
    },
    guess: function () { return guessGame(); },
    hilo: function () { return hiloGame(); },
    code: function () { return codeGame(); },
    fetch: fetchCard, baafetch: fetchCard, neofetch: fetchCard, gromfetch: fetchCard,
    scores: function () {
      var s = scores();
      print([['Classic wins: '], [String(s.guess_wins || 0), 'blush'], ['   Best higher-or-lower streak: '], [String(s.hilo_streak || 0), 'blush'], ['   Fewest codebreaker tries: '], [s.code_tries ? String(s.code_tries) : '–', 'blush']]);
    },
    seed: seed, progress: progress,
    baa: function () { print([['A sheep is hiding somewhere from 1 to 100. Find it at '], link('guess.etworks.xyz', 'https://guess.etworks.xyz/')]); },
    theme: function (arg) {
      var btn = document.querySelector('.theme-toggle'), isLight = btn && btn.classList.contains('is-light');
      if ((arg === 'light' && isLight) || (arg === 'dark' && !isLight)) { print('Already ' + (isLight ? 'Rose Dawn' : 'E_DX Rose') + '.'); return; }
      if (btn) btn.click();
      print('Now ' + (isLight ? 'E_DX Rose (dark)' : 'Rose Dawn (light)') + '.');
    },
    clear: function () { out.textContent = ''; },
    about: function () {
      print([['Small number games you play by typing, made by '], link('Maddie/Matta (E_DX)', 'https://maddie.etworks.xyz/'), ['. The same games run in a real terminal: '], link('github.com/Edx-X11/EDX-Terminal-Arcade', 'https://github.com/Edx-X11/EDX-Terminal-Arcade')]);
    },
    whoami: function () { print('guest'); },
    date: function () { print(new Date().toString()); },
    echo: function (arg) { print(arg || ''); },
    ls: function () { print('guess  hilo  code  fetch  scores  seed  progress  baa', 'rose'); },
    sudo: function () { print('guest is not in the sudoers file. Nice try.', 'gold'); },
    exit: function () { print('There\'s no leaving the arcade. Close the tab when you\'re done. Bye for now!'); }
  };
  var NAMES = Object.keys(COMMANDS);

  // ---------------------------------------------------------------- input
  function run(text) {
    var t = text.trim();
    print([[promptEl.textContent + ' ', 'p'], [text, 'cmdline']]);
    if (game) {
      if (game.line(t)) { game = null; setPrompt(SHELL_PROMPT); } else setPrompt(game.prompt());
      return;
    }
    if (!t) return;
    history.push(t); history = history.slice(-100); hpos = history.length; save(HISTORY, history);
    var parts = t.split(/\s+/), name = parts[0].toLowerCase(), arg = parts.slice(1).join(' ');
    if (!COMMANDS[name]) { print(name + ': command not found. Type help.', 'bad'); return; }
    var g = COMMANDS[name](arg);
    if (g && g.line) { game = g; setPrompt(g.prompt()); }
  }
  $('#line').addEventListener('submit', function (e) { e.preventDefault(); var v = cmd.value; cmd.value = ''; run(v); });
  cmd.addEventListener('keydown', function (e) {
    if (e.key === 'c' && e.ctrlKey) {
      e.preventDefault();
      print([[promptEl.textContent + ' ' + cmd.value, 'p'], ['^C', 'dim']]);
      cmd.value = '';
      if (game) { if (game.cancel) game.cancel(); else print('Back to the arcade.', 'dim'); game = null; setPrompt(SHELL_PROMPT); }
    } else if (e.key === 'l' && e.ctrlKey) { e.preventDefault(); out.textContent = ''; }
    else if (e.key === 'ArrowUp' && !game) { e.preventDefault(); if (hpos > 0) cmd.value = history[--hpos]; }
    else if (e.key === 'ArrowDown' && !game) { e.preventDefault(); hpos = Math.min(history.length, hpos + 1); cmd.value = history[hpos] || ''; }
    else if (e.key === 'Tab' && !game && cmd.value) {
      e.preventDefault();
      var m = NAMES.filter(function (n) { return n.indexOf(cmd.value.toLowerCase()) === 0; });
      if (m.length === 1) cmd.value = m[0] + ' ';
      else if (m.length > 1) print(m.join('  '), 'dim');
    }
  });
  body.addEventListener('click', function () { if (!getSelection().toString()) cmd.focus(); });

  print([['Welcome to the '], ['EDX Terminal Arcade', 'rose bold'], ['. Type '], ['help', 'rose'], [' to see the games, or try '], ['guess', 'rose'], ['.']]);
  setPrompt(SHELL_PROMPT);
})();
