/* payment-ui.js: giao diện bước "Choose how to pay" hiện đại hơn.
 * Chỉ TRANG TRÍ các phần tử có sẵn (.pm .opt, input[name=pay], .pd[data-m]) nên logic chọn phương thức trong app.js giữ nguyên.
 * Thêm: biểu tượng cho từng phương thức, thẻ tín dụng xem trước theo thời gian thực, thanh 4 kỳ trả góp, bấm để sao chép thông tin chuyển khoản. */
(function () {
  'use strict';
  var root = document.getElementById('checkout'); if (!root) return;
  var pm = root.querySelector('.pm'); if (!pm || pm.getAttribute('data-ui')) return;
  pm.setAttribute('data-ui', '1');

  var vi = function () { try { var l = localStorage.getItem('tdev-lang'); return l ? l === 'vi' : /^vi/i.test(navigator.language || ''); } catch (e) { return false; } };
  var svg = function (p) { return '<svg viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + p + '</svg>'; };
  var IC = {
    card: svg('<rect x="2.5" y="5" width="19" height="14" rx="3"/><path d="M2.5 10h19M6.5 15h4"/>'),
    paypal: svg('<path d="M7 20l2-13h5.2a3.8 3.8 0 010 7.6H11"/><path d="M4.5 20l2-12.5"/>'),
    apple: svg('<rect x="6" y="2.5" width="12" height="19" rx="3"/><path d="M10 18.5h4M9.5 8.5l1.8 1.8 3.2-3.6"/>'),
    google: svg('<rect x="6" y="2.5" width="12" height="19" rx="3"/><circle cx="12" cy="11" r="3"/><path d="M10 18.5h4"/>'),
    qr: svg('<rect x="3.5" y="3.5" width="7" height="7" rx="1.5"/><rect x="13.5" y="3.5" width="7" height="7" rx="1.5"/><rect x="3.5" y="13.5" width="7" height="7" rx="1.5"/><path d="M14 14h2.5v2.5H14zM19 14v6.5M14 19.5h2.5"/>'),
    bank: svg('<path d="M3 9.5L12 4l9 5.5M5 10v8M9.7 10v8M14.3 10v8M19 10v8M3 20.5h18"/>'),
    bnpl: svg('<rect x="3" y="4.5" width="18" height="16" rx="3"/><path d="M3 9.5h18M8 3v3M16 3v3M8 14h2M14 14h2"/>'),
    net30: svg('<path d="M6.5 3h8l4 4v14h-12z"/><path d="M14 3v4.5h4.5M9.5 12.5h5M9.5 16h5"/>'),
    cod: svg('<path d="M2.5 6.5h12v10h-12zM14.5 10h4l3 3v3.5h-7"/><circle cx="7" cy="17.5" r="1.8"/><circle cx="17.5" cy="17.5" r="1.8"/>')
  };

  /* ---- 1) trang trí từng phương thức ---- */
  pm.querySelectorAll('.opt').forEach(function (opt) {
    var inp = opt.querySelector('input[data-m]'); if (!inp) return;
    var m = inp.getAttribute('data-m');
    opt.setAttribute('data-m', m);
    var tx = document.createElement('div'); tx.className = 'po-tx';
    while (opt.firstChild) tx.appendChild(opt.firstChild);
    var ic = document.createElement('span'); ic.className = 'po-ic'; ic.innerHTML = IC[m] || IC.card;
    var rd = document.createElement('span'); rd.className = 'po-rd'; rd.setAttribute('aria-hidden', 'true');
    opt.appendChild(ic); opt.appendChild(tx); opt.appendChild(rd);
    if (m === 'card') {
      var br = document.createElement('div'); br.className = 'po-brands'; br.setAttribute('data-notr', '');
      br.innerHTML = '<i>VISA</i><i>Mastercard</i><i>AMEX</i>'; tx.appendChild(br);
    }
  });
  var chk = function () { pm.querySelectorAll('.opt').forEach(function (o) { var i = o.querySelector('input'); if (i) o.classList.toggle('on', i.checked); }); };
  chk();

  /* ---- 2) thẻ xem trước ---- */
  var cardPd = root.querySelector('.pd[data-m="card"]');
  var ch = document.getElementById('ch'), cn = document.getElementById('cn'), ce = document.getElementById('ce');
  if (cardPd && ch && cn && ce) {
    var prev = document.createElement('div'); prev.className = 'cc-prev'; prev.setAttribute('data-notr', '');
    prev.innerHTML = '<div class="cc-top"><span class="cc-chip"></span><b class="cc-brand">CARD</b></div>' +
      '<div class="cc-num">•••• •••• •••• ••••</div>' +
      '<div class="cc-row"><div><small class="cc-l1"></small><b class="cc-name"></b></div><div><small class="cc-l2"></small><b class="cc-exp">MM/YY</b></div></div>';
    cardPd.insertBefore(prev, cardPd.firstChild);
    var $n = prev.querySelector('.cc-num'), $name = prev.querySelector('.cc-name'), $exp = prev.querySelector('.cc-exp'), $b = prev.querySelector('.cc-brand');
    var paint = function () {
      var d = (cn.value || '').replace(/\D/g, '').slice(0, 19);
      var amex = /^3[47]/.test(d), b = /^4/.test(d) ? 'VISA' : /^(5[1-5]|2(2[2-9]|[3-6]\d|7[01]|720))/.test(d) ? 'MASTERCARD' : amex ? 'AMEX' : 'CARD';
      var mask = (d + (amex ? '•'.repeat(15) : '•'.repeat(16))).slice(0, amex ? 15 : 16), out;
      out = amex ? [mask.slice(0, 4), mask.slice(4, 10), mask.slice(10, 15)].join(' ') : mask.match(/.{1,4}/g).join(' ');
      $n.textContent = out; $b.textContent = b; prev.setAttribute('data-brand', b.toLowerCase());
      $name.textContent = (ch.value || '').trim().toUpperCase() || (vi() ? 'TÊN CHỦ THẺ' : 'CARDHOLDER NAME');
      $exp.textContent = (ce.value || '').replace(/\s/g, '') || 'MM/YY';
      prev.querySelector('.cc-l1').textContent = vi() ? 'CHỦ THẺ' : 'CARDHOLDER';
      prev.querySelector('.cc-l2').textContent = vi() ? 'HẾT HẠN' : 'EXPIRES';
    };
    ['input', 'change', 'keyup'].forEach(function (ev) { [ch, cn, ce].forEach(function (el) { el.addEventListener(ev, paint); }); });
    document.addEventListener('tdev-lang', paint); paint();
    [cn, ce].forEach(function (el) { el.addEventListener('focus', function () { prev.classList.add('act'); }); el.addEventListener('blur', function () { prev.classList.remove('act'); }); });
  }

  /* ---- 3) trả góp: thanh 4 kỳ dựng từ bảng #inst của app.js ---- */
  var inst = document.getElementById('inst');
  if (inst) {
    var bar = document.createElement('div'); bar.className = 'inst-bar'; bar.setAttribute('data-notr', '');
    var tw = inst.closest('.tw'); if (tw && tw.parentNode) tw.parentNode.insertBefore(bar, tw);
    var draw = function () {
      var rows = inst.querySelectorAll('tr'), h = '';
      for (var i = 1; i < rows.length; i++) {
        var td = rows[i].querySelectorAll('td'); if (td.length < 3) continue;
        h += '<div class="inst-s' + (i === 1 ? ' now' : '') + '"><span class="inst-n">' + i + '</span><b>' + td[2].textContent + '</b><small>' + td[1].textContent + '</small></div>';
      }
      if (bar.getAttribute('data-h') !== h) { bar.setAttribute('data-h', h); bar.innerHTML = h; }
    };
    new MutationObserver(draw).observe(inst, { childList: true, subtree: true, characterData: true }); draw();
  }

  /* ---- 4) chuyển khoản: bấm vào giá trị để sao chép ---- */
  root.addEventListener('click', function (e) {
    var dd = e.target.closest && e.target.closest('.pd[data-m="bank"] .sp2 dd'); if (!dd) return;
    var v = dd.textContent.trim(); if (!v) return;
    var done = function () { dd.classList.add('copied'); setTimeout(function () { dd.classList.remove('copied'); }, 1200);
      try { window.TDEV_API && window.TDEV_API.toast && window.TDEV_API.toast(vi() ? 'Đã sao chép' : 'Copied'); } catch (x) { } };
    if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(v).then(done, done); else done();
  });
  var dds = root.querySelectorAll('.pd[data-m="bank"] .sp2 dd');
  dds.forEach(function (d) { d.setAttribute('tabindex', '0'); d.setAttribute('role', 'button'); d.setAttribute('title', vi() ? 'Bấm để sao chép' : 'Click to copy'); });
})();
