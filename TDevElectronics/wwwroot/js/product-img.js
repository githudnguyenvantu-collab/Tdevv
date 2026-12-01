/* product-img.js: ảnh sản phẩm bằng thẻ <img> (lazy, có width/height và alt) cho các thẻ .ph do app.js dựng
 * (giỏ hàng, thanh toán, sản phẩm liên quan...). Thẻ sản phẩm do server dựng đã có sẵn <img>.
 * - Bản đồ ảnh lấy từ window.TDEV_IMG (ProductSource): khóa sản phẩm -> { u: ảnh, n: tên }.
 * - Bản nhỏ (-thumb) cho hình nhỏ, bản thẻ (-card) trong .pc/.kc/.lrow (thẻ danh mục cũng dùng bản thẻ để không bị mờ); thiếu file thì lùi về ảnh gốc, vẫn lỗi thì gỡ ảnh để hiện lại hình minh họa CSS.
 * - Bỏ qua: gallery trang chi tiết (cần cắt/phóng bằng CSS), banner, ưu đãi, trang admin. */
(function () {
    'use strict';
    var IMG = window.TDEV_IMG || {};
    if (!Object.keys(IMG).length) return;

    var SKIP = '.hs, .deal, .cimg, #product .gal, #product .th, body.adm';
    var VAR = /^(\/(?:uploads|assets\/products|assets\/placeholders)\/[A-Za-z0-9._-]+)\.webp$/;
    var SUFFIX = /-(card|thumb)\.webp$/;
    var has = Object.prototype.hasOwnProperty;

    function variant(u, size) { var m = VAR.exec(u); return m ? m[1] + '-' + size + '.webp' : u; }
    function keyOf(el) {
        var cl = el.classList;
        for (var i = 0; i < cl.length; i++) if (has.call(IMG, cl[i])) return cl[i];
        return null;
    }

    function enhance(el) {
        if (el.__pim || el.classList.contains('has-pim') || el.closest(SKIP)) return;
        var k = keyOf(el); if (!k) return;
        var d = IMG[k]; if (!d || !d.u) return;
        el.__pim = 1;
        var card = !!el.closest('.pc, .kc, .lrow, .cfx, .gi, .c4');
        var im = new Image();
        im.className = 'pim';
        im.alt = d.n || '';
        im.decoding = 'async';
        im.loading = 'lazy';
        im.width = card ? 800 : 240;
        im.height = card ? 615 : 185;
        im.setAttribute('data-full', d.u);
        im.src = variant(d.u, card ? 'card' : 'thumb');
        el.classList.add('has-pim');
        el.insertBefore(im, el.firstChild);
    }

    // Ảnh lỗi: thử bản gốc một lần, vẫn lỗi thì gỡ ảnh (hình minh họa CSS phía dưới hiện lại)
    function fallback(im) {
        var cur = im.getAttribute('src') || '';
        var full = im.getAttribute('data-full') || cur.replace(SUFFIX, '.webp');
        if (!im.getAttribute('data-fb') && full && full !== cur) {
            im.setAttribute('data-fb', '1');
            im.removeAttribute('srcset');
            im.src = full;
            return;
        }
        var p = im.parentNode;
        if (p && p.classList) p.classList.remove('has-pim');
        im.remove();
    }
    document.addEventListener('error', function (e) {
        var im = e.target;
        if (im && im.tagName === 'IMG' && im.classList.contains('pim')) fallback(im);
    }, true);

    function scan(root) {
        if (root.nodeType !== 1) return;
        if (root.classList.contains('ph')) enhance(root);
        var list = root.querySelectorAll ? root.querySelectorAll('.ph') : [];
        for (var i = 0; i < list.length; i++) enhance(list[i]);
    }

    var pending = false, nodes = [];
    new MutationObserver(function (muts) {
        for (var i = 0; i < muts.length; i++) for (var j = 0; j < muts[i].addedNodes.length; j++) nodes.push(muts[i].addedNodes[j]);
        if (pending) return;
        pending = true;
        requestAnimationFrame(function () { pending = false; var n = nodes; nodes = []; n.forEach(scan); });
    }).observe(document.body, { childList: true, subtree: true });

    scan(document.body);
    // Ảnh do server dựng có thể đã lỗi trước khi script này chạy
    var imgs = document.querySelectorAll('img.pim');
    for (var i = 0; i < imgs.length; i++) if (imgs[i].complete && imgs[i].naturalWidth === 0) fallback(imgs[i]);
})();