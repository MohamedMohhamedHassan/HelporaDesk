document.addEventListener("DOMContentLoaded", function () {
    tinymce.init({
        selector: 'textarea[name="Content"], textarea[name="Description"]',
        promotion: false,
        base_url: '/lib/tinymce',
        suffix: '.min',
        plugins: 'advlist autolink lists link image charmap preview anchor searchreplace visualblocks code fullscreen insertdatetime media table code help wordcount',
        toolbar: 'undo redo | blocks fontfamily fontsize | bold italic forecolor backcolor | alignleft aligncenter alignright alignjustify | bullist numlist outdent indent | removeformat | help',
        font_family_formats: 'Arial=arial,helvetica,sans-serif; Arial Black=arial black,avant garde; Comic Sans MS=comic sans ms,sans-serif; Courier New=courier new,courier; Georgia=georgia,palatino; Helvetica=helvetica; Impact=impact,chicago; Tahoma=tahoma,arial,helvetica,sans-serif; Times New Roman=times new roman,times; Trebuchet MS=trebuchet ms,geneva; Verdana=verdana,geneva',
        menubar: false,
        skin: 'oxide-dark',
        content_css: 'dark',
        height: 400,
        // Allow native browser right-click menu (copy/cut/paste)
        browser_spellcheck: true,
        contextmenu: false,
        setup: function (editor) {
            editor.on('change', function () {
                editor.save();
            });
            editor.on('init', function () {
                var doc = editor.getDoc();
                if (!doc) return;
                doc.addEventListener('contextmenu', function (event) {
                    event.stopPropagation();
                }, true);
            });
        }
    });

    document.querySelectorAll('form').forEach(function (form) {
        form.addEventListener('submit', function () {
            tinymce.triggerSave();
        });
    });
});
