/* Sửa banner trang chủ NGAY TRÊN GIAO DIỆN WEB (chỉ admin).
   Admin bấm nút "✎ Sửa banner" trên banner -> banner chuyển sang chế độ sửa:
   - bấm vào chữ trên banner (huy hiệu, tiêu đề, mô tả, chữ nút, ghi chú, tiêu đề chú thích) để gõ trực tiếp;
   - ngăn bên phải có đủ các ô còn lại: liên kết nút, màu phủ, ảnh nền, ảnh lớn/nhỏ, thêm/nhân đôi/xóa/đổi thứ tự slide.
   Lưu = gửi về server (POST /Admin/Settings/Sync, key "hero") như trang Settings → Banner; server kiểm tra lại mọi giới hạn
   và chỉ nhận vai trò Admin + mã CSRF. Chưa nạp được hero.js (TDevHero) thì file này không làm gì.
   Phải nạp SAU hero.js. */
(function () {
  'use strict';
  var H = window.TDevHero, hero = document.getElementById('hero');
  if (!H || !hero || !H.slideHtml) return;

  var doc = document, body = doc.body, root = doc.documentElement;
  var VI = (function () {
    try { var s = localStorage.getItem('tdev-lang'); if (s === 'en' || s === 'vi') return s === 'vi'; } catch (e) { }
    return /^vi/i.test(navigator.language || '');
  })();
  var TX = {
    btn: ['✎ Sửa banner', '✎ Edit banner'],
    btnTip: ['Sửa banner ngay trên trang', 'Edit the banner right here'],
    title: ['Đang sửa banner', 'Editing banner'],
    hint: ['Bấm vào chữ trên banner để gõ trực tiếp. Các mục còn lại sửa ở bảng này.', 'Click any text on the banner to type directly. Use this panel for everything else.'],
    slide: ['Slide', 'Slide'], of: ['/', '/'],
    prev: ['Slide trước', 'Previous slide'], next: ['Slide sau', 'Next slide'],
    add: ['＋ Thêm', '＋ Add'], dup: ['Nhân đôi', 'Duplicate'], del: ['Xóa slide', 'Delete slide'],
    left: ['◀ Dời trước', '◀ Move earlier'], right: ['Dời sau ▶', 'Move later ▶'],
    fpill: ['Huy hiệu', 'Badge text'], ftitle: ['Tiêu đề * (xuống dòng để ngắt dòng)', 'Headline * (new line to break it)'],
    ftext: ['Mô tả', 'Description'], fb1t: ['Chữ nút chính', 'Main button text'], fb1l: ['Liên kết nút chính', 'Main button link'],
    fb2t: ['Chữ nút phụ', 'Second button text'], fb2l: ['Liên kết nút phụ', 'Second button link'],
    fnote: ['Chữ nhỏ dưới nút', 'Small text under the buttons'], fct: ['Tiêu đề chú thích', 'Caption title'], fcs: ['Nội dung chú thích', 'Caption text'],
    theme: ['Màu phủ', 'Colour overlay'],
    imgBg: ['Ảnh nền (ảnh lớn phía sau chữ)', 'Background photo (large picture behind the text)'],
    imgI1: ['Ảnh chính (thẻ lớn bên phải)', 'Main picture (large card on the right)'],
    imgI2: ['Ảnh nhỏ (thẻ thứ hai)', 'Small picture (second card)'],
    none: ['Không có', 'None'], own: ['Ảnh của bạn', 'Your own picture'],
    upload: ['Tải ảnh lên (JPG, PNG, WebP)', 'Upload a picture (JPG, PNG, WebP)'],
    rmImg: ['Bỏ ảnh', 'Remove'], rmBg: ['Dùng ảnh mặc định', 'Use default photo'],
    save: ['Lưu banner', 'Save banner'], cancel: ['Hủy', 'Cancel'], reset: ['Khôi phục banner mặc định', 'Restore default banner'],
    min: ['Thu gọn', 'Collapse'], max: ['Mở rộng', 'Expand'],
    saving: ['Đang lưu…', 'Saving…'],
    saved: ['Đã lưu banner.', 'Banner saved.'], resetOk: ['Đã khôi phục banner mặc định.', 'Default banner restored.'],
    eNet: ['Không lưu được. Kiểm tra kết nối rồi thử lại.', 'Could not save. Check your connection and try again.'],
    eTitle: ['Slide {n} cần có tiêu đề.', 'Slide {n} needs a headline.'],
    eLinkNeed: ['Slide {n}: hãy nhập liên kết cho nút (ví dụ shop.html).', 'Slide {n}: enter a link for the button (for example shop.html).'],
    eLinkBad: ['Slide {n}: liên kết không hợp lệ. Dùng trang như shop.html hoặc địa chỉ bắt đầu bằng https://', 'Slide {n}: that link is not valid. Use a page such as shop.html or an address starting with https://'],
    eMax: ['Tối đa {n} slide.', 'You can have up to {n} slides.'],
    eMin: ['Banner cần ít nhất 1 slide.', 'The banner needs at least 1 slide.'],
    eType: ['Chỉ nhận ảnh JPG, PNG hoặc WebP.', 'Please choose a JPG, PNG or WebP image.'],
    eSize: ['Ảnh quá lớn (tối đa 8 MB).', 'That image is too large (max 8 MB).'],
    eRead: ['Không đọc được ảnh này.', 'Could not read this image.'],
    eBig: ['Ảnh vẫn quá nặng sau khi nén. Hãy dùng ảnh nhỏ hơn.', 'The picture is still too large after resizing. Use a smaller one.'],
    cfmCancel: ['Bỏ các thay đổi chưa lưu?', 'Discard unsaved changes?'],
    cfmReset: ['Khôi phục banner mặc định? Các slide bạn đã tạo sẽ bị xóa.', 'Restore the default banner? The slides you made will be removed.'],
    cfmDel: ['Xóa slide này?', 'Delete this slide?'],
    cfmLeave: ['Bạn có thay đổi chưa lưu.', 'You have unsaved changes.']
  };
  var T = function (k, n) { var s = TX[k][VI ? 0 : 1]; return n == null ? s : s.replace('{n}', n); };

  /* ---------- tiện ích ---------- */
  var h = function (tag, cls, txt) { var e = doc.createElement(tag); if (cls) e.className = cls; if (txt != null) e.textContent = txt; return e; };
  var clone = function (o) { return JSON.parse(JSON.stringify(o)); };
  var isAdmin = function () { return !!window.TDEV_PE && window.TDEV_PE.admin === true; };
  var THEMES = ['rgba(10,15,30,.92),rgba(10,15,30,.55)', 'rgba(30,27,75,.95),rgba(59,91,255,.55)', 'rgba(6,40,38,.95),rgba(11,122,100,.55)', 'rgba(40,20,12,.95),rgba(180,83,9,.5)', 'rgba(15,23,42,.95),rgba(47,73,214,.55)'];
  var THEME_NAMES = [['Midnight', 'Midnight'], ['Indigo', 'Indigo'], ['Lục bảo', 'Emerald'], ['Hổ phách', 'Amber'], ['Đại dương', 'Ocean']];
  var PRESETS = [['', 'none'], ['laptop', 'Laptop'], ['phone', VI ? 'Điện thoại' : 'Phone'], ['headphones', VI ? 'Tai nghe' : 'Headphones'], ['airpods', VI ? 'Tai nghe nhét tai' : 'Earbuds'], ['hub', 'USB-C hub'], ['printer', VI ? 'Máy in' : 'Printer'], ['chair', VI ? 'Ghế văn phòng' : 'Office chair']];
  var LINKS = [['shop.html', VI ? 'Sản phẩm' : 'Products'], ['rfq.html', VI ? 'Yêu cầu báo giá' : 'Request a quote'], ['business-buying.html', VI ? 'Mua cho doanh nghiệp' : 'Business buying'], ['about.html', VI ? 'Giới thiệu' : 'About'], ['support.html', VI ? 'Hỗ trợ' : 'Support'],
    ['cat-phones.html', VI ? 'Điện thoại' : 'Phones'], ['cat-laptops.html', 'Laptop'], ['cat-audio.html', VI ? 'Âm thanh' : 'Audio'], ['cat-office-furniture.html', VI ? 'Nội thất văn phòng' : 'Office furniture'], ['cat-printers.html', VI ? 'Máy in' : 'Printers'], ['cat-accessories.html', VI ? 'Phụ kiện' : 'Accessories']];
  var FIELDS = [['pill', 'input', 80, 'fpill'], ['title', 'textarea', 120, 'ftitle'], ['text', 'textarea', 300, 'ftext'],
    ['b1t', 'input', 40, 'fb1t'], ['b1l', 'link', 300, 'fb1l'], ['b2t', 'input', 40, 'fb2t'], ['b2l', 'link', 300, 'fb2l'],
    ['note', 'input', 120, 'fnote'], ['ct', 'input', 60, 'fct'], ['cs', 'input', 80, 'fcs']];
  /* chữ sửa trực tiếp trên banner: [bộ chọn trong slide, trường, cho phép xuống dòng] */
  var INLINE = [['.pill', 'pill', false], ['h1', 'title', true], ['.stx > p', 'text', false], ['.stx a.bt', 'b1t', false], ['.stx a.bw', 'b2t', false], ['.stx small', 'note', false], ['.cap b', 'ct', false]];

  var editing = false, dirty = false, busy = false;
  var L = [], cur = 0, pv = null, dr = null, ref = {}, toastT = 0;

  function toast(m) {
    var t = doc.querySelector('.pe-toast');
    if (!t) { t = h('div', 'pe-toast'); t.setAttribute('data-notr', ''); t.setAttribute('role', 'status'); body.appendChild(t); }
    t.textContent = m; t.classList.add('on'); clearTimeout(toastT); toastT = setTimeout(function () { t.classList.remove('on'); }, 3200);
  }
  function err(m) { if (ref.er) { ref.er.textContent = m || ''; ref.er.hidden = !m; } if (m) toast(m); }
  function mark() { dirty = true; }

  /* ---------- nhận chữ gõ trực tiếp ---------- */
  function readText(el, multi) {
    var t;
    if (multi) { var d = doc.createElement('div'); d.innerHTML = el.innerHTML.replace(/<br\s*\/?>/gi, '\n'); t = d.textContent; }
    else t = el.textContent;
    return t.replace(/\u00a0/g, ' ').replace(multi ? /[\r\t]/g : /[\r\n\t]+/g, ' ');
  }
  function makeEditable(slide, idx) {
    INLINE.forEach(function (m) {
      var el = slide.querySelector(m[0]); if (!el) return;
      /* nút có kèm biểu tượng mũi tên: chỉ phần chữ được sửa, tránh xóa mất biểu tượng */
      if (el.tagName === 'A') {
        var tn = el.firstChild;
        if (!tn || tn.nodeType !== 3) return;
        var sp = h('span', null, tn.nodeValue.trim()); el.replaceChild(sp, tn); if (sp.nextSibling) el.insertBefore(doc.createTextNode(' '), sp.nextSibling); el = sp;
      }
      el.setAttribute('contenteditable', 'true'); el.setAttribute('spellcheck', 'false'); el.setAttribute('data-he-f', m[1]); el.setAttribute('data-he-multi', m[2] ? '1' : '');
      el.setAttribute('data-he-i', idx);
    });
  }

  /* ---------- xem trước ---------- */
  function slideEl(i) { return pv && pv.querySelectorAll('.hsl')[i]; }
  /* bản dùng để vẽ xem trước: nút có chữ thì hiện ngay (liên kết tạm '#', chỉ để xem), không đi theo link thật */
  function pvSlide(sl) { var th = Math.round(+sl.th); return Object.assign({}, sl, { b1l: sl.b1t ? '#' : '', b2l: sl.b2t ? '#' : '', th: th >= 1 && th <= 5 ? th : 1 }); }
  function renderPreview() {
    pv.innerHTML = L.map(function (sl, i) { return H.slideHtml(pvSlide(sl), i); }).join('') +
      '<button type="button" class="hn hp" aria-label="' + T('prev') + '">‹</button><button type="button" class="hn hx2" aria-label="' + T('next') + '">›</button>' +
      '<div class="hdots">' + L.map(function (_, i) { return '<button type="button" class="hdot" data-go="' + i + '" aria-label="' + T('slide') + ' ' + (i + 1) + '"></button>'; }).join('') + '</div>';
    pv.classList.toggle('one', L.length < 2);
    pv.querySelectorAll('.hsl').forEach(function (s, i) { makeEditable(s, i); });
    showCur();
  }
  function showCur() {
    pv.querySelectorAll('.hsl').forEach(function (s, i) { s.classList.toggle('on', i === cur); s.setAttribute('aria-hidden', i === cur ? 'false' : 'true'); });
    pv.querySelectorAll('.hdot').forEach(function (d, i) { d.classList.toggle('on', i === cur); });
  }
  /* chỉ dựng lại slide đang sửa (không làm nháy các slide khác) */
  function refreshSlide() {
    var old = slideEl(cur); if (!old) return;
    var t = doc.createElement('div'); t.innerHTML = H.slideHtml(pvSlide(L[cur]), cur);
    var neu = t.firstChild; neu.classList.add('on'); old.replaceWith(neu); makeEditable(neu, cur);
  }

  /* ---------- ngăn bên phải ---------- */
  function field(label, node) { var l = h('label', 'he-f'); l.appendChild(h('small', null, label)); l.appendChild(node); return l; }
  function btn(txt, cls, fn, tip) { var b = h('button', cls || 'pe-btn', txt); b.type = 'button'; if (tip) b.title = tip; b.addEventListener('click', fn); return b; }

  function imgBox(k, label, withPreset) {
    var box = h('div', 'he-img'), pvw = h('div', 'he-prev'), row = h('div', 'he-irow'), file = h('input'), sel = null;
    file.type = 'file'; file.accept = 'image/jpeg,image/png,image/webp';
    if (withPreset) {
      sel = h('select', 'pe-sel'); sel.setAttribute('aria-label', label);
      PRESETS.forEach(function (p) { var o = h('option', null, p[1] === 'none' ? T('none') : p[1]); o.value = p[0]; sel.appendChild(o); });
      var oc = h('option', null, T('own')); oc.value = '_c'; oc.hidden = true; sel.appendChild(oc);
      sel.addEventListener('change', function () { if (sel.value === '_c') return; L[cur][k] = sel.value; mark(); refreshSlide(); syncImg(k); });
      row.appendChild(sel);
    }
    file.addEventListener('change', function () {
      var f = file.files && file.files[0]; if (!f) return; err('');
      readImg(f, k === 'bg' ? 2400 : 1200, k === 'bg' ? .9 : .9).then(function (d) { L[cur][k] = d; mark(); refreshSlide(); syncImg(k); }, function (m) { err(m); }).then(function () { file.value = ''; });
    });
    row.appendChild(file);
    row.appendChild(btn(withPreset ? T('rmImg') : T('rmBg'), 'pe-btn', function () { L[cur][k] = ''; mark(); refreshSlide(); syncImg(k); }));
    box.appendChild(h('small', 'he-lbl', label)); box.appendChild(pvw); box.appendChild(row);
    ref['img_' + k] = { pv: pvw, sel: sel };
    return box;
  }
  function syncImg(k) {
    var r = ref['img_' + k], v = L[cur][k] || '', u = k === 'bg' ? (v || '/assets/img/hero.jpg') : H.imgUrl(v);
    r.pv.style.backgroundImage = u ? 'url("' + u + '")' : ''; r.pv.classList.toggle('on', !!u);
    if (r.sel) r.sel.value = /^data:/.test(v) ? '_c' : v;
  }

  function buildDrawer() {
    dr = h('aside', 'he-dr'); dr.setAttribute('data-notr', ''); dr.setAttribute('role', 'dialog'); dr.setAttribute('aria-label', T('title'));
    var hd = h('div', 'he-h'); hd.appendChild(h('b', null, T('title')));
    var mn = btn('–', 'he-min', function () { var on = dr.classList.toggle('min'); mn.textContent = on ? '＋' : '–'; mn.title = on ? T('max') : T('min'); }, T('min')); hd.appendChild(mn);
    dr.appendChild(hd);
    var bd = h('div', 'he-b'); dr.appendChild(bd);
    bd.appendChild(h('p', 'he-hint', T('hint')));

    var nav = h('div', 'he-nav');
    nav.appendChild(btn('‹', 'pe-btn he-sq', function () { go(cur - 1); }, T('prev')));
    ref.pos = h('b', 'he-pos'); nav.appendChild(ref.pos);
    nav.appendChild(btn('›', 'pe-btn he-sq', function () { go(cur + 1); }, T('next')));
    bd.appendChild(nav);
    var ops = h('div', 'pe-row');
    ops.appendChild(btn(T('add'), 'pe-btn', addSlide)); ops.appendChild(btn(T('dup'), 'pe-btn', dupSlide)); ops.appendChild(btn(T('del'), 'pe-btn he-rd', delSlide));
    bd.appendChild(ops);
    var mv = h('div', 'pe-row');
    ref.mvl = btn(T('left'), 'pe-btn', function () { moveSlide(-1); }); ref.mvr = btn(T('right'), 'pe-btn', function () { moveSlide(1); });
    mv.appendChild(ref.mvl); mv.appendChild(ref.mvr); bd.appendChild(mv);

    ref.er = h('p', 'er'); ref.er.hidden = true; bd.appendChild(ref.er);

    var dl = h('datalist'); dl.id = 'he-links'; LINKS.forEach(function (p) { var o = h('option'); o.value = p[0]; o.label = p[1]; dl.appendChild(o); }); bd.appendChild(dl);
    ref.f = {};
    FIELDS.forEach(function (d) {
      var k = d[0], el = h(d[1] === 'textarea' ? 'textarea' : 'input');
      if (d[1] === 'textarea') el.rows = k === 'title' ? 2 : 3; else el.type = 'text';
      if (d[1] === 'link') { el.setAttribute('list', 'he-links'); el.placeholder = 'shop.html · /Shop · https://…'; el.autocomplete = 'off'; }
      el.maxLength = d[2];
      el.addEventListener('input', function () { L[cur][k] = el.value; mark(); refreshSlide(); });
      ref.f[k] = el; bd.appendChild(field(T(d[3]), el));
    });
    /* màu phủ */
    var th = h('div', 'he-th'); ref.th = [];
    THEMES.forEach(function (g, i) {
      var b = h('button', 'he-sw'); b.type = 'button'; b.style.background = 'linear-gradient(90deg,' + g + '),#1e293b'; b.title = THEME_NAMES[i][VI ? 0 : 1]; b.setAttribute('aria-label', b.title);
      b.addEventListener('click', function () { L[cur].th = i + 1; mark(); refreshSlide(); syncTheme(); }); th.appendChild(b); ref.th.push(b);
    });
    bd.appendChild(h('small', 'he-lbl', T('theme'))); bd.appendChild(th);
    bd.appendChild(imgBox('bg', T('imgBg'), false)); bd.appendChild(imgBox('i1', T('imgI1'), true)); bd.appendChild(imgBox('i2', T('imgI2'), true));

    var ft = h('div', 'he-ft'), row = h('div', 'pe-row');
    ref.sv = btn(T('save'), 'pe-btn p', save); row.appendChild(ref.sv); row.appendChild(btn(T('cancel'), 'pe-btn', cancel)); ft.appendChild(row);
    ft.appendChild(btn(T('reset'), 'pe-link', resetAll)); dr.appendChild(ft);
    body.appendChild(dr);
  }
  function syncTheme() { ref.th.forEach(function (b, i) { b.classList.toggle('on', i + 1 === (L[cur].th || 1)); }); }
  function syncDrawer() {
    var s = L[cur]; if (!s) return;
    FIELDS.forEach(function (d) { if (doc.activeElement !== ref.f[d[0]]) ref.f[d[0]].value = s[d[0]] || ''; });
    syncTheme(); ['bg', 'i1', 'i2'].forEach(syncImg);
    ref.pos.textContent = T('slide') + ' ' + (cur + 1) + ' ' + T('of') + ' ' + L.length;
    ref.mvl.disabled = cur === 0; ref.mvr.disabled = cur === L.length - 1;
  }

  /* ---------- thao tác slide ---------- */
  function go(i) { i = (i + L.length) % L.length; cur = i; err(''); showCur(); syncDrawer(); }
  function addSlide() { if (L.length >= H.MAX) { err(T('eMax', H.MAX)); return; } L.splice(cur + 1, 0, clone(H.BLANK)); cur++; mark(); renderPreview(); syncDrawer(); }
  function dupSlide() { if (L.length >= H.MAX) { err(T('eMax', H.MAX)); return; } L.splice(cur + 1, 0, clone(L[cur])); cur++; mark(); renderPreview(); syncDrawer(); }
  function delSlide() { if (L.length < 2) { err(T('eMin')); return; } if (!confirm(T('cfmDel'))) return; L.splice(cur, 1); cur = Math.min(cur, L.length - 1); mark(); renderPreview(); syncDrawer(); }
  function moveSlide(d) { var j = cur + d; if (j < 0 || j >= L.length) return; var t = L[cur]; L[cur] = L[j]; L[j] = t; cur = j; mark(); renderPreview(); syncDrawer(); }

  /* ---------- ảnh tải lên: thu nhỏ, nén JPEG (server chỉ nhận ảnh nhúng trong khung giới hạn) ---------- */
  function readImg(file, max, q) {
    return new Promise(function (res, rej) {
      if (!/^image\/(jpeg|png|webp)$/.test(file.type)) return rej(T('eType'));
      if (file.size > 8 * 1048576) return rej(T('eSize'));
      var fr = new FileReader(); fr.onerror = function () { rej(T('eRead')); };
      fr.onload = function () {
        var im = new Image(); im.onerror = function () { rej(T('eRead')); };
        im.onload = function () {
          var r = Math.min(1, max / Math.max(im.width, im.height)), w = Math.max(1, Math.round(im.width * r)), hh = Math.max(1, Math.round(im.height * r)),
            cv = doc.createElement('canvas'); cv.width = w; cv.height = hh;
          var cx = cv.getContext('2d'); cx.fillStyle = '#fff'; cx.fillRect(0, 0, w, hh); cx.drawImage(im, 0, 0, w, hh);
          var out = cv.toDataURL('image/jpeg', q);
          for (var k = q; out.length > 3400000 && k > .5; k -= .08) out = cv.toDataURL('image/jpeg', k);
          out.length > 3400000 ? rej(T('eBig')) : res(out);
        };
        im.src = fr.result;
      };
      fr.readAsDataURL(file);
    });
  }

  /* ---------- gửi về server ---------- */
  function post(value) {
    var text = JSON.stringify({ key: 'hero', value: value });
    return fetch('/Admin/Settings/Sync', {
      method: 'POST', credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': window.TDEV_CSRF || '' },
      body: text
    }).then(function (r) { return r.json().catch(function () { return { ok: false }; }); })
      .catch(function () { return { ok: false, message: T('eNet') }; });
  }
  function finish(msg) {
    try { sessionStorage.setItem('tdev-pe-flash', msg); } catch (e) { }
    dirty = false; location.reload();
  }
  function setBusy(v) { busy = v; ref.sv.disabled = v; ref.sv.textContent = v ? T('saving') : T('save'); }
  function save() {
    if (busy) return; err('');
    for (var i = 0; i < L.length; i++) {
      var s = L[i], n = i + 1, bad = null;
      if (!(s.title || '').trim()) bad = T('eTitle', n);
      else [['b1t', 'b1l'], ['b2t', 'b2l']].some(function (p) {
        var t = (s[p[0]] || '').trim(), l = (s[p[1]] || '').trim();
        if (t && !l) { bad = T('eLinkNeed', n); return true; }
        if (l && !H.safeLink(l)) { bad = T('eLinkBad', n); return true; }
        return false;
      });
      if (bad) { go(i); err(bad); return; }
    }
    var out = L.map(function (s) {
      var c = clone(s); ['pill', 'title', 'text', 'b1t', 'b1l', 'b2t', 'b2l', 'note', 'ct', 'cs'].forEach(function (k) { c[k] = (c[k] || '').trim(); });
      if (!c.b1t) c.b1l = ''; if (!c.b2t) c.b2l = '';
      return H.sanitize(c);
    });
    setBusy(true);
    post(out).then(function (r) { if (r && r.ok) finish(T('saved')); else { setBusy(false); err((r && r.message) || T('eNet')); } });
  }
  function resetAll() {
    if (busy || !confirm(T('cfmReset'))) return; setBusy(true);
    post(null).then(function (r) { if (r && r.ok) finish(T('resetOk')); else { setBusy(false); err((r && r.message) || T('eNet')); } });
  }

  /* ---------- vào / thoát chế độ sửa ---------- */
  function open() {
    if (editing || !isAdmin()) return;
    editing = true; dirty = false;
    L = H.list().map(clone);
    var on = hero.querySelector('.hsl.on'); cur = Math.min(Math.max(0, on ? +on.getAttribute('data-i') || 0 : 0), L.length - 1);
    pv = h('div', 'hero hs pe-hero'); pv.setAttribute('data-notr', ''); pv.setAttribute('aria-label', T('title'));
    hero.style.display = 'none'; hero.parentNode.insertBefore(pv, hero.nextSibling);
    root.classList.add('he-on');
    buildDrawer(); renderPreview(); syncDrawer();
    pv.scrollIntoView({ block: 'start' });
  }
  function close() {
    if (!editing) return; editing = false; dirty = false;
    if (pv) pv.remove(); if (dr) dr.remove(); pv = dr = null; ref = {};
    hero.style.display = ''; root.classList.remove('he-on');
  }
  function cancel() { if (busy) return; if (dirty && !confirm(T('cfmCancel'))) return; close(); }

  /* ---------- sự kiện ---------- */
  /* nút "Sửa banner" (hero.js tạo sẵn một liên kết dự phòng tới trang Settings → Banner) */
  var ed = hero.querySelector('.hedit');
  if (ed) { ed.textContent = T('btn'); ed.title = T('btnTip'); ed.setAttribute('data-notr', ''); }
  doc.addEventListener('click', function (e) {
    var t = e.target; if (!t || !t.closest) return;
    if (t.closest('.hedit') && isAdmin()) { e.preventDefault(); e.stopPropagation(); open(); return; }
    if (!editing || !pv || !pv.contains(t)) return;
    /* trong xem trước: chỉ cho gõ chữ và chuyển slide, không đi theo liên kết/nút */
    var nb = t.closest('.hn'), dot = t.closest('.hdot');
    if (nb) { go(cur + (nb.classList.contains('hp') ? -1 : 1)); }
    else if (dot) { go(+dot.getAttribute('data-go')); }
    if (!t.closest('[contenteditable]')) { e.preventDefault(); }
    e.stopPropagation();
  }, true);
  doc.addEventListener('input', function (e) {
    var el = e.target; if (!editing || !el || !el.getAttribute || !el.hasAttribute('data-he-f')) return;
    var k = el.getAttribute('data-he-f'), i = +el.getAttribute('data-he-i'), max = 300;
    FIELDS.forEach(function (d) { if (d[0] === k) max = d[2]; });
    L[i][k] = readText(el, !!el.getAttribute('data-he-multi')).slice(0, max); mark();
    if (i === cur && ref.f[k]) ref.f[k].value = L[i][k];
  }, true);
  doc.addEventListener('keydown', function (e) {
    var el = e.target; if (!editing || !el || !el.closest) return;
    var f = el.closest('[data-he-f]');
    if (f) {
      e.stopPropagation();                                   /* mũi tên trái/phải khi gõ không được chuyển slide */
      if (e.key === 'Enter') { e.preventDefault(); if (f.getAttribute('data-he-multi')) doc.execCommand('insertLineBreak'); else f.blur(); }
      else if (e.key === 'Escape') f.blur();
    } else if (e.key === 'Escape' && dr && dr.contains(el) && el.tagName !== 'SELECT') { /* giữ nguyên: tránh thoát nhầm khi đang nhập */ }
  }, true);
  doc.addEventListener('paste', function (e) {
    var el = e.target; if (!editing || !el || !el.closest || !el.closest('[data-he-f]')) return;
    e.preventDefault();
    var s = (e.clipboardData || window.clipboardData).getData('text/plain').replace(/\r?\n+/g, ' ');
    doc.execCommand('insertText', false, s);
  }, true);
  window.addEventListener('beforeunload', function (e) { if (editing && dirty) { e.preventDefault(); e.returnValue = T('cfmLeave'); } });
})();
