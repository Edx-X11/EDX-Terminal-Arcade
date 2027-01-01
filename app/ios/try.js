// Run inside the app on the simulator (app/ios/try.sh): uses the page as a person would and tells the app what
// it found. Every line must start with "ok"; one "NOT" fails the test.
setTimeout(function () {
  var notes = [];
  function need(ok, what) { notes.push((ok ? 'ok ' : 'NOT ') + what); }
  function shown(el) { return !!el && getComputedStyle(el).display !== 'none'; }
  try {
    need(window.__EDX_APP__ === 'ios', 'the page knows it is in the app');
    need(!shown(document.getElementById('app')), 'Get the app is hidden');
    need(getComputedStyle(document.querySelector('header.top')).display === 'flex', 'styles applied');
    try { localStorage.setItem('try', '1'); need(localStorage.getItem('try') === '1', 'it can save'); } catch (e) { need(false, 'it can save: ' + e); }
    need(document.getElementById('out').textContent.indexOf('Welcome') >= 0, 'the terminal greets you');
    document.getElementById('cmd').value = 'help';
    document.getElementById('line').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    need(document.getElementById('out').textContent.indexOf('guess') >= 0, 'help lists the games');
  } catch (e) { notes.push('NOT error: ' + e); }
  window.webkit.messageHandlers.app.postMessage({ result: notes.join('; ') });
}, 3000);
