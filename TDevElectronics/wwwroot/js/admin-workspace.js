/* admin-workspace.js: hỗ trợ tách khu admin thành Vận hành và Xưởng giao diện.
 * - Liên kết cũ dạng /Admin/Settings#banner, #homeprods, #chatbot-settings, #edit-pages chuyển sang trang riêng tương ứng.
 * - Mục "Notification settings" trong chuông thông báo dẫn tới Tùy chọn quản trị (Console settings). */
(function () {
  'use strict';
  var MAP = { '#banner': '/Admin/Settings/Banner', '#homeprods': '/Admin/Settings/Homepage', '#chatbot-settings': '/Admin/Settings/Chatbot', '#edit-pages': '/Admin/Settings/Pages' };
  var p = location.pathname.replace(/\/+$/, '').toLowerCase();
  if ((p === '/admin/settings' || p === '/admin/settings/index') && MAP[location.hash]) { location.replace(MAP[location.hash]); return; }
  document.addEventListener('click', function (e) {
    var a = e.target.closest && e.target.closest('.bell-s'); if (!a) return;
    e.preventDefault(); e.stopPropagation(); location.href = '/Admin/Settings/Console';
  }, true);
})();
