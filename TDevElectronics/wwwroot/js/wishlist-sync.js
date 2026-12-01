/* wishlist-sync.js: đồng bộ danh sách yêu thích với CSDL cho khách đã đăng nhập.
 * - _SessionBridge ghi danh sách của server vào localStorage 'tdev-wl' (bộ nhớ đệm) trước khi app.js chạy, nên đổi trình duyệt vẫn thấy đủ.
 * - Danh sách cũ trong trình duyệt (khách vãng lai từng bấm tim) được gộp lên server đúng một lần (TDEV_WL_PENDING).
 * - app.js gọi TDEV_WLSYNC.toggle(khóa, bật/tắt) mỗi lần bấm tim. Khách vãng lai không có TDEV_WL_PENDING nên vẫn chỉ dùng localStorage. */
(function () {
  'use strict';
  var pend = window.TDEV_WL_PENDING, isCust = Array.isArray(pend), KEY = 'tdev-wl';
  var vi = function () { try { var l = localStorage.getItem('tdev-lang'); return l ? l === 'vi' : /^vi/i.test(navigator.language || ''); } catch (e) { return false; } };
  var toast = function (m) { try { if (window.TDEV_API && window.TDEV_API.toast) window.TDEV_API.toast(m); } catch (e) { } };
  var post = function (url, body) {
    return fetch(url, { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': window.TDEV_CSRF || '' }, body: JSON.stringify(body) })
      .then(function (r) { return r.ok ? r.json() : null; }).catch(function () { return null; });
  };
  var save = function (keys) { try { localStorage.setItem(KEY, JSON.stringify(keys)); } catch (e) { } };
  var refresh = function (keys) { save(keys); document.dispatchEvent(new CustomEvent('tdev-wl')); };   // app.js nghe sự kiện này để vẽ lại trái tim
  var fetchKeys = function () {
    return fetch('/Wishlist/Data', { credentials: 'same-origin', cache: 'no-store' })
      .then(function (r) { return r.ok ? r.json() : null; }).then(function (j) { return j && j.ok ? j.keys : null; }).catch(function () { return null; });
  };

  window.TDEV_WLSYNC = {
    toggle: function (key, on) {
      if (!isCust || !key) return;
      post('/Wishlist/Set', { key: String(key), on: !!on }).then(function (j) {
        if (j && j.ok) { save(j.keys); return; }
        // Lưu thất bại: lấy lại danh sách thật từ server, vẽ lại và báo cho khách
        fetchKeys().then(function (keys) {
          if (keys) refresh(keys);
          toast(vi() ? 'Không lưu được danh sách yêu thích. Vui lòng thử lại.' : 'Could not save your wishlist. Please try again.');
        });
      });
    }
  };

  if (isCust) {
    var email = ''; try { email = (JSON.parse(localStorage.getItem('tdev-sess')) || {}).email || ''; } catch (e) { }
    var flag = function () { try { localStorage.setItem('tdev-wl-merged', email); } catch (e) { } };
    if (pend.length) post('/Wishlist/Merge', { keys: pend }).then(function (j) { if (j && j.ok) { flag(); refresh(j.keys); } });
    else flag();
  }
})();
