// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(function () {
    'use strict';

    // ---------- Dark-mode toggle (persisted in localStorage) ----------
    var THEME_KEY = 'chronicle-theme';

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-bs-theme', theme);
    }

    var themeToggle = document.getElementById('themeToggle');
    if (themeToggle) {
        themeToggle.addEventListener('click', function () {
            var current = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'dark' : 'light';
            var next = current === 'dark' ? 'light' : 'dark';
            localStorage.setItem(THEME_KEY, next);
            applyTheme(next);
        });
    }

    // ---------- Collapsible panels ----------
    function bindToggle(buttonId, panelId) {
        var button = document.getElementById(buttonId);
        var panel = document.getElementById(panelId);
        if (button && panel) {
            button.addEventListener('click', function () {
                panel.classList.toggle('app-panel-collapsed');
            });
        }
    }

    bindToggle('toggleSidebar', 'appSidebar');
    bindToggle('toggleSidebarSm', 'appSidebar');
    bindToggle('toggleMetadata', 'appMetadata');

    // ---------- HTMX: send anti-forgery token on every request ----------
    var tokenMeta = document.querySelector('meta[name="csrf-token"]');
    if (tokenMeta && window.htmx) {
        document.body.addEventListener('htmx:configRequest', function (evt) {
            evt.detail.headers['RequestVerificationToken'] = tokenMeta.getAttribute('content');
        });
    }

    // ---------- HTMX: global top loading indicator ----------
    var progress = document.getElementById('app-progress');
    if (progress && window.htmx) {
        var active = 0;
        document.body.addEventListener('htmx:beforeRequest', function () {
            active += 1;
            progress.classList.add('active');
        });
        function finish() {
            active = Math.max(0, active - 1);
            if (active === 0) {
                progress.classList.remove('active');
            }
        }
        document.body.addEventListener('htmx:afterRequest', finish);
        document.body.addEventListener('htmx:responseError', finish);
        document.body.addEventListener('htmx:sendError', finish);
    }
})();
