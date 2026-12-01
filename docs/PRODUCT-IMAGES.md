# Ảnh sản phẩm

## Cách hoạt động
- Mỗi ảnh sản phẩm là WebP với 3 kích thước cùng thư mục: `abc.webp` (chi tiết, tối đa 900 px), `abc-card.webp` (thẻ, 480 px), `abc-thumb.webp` (hình nhỏ, 160 px).
- Thẻ sản phẩm ở Shop, Category, Home, giỏ hàng, thanh toán dùng thẻ `<img>` có `loading="lazy"`, `width`/`height` (khung giữ chỗ nên trang không nhảy bố cục), `alt` là tên sản phẩm. Thiếu file thì lùi về ảnh gốc, vẫn lỗi thì hiện lại hình minh họa của template.
- Sản phẩm chưa có ảnh dùng **ảnh thay thế theo danh mục** (`wwwroot/assets/placeholders`, 6 danh mục x 3 kích thước). Đây là hình minh họa, KHÔNG phải ảnh thật của sản phẩm.

## Thêm ảnh thật cho sản phẩm có sẵn (seed)
1. Đặt file gốc (JPG, PNG hoặc WebP) vào `wwwroot/assets/products/` với tên là **khóa sản phẩm** (bảng dưới), ví dụ `galaxy-s25-ultra.jpg`.
2. Khởi động lại ứng dụng. App tự tạo 3 bản WebP và gán ảnh chính cho sản phẩm **chưa có ảnh** (ảnh admin đã tải lên không bao giờ bị ghi đè). Xem log dòng "Ảnh sản phẩm: ...".
3. Muốn thay ảnh đã gán từ seed: thay file gốc rồi khởi động lại (file mới hơn thì bản WebP được tạo lại).

## Thêm hoặc đổi ảnh trong Admin
Admin → Products → sửa sản phẩm: tải ảnh chính và tối đa 3 ảnh phụ (JPG, PNG, WebP; tối đa 5 MB; kiểm tra theo nội dung thật, ảnh quá nhiều pixel bị từ chối). Server tự tạo 3 kích thước.

## Danh sách khóa và tên file mong đợi
| Khóa | SKU | Ảnh |
|---|---|---|
| laptop | macbook-air-m4 | đã có (assets/img/laptop.jpg) |
| headphones | wh-1000xm5 | đã có (assets/img/headphones.jpg) |
| hub | anker-565-hub | đã có (assets/img/hub.jpg) |
| phone | galaxy-s25 | đã có (assets/img/phone.jpg) |
| printer | hp-laserjet-m404dn | (hình minh họa SVG của template, không cần ảnh) |
| chair | ergohuman-elite | (hình minh họa SVG của template, không cần ảnh) |
| airpods | airpods-pro-2 | đã có (assets/img/airpods.jpg) |
| iphone-16 | iphone-16 | cần đặt iphone-16.jpg |
| iphone-16-pro | iphone-16-pro | cần đặt iphone-16-pro.jpg |
| pixel-9 | pixel-9 | cần đặt pixel-9.jpg |
| pixel-9a | pixel-9a | cần đặt pixel-9a.jpg |
| galaxy-a56 | galaxy-a56 | cần đặt galaxy-a56.jpg |
| galaxy-s25-ultra | galaxy-s25-ultra | cần đặt galaxy-s25-ultra.jpg |
| galaxy-z-fold6 | galaxy-z-fold6 | cần đặt galaxy-z-fold6.jpg |
| macbook-pro-14 | macbook-pro-14-m4 | cần đặt macbook-pro-14.jpg |
| dell-xps-13 | dell-xps-13 | cần đặt dell-xps-13.jpg |
| latitude-7450 | latitude-7450 | cần đặt latitude-7450.jpg |
| thinkpad-x1 | thinkpad-x1 | cần đặt thinkpad-x1.jpg |
| galaxy-book4-pro | galaxy-book4-pro | cần đặt galaxy-book4-pro.jpg |
| surface-laptop-7 | surface-laptop-7 | cần đặt surface-laptop-7.jpg |
| chromebook-plus | chromebook-plus | cần đặt chromebook-plus.jpg |
| airpods-max | airpods-max | cần đặt airpods-max.jpg |
| galaxy-buds3-pro | galaxy-buds3-pro | cần đặt galaxy-buds3-pro.jpg |
| wf-1000xm5 | sony-wf-1000xm5 | cần đặt wf-1000xm5.jpg |
| pixel-buds-pro-2 | pixel-buds-pro-2 | cần đặt pixel-buds-pro-2.jpg |
| soundcore-space-one | soundcore-space-one | cần đặt soundcore-space-one.jpg |
| srs-xb100 | srs-xb100 | cần đặt srs-xb100.jpg |
| flexispot-e7 | flexispot-e7 | cần đặt flexispot-e7.jpg |
| hbada-e3 | hbada-e3 | cần đặt hbada-e3.jpg |
| ikea-idasen | ikea-idasen | cần đặt ikea-idasen.jpg |
| hirsh-cabinet | hirsh-cabinet | cần đặt hirsh-cabinet.jpg |
| ergotron-lx | ergotron-lx | cần đặt ergotron-lx.jpg |
| solemate-footrest | solemate-footrest | cần đặt solemate-footrest.jpg |
| meeting-table | meeting-table | cần đặt meeting-table.jpg |
| brother-mfc-l2750dw | brother-mfc-l2750dw | cần đặt brother-mfc-l2750dw.jpg |
| canon-g3770 | canon-g3770 | cần đặt canon-g3770.jpg |
| epson-l3250 | epson-l3250 | cần đặt epson-l3250.jpg |
| hp-m454dw | hp-m454dw | cần đặt hp-m454dw.jpg |
| brother-hl-l2370dw | brother-hl-l2370dw | cần đặt brother-hl-l2370dw.jpg |
| epson-l15150 | epson-l15150 | cần đặt epson-l15150.jpg |
| brother-ql-820nwb | brother-ql-820nwb | cần đặt brother-ql-820nwb.jpg |
| power-bank-737 | anker-737-powerbank | cần đặt power-bank-737.jpg |
| nano-65w | nano-65w | cần đặt nano-65w.jpg |
| magsafe-charger | magsafe-charger | cần đặt magsafe-charger.jpg |
| charging-cube | charging-cube | cần đặt charging-cube.jpg |
| samsung-45w | samsung-45w | cần đặt samsung-45w.jpg |
| usbc-cable | usbc-cable | cần đặt usbc-cable.jpg |
| tb-dock | tb-dock | cần đặt tb-dock.jpg |
| hero13 | gopro-hero13 | cần đặt hero13.jpg |
