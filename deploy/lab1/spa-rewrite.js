// CloudFront Function (viewer request) для поведінки за замовчуванням (S3).
// React Router працює на клієнті, тому шляхи на кшталт /my або /resources/123
// треба віддавати як /index.html. Файли з розширенням (.js, .css, .svg) не чіпаємо.
// /api/* сюди не потрапляє — це окрема поведінка з origin = Elastic Beanstalk.
function handler(event) {
    var request = event.request;
    if (!request.uri.includes('.')) {
        request.uri = '/index.html';
    }
    return request;
}
