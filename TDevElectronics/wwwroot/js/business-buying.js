/* business-buying.js: thanh trượt số lượng (đánh dấu mức giá áp dụng) + hiện dần các khối khi cuộn tới */
(function () {
  'use strict';
  var vi = false;
  try { var l = localStorage.getItem('tdev-lang'); vi = l ? l === 'vi' : /^vi/i.test(navigator.language || ''); } catch (e) { }

  var T = {
    tag: [['Retail', 'Giá bán lẻ'], ['Team pricing', 'Giá đội nhóm'], ['Best rate', 'Giá tốt nhất']],
    note: [
      ['Order 10 or more devices to unlock team pricing.', 'Đặt từ 10 thiết bị để nhận giá đội nhóm.'],
      ['Team pricing applies. It improves again at 25+ devices.', 'Đã áp dụng giá đội nhóm. Từ 25 thiết bị giá còn tốt hơn.'],
      ['You are on our best volume rate, with savings of up to 12%.', 'Bạn đang ở mức giá số lượng tốt nhất, tiết kiệm tới 12%.']
    ],
    dev: ['devices', 'thiết bị']
  };
  function t(pair) { return pair[vi ? 1 : 0]; }

  var range = document.getElementById('bb-range');
  if (range) {
    var n = document.getElementById('bb-n'), tag = document.getElementById('bb-tag'), note = document.getElementById('bb-note');
    var tiers = Array.prototype.slice.call(document.querySelectorAll('.bb-tier'));
    var upd = function () {
      var q = +range.value, k = q >= 25 ? 2 : q >= 10 ? 1 : 0;
      n.textContent = q >= 50 ? '50+' : q;
      tag.textContent = t(T.tag[k]); tag.className = 'tg' + (k === 0 ? ' a' : '');
      note.textContent = t(T.note[k]); note.setAttribute('data-notr', '');
      tiers.forEach(function (el, i) { el.classList.toggle('on', i === k); });
      range.style.setProperty('--fill', ((q - 1) / 49 * 100) + '%');
      var u = n.nextElementSibling; if (u) { u.textContent = t(T.dev); u.setAttribute('data-notr', ''); }
    };
    range.addEventListener('input', upd); document.addEventListener('tdev-lang', function () { try { vi = localStorage.getItem('tdev-lang') === 'vi'; } catch (e) { } upd(); });
    upd();
  }

  var items = document.querySelectorAll('.bb-rv, .bb .b-card, .bb .b-stat, .bb-tier');
  if ('IntersectionObserver' in window && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    items.forEach(function (el) { el.classList.add('bb-pre'); });
    var io = new IntersectionObserver(function (es) {
      es.forEach(function (e) { if (e.isIntersecting) { var el = e.target; el.classList.add('bb-in'); io.unobserve(el); setTimeout(function () { el.classList.remove('bb-pre', 'bb-in'); el.style.transitionDelay = ''; }, 900); } });
    }, { threshold: .15 });
    items.forEach(function (el, i) { el.style.transitionDelay = (i % 3) * 80 + 'ms'; io.observe(el); });
  }
})();
