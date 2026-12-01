// Khai báo các biến toàn cục do _Layout.cshtml gán vào window,
// để trình soạn thảo (TypeScript language service) không báo lỗi TS2339.
interface Window {
    TDEV_ME: any;
    TDEV_PE: any;
    TDEV_CSRF: any;
}
