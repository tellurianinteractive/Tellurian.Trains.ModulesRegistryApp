// Uploads a file as soon as it is chosen, for an upload that is only a button on a static SSR page (DocumentUploadForm, compact):
//   <form method="post" enctype="multipart/form-data"> <label class="btn"> ... <input type="file" data-upload-on-choose> </label> </form>
// The label opens the file picker; choosing a file submits the form. The field is emptied when the picker opens, so choosing the
// same file again (when updating) is also a change. Without JavaScript, the form has a Save button (noscript).
(function () {
    'use strict';
    document.addEventListener('click', function (event) {
        const field = event.target;
        if (field.matches && field.matches('input[type=file][data-upload-on-choose]')) field.value = '';
    }, true);
    document.addEventListener('change', function (event) {
        const field = event.target;
        if (!field.matches || !field.matches('input[type=file][data-upload-on-choose]') || !field.form || field.files.length === 0) return;
        field.form.requestSubmit();
    });
})();