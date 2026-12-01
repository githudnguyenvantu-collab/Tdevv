/* Hiệu ứng ripple, đốm sáng theo con trỏ + trạng thái "đang gửi" cho form đăng nhập / đăng ký (không dịch chuyển nút) */
(function () {
  'use strict';
  var forms = document.querySelectorAll('.auth-form');
  if (!forms.length) return;
  var reduce = window.matchMedia && matchMedia('(prefers-reduced-motion:reduce)').matches;

  forms.forEach(function (root) {
    if (!reduce) root.addEventListener('pointermove', function (e) {
      var el = e.target.closest && e.target.closest('.rs a, .bo.wd'); if (!el || !root.contains(el)) return;
      var r = el.getBoundingClientRect();
      el.style.setProperty('--mx', (e.clientX - r.left) + 'px'); el.style.setProperty('--my', (e.clientY - r.top) + 'px');
    });
    if (!reduce) {
      root.addEventListener('pointerdown', function (e) {
        var b = e.target.closest && e.target.closest('.bt, .bo.wd');
        if (!b || !root.contains(b)) return;
        var r = b.getBoundingClientRect(), d = Math.max(r.width, r.height) * 2.2;
        var s = document.createElement('span');
        s.className = 'rp';
        s.style.cssText = 'width:' + d + 'px;height:' + d + 'px;left:' + (e.clientX - r.left - d / 2) + 'px;top:' + (e.clientY - r.top - d / 2) + 'px';
        b.appendChild(s);
        setTimeout(function () { if (s.parentNode) s.parentNode.removeChild(s); }, 700);
      });
    }
    root.addEventListener('submit', function (e) {
      var f = e.target, btn = f.querySelector('button[type=submit].bt');
      if (!btn) return;
      /* chờ các handler khác chạy xong; nếu bị chặn (validate lỗi) thì không hiện loading */
      setTimeout(function () { if (!e.defaultPrevented) { btn.classList.add('is-loading'); btn.setAttribute('aria-busy', 'true'); } }, 0);
    });
  });
  window.addEventListener('pageshow', function (e) {
    if (e.persisted) document.querySelectorAll('.bt.is-loading').forEach(function (b) { b.classList.remove('is-loading'); b.removeAttribute('aria-busy'); });
  });
})();
