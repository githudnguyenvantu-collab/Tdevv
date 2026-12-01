/* order-success.js: màn hình "Đặt hàng thành công" sinh động (vòng tròn tích xanh, pháo giấy, mốc tiến trình, tóm tắt đơn).
 * Không sửa logic đặt hàng của app.js: chỉ chờ bước 4 hiện ra rồi dựng giao diện từ chính chữ app.js đã ghi trong .conf. */
(function () {
  'use strict';
  var root = document.getElementById('checkout'); if (!root) return;
  var s4 = root.querySelector('[data-step="4"]'); if (!s4) return;

  var vi = function () { try { var l = localStorage.getItem('tdev-lang'); return l ? l === 'vi' : /^vi/i.test(navigator.language || ''); } catch (e) { return false; } };
  var L = function (en, v) { return vi() ? v : en; };
  var esc = function (x) { return String(x == null ? '' : x).replace(/[&<>"]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]; }); };
  var visible = function () { return s4.style.display !== 'none' && s4.offsetParent !== null; };
  var lastSig = '', burstDone = false;

  function readOrder() {
    var h2 = s4.querySelector('.conf h2'), conf = s4.querySelector('[data-b="conf"]'), cfx = s4.querySelector('#cfx'), mail = s4.querySelector('.conf small');
    var parts = (conf ? conf.textContent : '').split('·').map(function (p) { return p.trim(); });
    // Các dòng sản phẩm lấy từ bảng ở bước 3 (giỏ đã được xóa sau khi đặt)
    var rows = [];
    root.querySelectorAll('[data-step="3"] table tr').forEach(function (tr, i) {
      var td = tr.querySelectorAll('td'); if (td.length >= 3) rows.push({ n: td[0].textContent.trim(), q: td[1].textContent.trim(), p: td[2].textContent.trim() });
    });
    var ship = root.querySelector('[data-step="3"] .ln p.m');
    return {
      title: h2 ? h2.textContent.trim() : L('Nice choice. Your order is in!', 'Đặt hàng thành công!'),
      ref: parts[0] || '', total: parts[1] || '', status: parts[2] || '', eta: parts.slice(3).join(' · '),
      pay: cfx ? cfx.innerHTML : '', mail: mail ? mail.textContent.trim() : '', rows: rows, ship: ship ? ship.innerHTML : ''
    };
  }

  function isPaid(st) { return /paid|đã thanh toán|processing|đang xử lý|received|đã nhận/i.test(st); }

  function build(o) {
    var paid = isPaid(o.status);
    var steps = [
      [L('Order placed', 'Đã đặt hàng'), 'i-check', 'done'],
      [L('Payment', 'Thanh toán'), 'i-bag', paid ? 'done' : 'now'],
      [L('Packing', 'Đóng gói'), 'i-box', paid ? 'now' : ''],
      [L('On the way', 'Vận chuyển'), 'i-truck', ''],
      [L('Delivered', 'Đã giao'), 'i-home', '']
    ];
    var tl = steps.map(function (s) {
      return '<li class="' + s[2] + '"><span class="ok-dot"><svg class="i"><use href="#' + s[1] + '"/></svg></span><b>' + esc(s[0]) + '</b></li>';
    }).join('');
    var items = o.rows.length ? '<div class="ok-card"><h3>' + L('Your items', 'Sản phẩm của bạn') + '</h3><ul class="ok-items">' + o.rows.map(function (r) {
      return '<li><span class="ok-qty">×' + esc(r.q) + '</span><b>' + esc(r.n) + '</b><span class="ok-pr">' + esc(r.p) + '</span></li>';
    }).join('') + '</ul></div>' : '';
    var confetti = ''; for (var i = 0; i < 34; i++) confetti += '<i style="--x:' + (Math.random() * 100).toFixed(1) + '%;--d:' + (Math.random() * .6).toFixed(2) + 's;--r:' + Math.floor(Math.random() * 360) + 'deg;--c:' + i % 5 + '"></i>';
    return '' +
      '<div class="ok-hero" data-notr>' +
        '<div class="ok-confetti" aria-hidden="true">' + confetti + '</div>' +
        '<div class="ok-ring"><svg viewBox="0 0 52 52"><circle class="ok-c" cx="26" cy="26" r="23"/><path class="ok-t" d="M15 27l8 8 14-16"/></svg></div>' +
        '<h2>' + esc(o.title) + '</h2>' +
        '<p class="ok-sub">' + L('We’ve received your order and we’re getting it ready.', 'Chúng tôi đã nhận đơn và đang chuẩn bị hàng cho bạn.') + '</p>' +
        '<button type="button" class="ok-ref" data-ok-copy="' + esc(o.ref) + '" title="' + L('Copy order code', 'Sao chép mã đơn') + '"><span>' + L('Order code', 'Mã đơn') + '</span><b>' + esc(o.ref) + '</b><svg class="i"><use href="#i-file"/></svg></button>' +
      '</div>' +
      '<div class="ok-tiles" data-notr>' +
        '<div class="ok-tile"><span class="ib"><svg class="i"><use href="#i-bag"/></svg></span><small class="m">' + L('Total', 'Tổng cộng') + '</small><b>' + esc(o.total) + '</b></div>' +
        '<div class="ok-tile"><span class="ib t2c"><svg class="i"><use href="#i-shield"/></svg></span><small class="m">' + L('Payment', 'Thanh toán') + '</small><b>' + esc(o.status) + '</b></div>' +
        '<div class="ok-tile"><span class="ib t3c"><svg class="i"><use href="#i-truck"/></svg></span><small class="m">' + L('Delivery', 'Giao hàng') + '</small><b>' + esc(o.eta.replace(/^(Arrives|Dự kiến giao)\s*/i, '')) + '</b></div>' +
      '</div>' +
      '<ol class="ok-tl" data-notr>' + tl + '</ol>' +
      '<div class="ok-grid">' + items +
        '<div class="ok-card"><h3>' + L('Payment details', 'Chi tiết thanh toán') + '</h3><p class="m">' + o.pay + '</p>' +
        (o.ship ? '<h3 style="margin-top:14px">' + L('Deliver to', 'Giao đến') + '</h3><p class="m">' + o.ship + '</p>' : '') +
        (o.mail ? '<p class="ok-mail"><svg class="i"><use href="#i-mail"/></svg>' + esc(o.mail) + '</p>' : '') + '</div>' +
      '</div>' +
      '<div class="ok-acts">' +
        '<a class="bt" href="/Account?view=orders' + (o.ref ? '#' + encodeURIComponent(o.ref) : '') + '">' + L('View my orders', 'Xem đơn hàng của tôi') + ' <svg class="i"><use href="#i-arrow"/></svg></a>' +
        '<a class="bo" href="/Shop">' + L('Continue shopping', 'Tiếp tục mua sắm') + '</a>' +
        '<a class="bo" href="/Home/Support">' + L('Need help?', 'Cần hỗ trợ?') + '</a>' +
      '</div>';
  }

  function render() {
    if (!visible()) { root.classList.remove('ok-on'); return; }
    var o = readOrder(); if (!o.ref) return;               // chờ app.js ghi xong mã đơn
    var sig = JSON.stringify(o) + vi();
    root.classList.add('ok-on');
    if (sig === lastSig) return;
    lastSig = sig;
    var box = s4.querySelector('.ok-wrap');
    if (!box) { box = document.createElement('div'); box.className = 'ok-wrap'; s4.insertBefore(box, s4.firstChild); }
    box.innerHTML = build(o);
    if (!burstDone) { burstDone = true; box.classList.add('ok-play'); try { window.scrollTo({ top: 0, behavior: 'smooth' }); } catch (e) { } }
  }

  var t; var sched = function () { clearTimeout(t); t = setTimeout(render, 60); };
  new MutationObserver(sched).observe(s4, { attributes: true, attributeFilter: ['style'], childList: true, subtree: true, characterData: true });
  document.addEventListener('tdev-lang', function () { lastSig = ''; sched(); });
  document.addEventListener('click', function (e) {
    var b = e.target.closest && e.target.closest('[data-ok-copy]'); if (!b) return;
    var v = b.getAttribute('data-ok-copy'), done = function () { b.classList.add('copied'); setTimeout(function () { b.classList.remove('copied'); }, 1400); };
    if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(v).then(done, done); else done();
  });
  render();
})();
