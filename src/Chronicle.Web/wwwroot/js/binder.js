// Binder tree: drag-and-drop reordering via SortableJS, posting new order to the server.
(function () {
    'use strict';

    function csrfToken() {
        var meta = document.querySelector('meta[name="csrf-token"]');
        return meta ? meta.getAttribute('content') : '';
    }

    function postOrder(type, ids) {
        var body = 'type=' + encodeURIComponent(type) +
            ids.map(function (id) { return '&ids=' + encodeURIComponent(id); }).join('');
        fetch('/Binder?handler=Reorder', {
            method: 'POST',
            headers: {
                'RequestVerificationToken': csrfToken(),
                'Content-Type': 'application/x-www-form-urlencoded'
            },
            body: body
        });
    }

    function initSortables(root) {
        if (!window.Sortable || !root) {
            return;
        }
        root.querySelectorAll('[data-sortable]').forEach(function (list) {
            if (list._sortableBound) {
                return;
            }
            list._sortableBound = true;
            var type = list.getAttribute('data-sortable');
            Sortable.create(list, {
                animation: 150,
                handle: '.binder-handle',
                draggable: '[data-node]',
                onEnd: function () {
                    var ids = Array.prototype.map.call(
                        list.querySelectorAll(':scope > [data-node]'),
                        function (el) { return el.getAttribute('data-id'); });
                    if (ids.length) {
                        postOrder(type, ids);
                    }
                }
            });
        });
    }

    function initBinder() {
        initSortables(document.getElementById('app-binder'));
    }

    document.addEventListener('DOMContentLoaded', initBinder);

    // Re-initialise after HTMX swaps the binder (quick-add buttons replace #app-binder).
    document.body.addEventListener('htmx:afterSwap', function (evt) {
        var t = evt.target;
        if (t && (t.id === 'app-binder' || (t.querySelector && t.querySelector('#app-binder')))) {
            initBinder();
        }
    });
})();
