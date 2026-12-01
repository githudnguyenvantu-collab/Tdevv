/* account.js: Phần việc D (khu tài khoản khách hàng), giai đoạn 1.
 *
 * app.js (từ template) vẫn dựng các tab Overview, Wishlist, Profile và trang Settings.
 * File này chỉ lo phần của trang Account/Orders (hộp thoại hủy đơn có lý do):
 *   1. Chỉ cho mở một hộp "Hủy" cùng lúc.
 *   2. Chọn lý do "Khác" thì ô Chi tiết bắt buộc, tối thiểu 5 ký tự (server kiểm tra lại trong CancelRequestViewModel).
 *   3. Báo lỗi ngay dưới ô, chặn gửi khi chưa hợp lệ, chặn bấm gửi hai lần.
 * Mọi chữ hiển thị đều dùng textContent. Bỏ file này thì form vẫn gửi được, server vẫn kiểm tra.
 */
(function () {
  'use strict';

  var MIN_DETAIL = 5;
  var OTHER = 'Khác';

  function showError(field, msg) {
    var box = field.parentNode.querySelector('.ac-err');
    if (!msg) { if (box) box.remove(); field.removeAttribute('aria-invalid'); return; }
    if (!box) {
      box = document.createElement('small');
      box.className = 'ac-err';
      box.setAttribute('role', 'alert');
      box.style.cssText = 'display:block;color:#ef4444;margin-top:4px';
      field.parentNode.appendChild(box);
    }
    box.textContent = msg;
    field.setAttribute('aria-invalid', 'true');
  }

  function initCancelForms() {
    var boxes = document.querySelectorAll('#acc-orders details');
    if (!boxes.length) return;

    // 1. chỉ mở một hộp hủy cùng lúc
    boxes.forEach(function (d) {
      d.addEventListener('toggle', function () {
        if (!d.open) return;
        boxes.forEach(function (o) { if (o !== d) o.open = false; });
      });
    });

    // 2, 3. kiểm tra từng form
    document.querySelectorAll('#acc-orders form[action$="CancelRequest"]').forEach(function (f) {
      var reason = f.querySelector('[name="Reason"]');
      var detail = f.querySelector('[name="Detail"]');
      var btn = f.querySelector('button[type="submit"]');
      if (!reason || !detail) return;

      function syncRequired() {
        var other = reason.value === OTHER;
        detail.required = other;
        detail.minLength = other ? MIN_DETAIL : 0;
        if (!other) showError(detail, '');
      }
      reason.addEventListener('change', function () { showError(reason, ''); syncRequired(); });
      detail.addEventListener('input', function () { if (detail.value.trim().length >= MIN_DETAIL) showError(detail, ''); });
      syncRequired();

      f.addEventListener('submit', function (e) {
        var ok = true;
        if (!reason.value) { showError(reason, 'Hãy chọn lý do hủy.'); ok = false; }
        if (reason.value === OTHER && detail.value.trim().length < MIN_DETAIL) {
          showError(detail, 'Hãy ghi rõ lý do (ít nhất ' + MIN_DETAIL + ' ký tự).');
          ok = false;
        }
        if (!ok) { e.preventDefault(); return; }
        if (btn) { btn.disabled = true; btn.textContent = 'Đang gửi…'; }
      });
    });
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', initCancelForms);
  else initCancelForms();
})();

/* ---------- Profile & addresses: lưu địa chỉ giao hàng mặc định (thanh toán tự điền) + số yêu thích thật ---------- */
(function () {
  'use strict';
  function $(s, r) { return (r || document).querySelector(s); }
  function toast(m) { if (window.TDEV_API && TDEV_API.toast) TDEV_API.toast(m); }
  function readJson(k) { try { return JSON.parse(localStorage.getItem(k) || 'null'); } catch (e) { return null; } }

  // Số "Saved favorites" lấy từ danh sách yêu thích thật của người dùng này, không phải số mẫu
  function wlCount() {
    var el = $('[data-wl-count]'); if (!el) return;
    var w = readJson('tdev-wl'), n = 0;
    if (Array.isArray(w)) n = w.length; else if (w && typeof w === 'object') n = Object.keys(w).filter(function (k) { return w[k]; }).length;
    el.textContent = n;
  }

  function summary(a) {
    var box = $('#acc-addr-sum'); if (!box) return;
    if (!a || !a.l1) { box.hidden = true; box.textContent = ''; return; }
    var parts = [a.n + (a.co ? ' · ' + a.co : ''), [a.l1, a.l2, a.w, a.d, a.c, a.r, a.p].filter(Boolean).join(', '), a.ph].filter(Boolean);
    box.innerHTML = ''; parts.forEach(function (t, i) { if (i) box.appendChild(document.createElement('br')); box.appendChild(document.createTextNode(t)); });
    box.hidden = false;
  }

  function seedFields() {
    var a = readJson('tdev-shipaddr'); if (!a) return;
    [['ad-n', 'n'], ['ad-co', 'co'], ['ad-e', 'e'], ['ad-ph', 'ph']].forEach(function (p) {
      var i = document.getElementById(p[0]); if (i && a[p[1]]) i.value = a[p[1]];
    });
    summary(a);
  }

  function showErr(msg) { var e = $('#acc-addr-er'); if (!e) return; e.textContent = msg || ''; e.hidden = !msg; }

  function save(btn) {
    showErr('');
    if (!window.TDEV_ADDR || !TDEV_ADDR.validate()) return;       // app.js báo lỗi ngay dưới từng ô
    var a = TDEV_ADDR.get(); btn.disabled = true;
    fetch('/Account/SaveProfile', {
      method: 'POST', credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': window.TDEV_CSRF || '' },
      body: JSON.stringify({ company: a.co, phone: a.ph, address: a })
    }).then(function (r) { return r.json().catch(function () { return null; }).then(function (j) { return { ok: r.ok, j: j }; }); })
      .then(function (res) {
        btn.disabled = false;
        if (res.ok && res.j && res.j.ok) {
          try {
            localStorage.setItem('tdev-shipaddr', JSON.stringify(res.j.address));
            var u = readJson('tdev-sess'); if (u) { u.company = res.j.address.co || ''; u.phone = res.j.address.ph || ''; localStorage.setItem('tdev-sess', JSON.stringify(u)); }
          } catch (e) { }
          summary(res.j.address);
          toast('Address saved. Checkout will fill it in for you.');
        } else {
          var er = (res.j && res.j.errors) || {}, k = Object.keys(er)[0];
          showErr(k ? er[k] : 'Could not save your address. Please try again.');
        }
      }).catch(function () { btn.disabled = false; showErr('Can’t reach the server. Please try again.'); });
  }

  document.addEventListener('click', function (e) {
    var b = e.target.closest && e.target.closest('[data-acc-saveaddr]');
    if (b) { e.preventDefault(); save(b); }
  });

  // Mục "Saved for a little later": dựng thẻ cho đúng các sản phẩm khách đã lưu (lấy từ #pc-src), chưa lưu gì thì hiện trạng thái trống
  function wlKeys() {
    var w = readJson('tdev-wl');
    if (Array.isArray(w)) return w;
    return w && typeof w === 'object' ? Object.keys(w).filter(function (k) { return w[k]; }) : [];
  }
  function wlSource() {
    var m = {};
    Array.prototype.forEach.call(document.querySelectorAll('#pc-src .pc[data-k]'), function (c) {
      var k = c.getAttribute('data-k'); if (!m[k]) m[k] = c;
    });
    return m;
  }
  function wlCards() {
    var host = document.getElementById('wl-grid'); if (!host) return;
    var src = wlSource(), keys = wlKeys(), shown = 0;
    if (!Object.keys(src).length) return;               // nguồn thẻ chưa sẵn sàng, lần gọi sau sẽ dựng lại
    host.innerHTML = '';
    keys.forEach(function (k) {
      var c = src[k]; if (!c) return;                    // sản phẩm đã bị xóa/ẩn thì bỏ qua
      var n = c.cloneNode(true); n.removeAttribute('style');
      var h = n.querySelector('.hr'); if (h) { h.classList.add('on'); h.setAttribute('role', 'button'); h.setAttribute('aria-label', 'Remove from wishlist'); }
      host.appendChild(n); shown++;
    });
    var box = host.parentNode.querySelector('[data-wl-empty]');
    if (!box) {
      box = document.createElement('div'); box.className = 'wl-empty'; box.setAttribute('data-wl-empty', '');
      box.setAttribute('data-v', 'overview wishlist'); host.parentNode.insertBefore(box, host.nextSibling);
    }
    box.hidden = shown > 0;
    if (!shown) {
      box.innerHTML = '<svg class="i"><use href="#i-heart"/></svg><b>Nothing saved yet</b><p class="m">Tap the heart on any product to keep it here.</p><a class="bt" href="/Shop">Browse products</a>';
    }
    var cnt = $('[data-wl-count]'); if (cnt) cnt.textContent = shown;
    var more = host.parentNode.querySelector('[data-wl-more]');
    if (!more) {
      more = document.createElement('p'); more.className = 'm'; more.setAttribute('data-wl-more', ''); more.setAttribute('data-v', 'overview wishlist');
      host.parentNode.insertBefore(more, box.nextSibling);
    }
    more.innerHTML = '';
    if (shown) { var a = document.createElement('a'); a.href = '/Shop?wl=1'; a.textContent = 'See all ' + shown + ' saved item' + (shown === 1 ? '' : 's'); more.appendChild(a); }
  }

  function init() { wlCount(); wlCards(); seedFields(); [250, 900, 2000].forEach(function (t) { setTimeout(function () { seedFields(); wlCards(); }, t); }); }
  window.addEventListener('pageshow', function () { wlCards(); });
  document.addEventListener('click', function (e) { if (e.target.closest && e.target.closest('#account .hr')) setTimeout(function () { wlCount(); wlCards(); }, 80); });
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init); else init();
})();
