// Initializes EasyMDE on any textarea with the `js-easymde` class (metadata/profile pages).
(function () {
    'use strict';

    if (!window.EasyMDE) {
        return;
    }

    var editors = document.querySelectorAll('textarea.js-easymde');
    Array.prototype.forEach.call(editors, function (el) {
        new EasyMDE({
            element: el,
            spellChecker: false,
            status: false,
            autoDownloadFontAwesome: true,
            minHeight: el.getAttribute('data-min-height') || '160px',
            placeholder: el.getAttribute('placeholder') || '',
            toolbar: ['bold', 'italic', 'heading', '|', 'quote', 'unordered-list', 'ordered-list', '|', 'link', 'preview']
        });
    });
})();
