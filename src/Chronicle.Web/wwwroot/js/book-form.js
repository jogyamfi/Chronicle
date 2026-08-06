(function () {
    'use strict';

    var textarea = document.getElementById('descriptionEditor');
    if (textarea && window.EasyMDE) {
        // eslint-disable-next-line no-new
        new EasyMDE({
            element: textarea,
            spellChecker: false,
            status: ['lines', 'words'],
            minHeight: '200px',
            placeholder: 'Describe your book\u2026',
        });
    }
})();
